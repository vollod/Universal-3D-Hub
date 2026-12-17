using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

/// <summary>
/// Сервис локальной генерации PBR-текстур (Stable Diffusion A1111 / Forge / ComfyUI Flux)
/// и детерминированной валидации PBR-карт (разрешение POT, каналы Normal Z, Roughness/Metallic/AO).
/// </summary>
public sealed class GenerativeTextureService
{
    private readonly HttpClient _httpClient;

    public GenerativeTextureService(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient();
    }

    public static string ResolveBackendKind(string? backendSetting, string baseUrl)
    {
        var norm = (backendSetting ?? string.Empty).Trim().ToLowerInvariant();
        if (norm is "comfyui" or "comfy" or "flux" or "flux_comfy")
        {
            return "comfyui";
        }
        if (norm is "a1111" or "webui" or "forge" or "sd")
        {
            return "a1111";
        }
        if (baseUrl.Contains(":8188", StringComparison.OrdinalIgnoreCase)
            || baseUrl.Contains("comfy", StringComparison.OrdinalIgnoreCase))
        {
            return "comfyui";
        }
        return "a1111";
    }

    public async Task<GenerativeTextureResult> GenerateAndValidateAsync(
        GenerativeTextureRequest request,
        AppSettings settings,
        Action<string>? log = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            return new GenerativeTextureResult
            {
                Ok = false,
                Error = "Для генерации текстуры необходимо указать текстовый prompt."
            };
        }

        var baseUrl = (string.IsNullOrWhiteSpace(request.SdBaseUrlOverride)
            ? settings.LocalSdBaseUrl
            : request.SdBaseUrlOverride).Trim().TrimEnd('/');

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return new GenerativeTextureResult
            {
                Ok = false,
                Error = "Не задан URL локального сервера SD / Flux (AppSettings.LocalSdBaseUrl)."
            };
        }

        var outputDir = string.IsNullOrWhiteSpace(request.OutputDir)
            ? Path.Combine(settings.StagingDir, "GeneratedTextures")
            : request.OutputDir.Trim();
        Directory.CreateDirectory(outputDir);

        var safeAsset = SanitizeToken(request.AssetName);
        if (string.IsNullOrWhiteSpace(safeAsset))
        {
            safeAsset = "Generated_Material";
        }

        var width = AppSettings.NormalizeSdResolution(request.Width > 0 ? request.Width : settings.LocalSdDefaultSize);
        var height = AppSettings.NormalizeSdResolution(request.Height > 0 ? request.Height : settings.LocalSdDefaultSize);
        var steps = AppSettings.NormalizeSdSteps(request.Steps > 0 ? request.Steps : settings.LocalSdSteps);
        var backend = ResolveBackendKind(request.BackendOverride ?? settings.LocalSdBackend, baseUrl);

        var diffusePath = Path.Combine(outputDir, $"{safeAsset}_diffuse.png");
        log?.Invoke($"[SD/{backend}] Генерация Diffuse '{safeAsset}' ({width}x{height}, steps={steps}, tiling={request.SeamlessTiling})...");

        byte[] rawDiffuseBytes;
        try
        {
            rawDiffuseBytes = backend == "comfyui"
                ? await GenerateViaComfyUiAsync(baseUrl, request, width, height, steps, ct).ConfigureAwait(false)
                : await GenerateViaA1111Async(baseUrl, request, width, height, steps, ct).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return new GenerativeTextureResult
            {
                Ok = false,
                BackendUsed = backend,
                Error = $"Ошибка генерации в локальном {backend} ({baseUrl}): {ex.Message}"
            };
        }

        // Сохраняем нормализованный PNG
        SaveNormalizedPngBytes(rawDiffuseBytes, diffusePath);
        var outputFiles = new List<string> { diffusePath };

        string? normalPath = null;
        string? roughPath = null;
        string? metalPath = null;
        string? aoPath = null;

        if (request.GeneratePbrMaps)
        {
            var pbrSet = SynthesizeCompanionPbrMaps(diffusePath, outputDir, safeAsset, request.MaterialHint);
            normalPath = pbrSet.NormalPath;
            roughPath = pbrSet.RoughnessPath;
            metalPath = pbrSet.MetallicPath;
            aoPath = pbrSet.AoPath;
            outputFiles.AddRange([normalPath, roughPath, metalPath, aoPath]);
            log?.Invoke($"[SD/PBR] Сформированы карты Normal/Roughness/Metallic/AO ({request.MaterialHint}).");
        }

        var mapEntries = new List<(PbrMapKind Kind, string Path)> { (PbrMapKind.Diffuse, diffusePath) };
        if (normalPath is not null) mapEntries.Add((PbrMapKind.Normal, normalPath));
        if (roughPath is not null) mapEntries.Add((PbrMapKind.Roughness, roughPath));
        if (metalPath is not null) mapEntries.Add((PbrMapKind.Metallic, metalPath));
        if (aoPath is not null) mapEntries.Add((PbrMapKind.Ao, aoPath));

        var report = ValidatePbrTextureSet(mapEntries);
        return new GenerativeTextureResult
        {
            Ok = report.Passed,
            Error = report.Passed ? string.Empty : report.Summary,
            BackendUsed = backend,
            DiffusePath = diffusePath,
            NormalPath = normalPath,
            RoughnessPath = roughPath,
            MetallicPath = metalPath,
            AoPath = aoPath,
            ValidationReport = report,
            OutputFiles = outputFiles
        };
    }

    private async Task<byte[]> GenerateViaA1111Async(
        string baseUrl,
        GenerativeTextureRequest request,
        int width,
        int height,
        int steps,
        CancellationToken ct)
    {
        var promptText = request.SeamlessTiling && !request.Prompt.Contains("seamless", StringComparison.OrdinalIgnoreCase)
            ? $"{request.Prompt}, seamless tileable texture, pbr flat lighting"
            : request.Prompt;

        var payload = new Dictionary<string, object?>
        {
            ["prompt"] = promptText,
            ["negative_prompt"] = request.NegativePrompt,
            ["width"] = width,
            ["height"] = height,
            ["steps"] = steps,
            ["cfg_scale"] = request.CfgScale,
            ["seed"] = request.Seed,
            ["tiling"] = request.SeamlessTiling,
            ["batch_size"] = 1,
            ["n_iter"] = 1
        };

        var json = JsonSerializer.Serialize(payload);
        using var reqMsg = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/sdapi/v1/txt2img")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        using var res = await _httpClient.SendAsync(reqMsg, ct).ConfigureAwait(false);
        var body = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        if (!res.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"HTTP {(int)res.StatusCode}: {body}");
        }

        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("images", out var imgs) || imgs.ValueKind != JsonValueKind.Array || imgs.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("Ответ A1111 /sdapi/v1/txt2img не содержит массива images.");
        }

        var b64 = imgs[0].GetString() ?? throw new InvalidOperationException("Пустая строка base64 в ответе A1111.");
        var commaIdx = b64.IndexOf(',');
        if (commaIdx >= 0)
        {
            b64 = b64[(commaIdx + 1)..];
        }

        return Convert.FromBase64String(b64);
    }

    private async Task<byte[]> GenerateViaComfyUiAsync(
        string baseUrl,
        GenerativeTextureRequest request,
        int width,
        int height,
        int steps,
        CancellationToken ct)
    {
        var checkpoint = string.IsNullOrWhiteSpace(request.CheckpointOrWorkflow)
            ? "flux1-dev-fp8.safetensors"
            : request.CheckpointOrWorkflow.Trim();
        var seedVal = request.Seed >= 0 ? request.Seed : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() % int.MaxValue;
        var clientId = Guid.NewGuid().ToString("N");

        var workflow = new Dictionary<string, object?>
        {
            ["1"] = new Dictionary<string, object?>
            {
                ["class_type"] = "CheckpointLoaderSimple",
                ["inputs"] = new Dictionary<string, object?> { ["ckpt_name"] = checkpoint }
            },
            ["2"] = new Dictionary<string, object?>
            {
                ["class_type"] = "CLIPTextEncode",
                ["inputs"] = new Dictionary<string, object?>
                {
                    ["text"] = request.SeamlessTiling ? $"{request.Prompt}, seamless tileable texture" : request.Prompt,
                    ["clip"] = new object[] { "1", 1 }
                }
            },
            ["3"] = new Dictionary<string, object?>
            {
                ["class_type"] = "CLIPTextEncode",
                ["inputs"] = new Dictionary<string, object?>
                {
                    ["text"] = request.NegativePrompt,
                    ["clip"] = new object[] { "1", 1 }
                }
            },
            ["4"] = new Dictionary<string, object?>
            {
                ["class_type"] = "EmptyLatentImage",
                ["inputs"] = new Dictionary<string, object?>
                {
                    ["width"] = width,
                    ["height"] = height,
                    ["batch_size"] = 1
                }
            },
            ["5"] = new Dictionary<string, object?>
            {
                ["class_type"] = "KSampler",
                ["inputs"] = new Dictionary<string, object?>
                {
                    ["seed"] = seedVal,
                    ["steps"] = steps,
                    ["cfg"] = request.CfgScale,
                    ["sampler_name"] = "euler",
                    ["scheduler"] = "normal",
                    ["denoise"] = 1.0,
                    ["model"] = new object[] { "1", 0 },
                    ["positive"] = new object[] { "2", 0 },
                    ["negative"] = new object[] { "3", 0 },
                    ["latent_image"] = new object[] { "4", 0 }
                }
            },
            ["6"] = new Dictionary<string, object?>
            {
                ["class_type"] = "VAEDecode",
                ["inputs"] = new Dictionary<string, object?>
                {
                    ["samples"] = new object[] { "5", 0 },
                    ["vae"] = new object[] { "1", 2 }
                }
            },
            ["7"] = new Dictionary<string, object?>
            {
                ["class_type"] = "SaveImage",
                ["inputs"] = new Dictionary<string, object?>
                {
                    ["filename_prefix"] = $"U3DH_{SanitizeToken(request.AssetName)}",
                    ["images"] = new object[] { "6", 0 }
                }
            }
        };

        var submitBody = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["prompt"] = workflow,
            ["client_id"] = clientId
        });

        using var submitReq = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/prompt")
        {
            Content = new StringContent(submitBody, Encoding.UTF8, "application/json")
        };
        using var submitRes = await _httpClient.SendAsync(submitReq, ct).ConfigureAwait(false);
        var submitText = await submitRes.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        if (!submitRes.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"ComfyUI /prompt HTTP {(int)submitRes.StatusCode}: {submitText}");
        }

        using var submitDoc = JsonDocument.Parse(submitText);
        var promptId = submitDoc.RootElement.TryGetProperty("prompt_id", out var pidProp)
            ? pidProp.GetString()
            : null;
        if (string.IsNullOrWhiteSpace(promptId))
        {
            throw new InvalidOperationException("ComfyUI не вернул prompt_id.");
        }

        string? outFile = null;
        string outSubfolder = string.Empty;
        string outType = "output";

        for (var attempt = 0; attempt < 90; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            using var histRes = await _httpClient.GetAsync($"{baseUrl}/history/{Uri.EscapeDataString(promptId)}", ct).ConfigureAwait(false);
            if (histRes.IsSuccessStatusCode)
            {
                var histText = await histRes.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                using var histDoc = JsonDocument.Parse(histText);
                if (histDoc.RootElement.TryGetProperty(promptId, out var jobObj)
                    && jobObj.TryGetProperty("outputs", out var outputs)
                    && outputs.ValueKind == JsonValueKind.Object)
                {
                    foreach (var nodeProp in outputs.EnumerateObject())
                    {
                        if (nodeProp.Value.TryGetProperty("images", out var imgs)
                            && imgs.ValueKind == JsonValueKind.Array
                            && imgs.GetArrayLength() > 0)
                        {
                            var first = imgs[0];
                            outFile = first.TryGetProperty("filename", out var fn) ? fn.GetString() : null;
                            outSubfolder = first.TryGetProperty("subfolder", out var sf) ? sf.GetString() ?? string.Empty : string.Empty;
                            outType = first.TryGetProperty("type", out var tp) ? tp.GetString() ?? "output" : "output";
                            break;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(outFile))
                    {
                        break;
                    }
                }
            }

            await Task.Delay(300, ct).ConfigureAwait(false);
        }

        if (string.IsNullOrWhiteSpace(outFile))
        {
            throw new TimeoutException($"ComfyUI не завершил генерацию prompt_id={promptId} в отведённое время.");
        }

        var viewUrl = $"{baseUrl}/view?filename={Uri.EscapeDataString(outFile)}&subfolder={Uri.EscapeDataString(outSubfolder)}&type={Uri.EscapeDataString(outType)}";
        using var viewRes = await _httpClient.GetAsync(viewUrl, ct).ConfigureAwait(false);
        if (!viewRes.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"ComfyUI /view вернул HTTP {(int)viewRes.StatusCode}.");
        }

        return await viewRes.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
    }

    public static (string NormalPath, string RoughnessPath, string MetallicPath, string AoPath) SynthesizeCompanionPbrMaps(
        string diffusePath,
        string outputDir,
        string assetPrefix,
        string? materialHint = null)
    {
        var diffuseBmp = LoadAsBgra32(diffusePath);
        var width = diffuseBmp.PixelWidth;
        var height = diffuseBmp.PixelHeight;
        var stride = width * 4;
        var srcPixels = new byte[height * stride];
        diffuseBmp.CopyPixels(srcPixels, stride, 0);

        var luma = new double[width * height];
        for (var p = 0; p < luma.Length; p++)
        {
            var off = p * 4;
            luma[p] = (srcPixels[off + 2] * 0.299 + srcPixels[off + 1] * 0.587 + srcPixels[off] * 0.114) / 255.0;
        }

        var hint = (materialHint ?? "fabric").Trim().ToLowerInvariant();
        var isMetal = hint is "metal" or "gold" or "silver" or "chrome" or "armor" or "steel" or "brass";
        var (baseRough, roughSpread, baseMetal) = hint switch
        {
            "metal" or "gold" or "silver" or "chrome" or "steel" => (0.28, 0.22, 0.92),
            "glass" => (0.08, 0.08, 0.0),
            "silk" => (0.34, 0.18, 0.0),
            "leather" => (0.50, 0.24, 0.0),
            "skin" => (0.48, 0.16, 0.0),
            "wood" => (0.62, 0.26, 0.0),
            _ => (0.72, 0.22, 0.0)
        };

        var normalBuf = new byte[height * stride];
        var roughBuf = new byte[height * stride];
        var metalBuf = new byte[height * stride];
        var aoBuf = new byte[height * stride];

        double SampleLuma(int x, int y)
        {
            var wx = (x % width + width) % width;
            var wy = (y % height + height) % height;
            return luma[wy * width + wx];
        }

        const double normalStrength = 2.6;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var idx = y * width + x;
                var off = idx * 4;

                // Sobel 3x3 для OpenGL Normal Map
                var tl = SampleLuma(x - 1, y - 1);
                var tc = SampleLuma(x, y - 1);
                var tr = SampleLuma(x + 1, y - 1);
                var ml = SampleLuma(x - 1, y);
                var mr = SampleLuma(x + 1, y);
                var bl = SampleLuma(x - 1, y + 1);
                var bc = SampleLuma(x, y + 1);
                var br = SampleLuma(x + 1, y + 1);

                var dx = (tr + 2.0 * mr + br) - (tl + 2.0 * ml + bl);
                var dy = (bl + 2.0 * bc + br) - (tl + 2.0 * tc + tr);

                var nx = -dx * normalStrength;
                var ny = -dy * normalStrength;
                var nz = 1.0;
                var invLen = 1.0 / Math.Sqrt(nx * nx + ny * ny + nz * nz);
                nx *= invLen;
                ny *= invLen;
                nz *= invLen;

                normalBuf[off] = ToByte((nz * 0.5 + 0.5) * 255.0);     // B = Z
                normalBuf[off + 1] = ToByte((ny * 0.5 + 0.5) * 255.0); // G = Y (OpenGL)
                normalBuf[off + 2] = ToByte((nx * 0.5 + 0.5) * 255.0); // R = X
                normalBuf[off + 3] = 255;

                var localAvg = (tl + tc + tr + ml + luma[idx] + mr + bl + bc + br) / 9.0;
                var microContrast = Math.Abs(luma[idx] - localAvg);

                var roughVal = Math.Clamp(baseRough + (0.5 - luma[idx]) * roughSpread + microContrast * 0.35, 0.04, 0.98);
                var roughByte = ToByte(roughVal * 255.0);
                roughBuf[off] = roughByte;
                roughBuf[off + 1] = roughByte;
                roughBuf[off + 2] = roughByte;
                roughBuf[off + 3] = 255;

                var metalVal = isMetal
                    ? Math.Clamp(baseMetal - microContrast * 0.25, 0.72, 1.0)
                    : 0.0;
                var metalByte = ToByte(metalVal * 255.0);
                metalBuf[off] = metalByte;
                metalBuf[off + 1] = metalByte;
                metalBuf[off + 2] = metalByte;
                metalBuf[off + 3] = 255;

                var aoVal = Math.Clamp(0.68 + 0.32 * luma[idx] - microContrast * 0.45, 0.35, 1.0);
                var aoByte = ToByte(aoVal * 255.0);
                aoBuf[off] = aoByte;
                aoBuf[off + 1] = aoByte;
                aoBuf[off + 2] = aoByte;
                aoBuf[off + 3] = 255;
            }
        }

        var safePrefix = SanitizeToken(assetPrefix);
        var normalPath = Path.Combine(outputDir, $"{safePrefix}_normal.png");
        var roughPath = Path.Combine(outputDir, $"{safePrefix}_roughness.png");
        var metalPath = Path.Combine(outputDir, $"{safePrefix}_metallic.png");
        var aoPath = Path.Combine(outputDir, $"{safePrefix}_ao.png");

        SavePngFromBuffer(normalPath, width, height, normalBuf);
        SavePngFromBuffer(roughPath, width, height, roughBuf);
        SavePngFromBuffer(metalPath, width, height, metalBuf);
        SavePngFromBuffer(aoPath, width, height, aoBuf);

        return (normalPath, roughPath, metalPath, aoPath);
    }

    public static PbrMapValidationResult ValidatePbrMap(string filePath, PbrMapKind kind)
    {
        var issues = new List<PbrValidationIssue>();
        var mapName = kind.ToString();

        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            issues.Add(new PbrValidationIssue(mapName, "file_missing", $"Файл PBR-карты '{filePath}' не найден.", IsError: true));
            return new PbrMapValidationResult(filePath, kind, 0, 0, false, false, 0, 0, 0, null, false, issues);
        }

        BitmapSource bmp;
        try
        {
            bmp = LoadAsBgra32(filePath);
        }
        catch (Exception ex)
        {
            issues.Add(new PbrValidationIssue(mapName, "decode_failed", $"Не удалось декодировать изображение '{Path.GetFileName(filePath)}': {ex.Message}", IsError: true));
            return new PbrMapValidationResult(filePath, kind, 0, 0, false, false, 0, 0, 0, null, false, issues);
        }

        var width = bmp.PixelWidth;
        var height = bmp.PixelHeight;
        var isPot = IsPowerOfTwo(width) && IsPowerOfTwo(height);

        if (width < 64 || height < 64)
        {
            issues.Add(new PbrValidationIssue(mapName, "resolution_too_small", $"Разрешение {width}x{height} слишком мало (< 64px).", IsError: true));
        }
        if (!isPot)
        {
            issues.Add(new PbrValidationIssue(mapName, "non_power_of_two", $"Разрешение {width}x{height} не является степенью двойки (ожидается 512/1024/2048).", IsError: false));
        }

        var stride = width * 4;
        var pixels = new byte[height * stride];
        bmp.CopyPixels(pixels, stride, 0);

        var count = width * height;
        var minLuma = 255.0;
        var maxLuma = 0.0;
        double sumLuma = 0.0;
        double sumB = 0.0;
        double maxChannelSpread = 0.0;

        for (var p = 0; p < count; p++)
        {
            var off = p * 4;
            var b = pixels[off];
            var g = pixels[off + 1];
            var r = pixels[off + 2];
            var luma = (r * 77 + g * 150 + b * 29) / 256.0;
            sumLuma += luma;
            if (luma < minLuma) minLuma = luma;
            if (luma > maxLuma) maxLuma = luma;
            sumB += b;

            var cMax = Math.Max(r, Math.Max(g, b));
            var cMin = Math.Min(r, Math.Min(g, b));
            if (cMax - cMin > maxChannelSpread)
            {
                maxChannelSpread = cMax - cMin;
            }
        }

        var meanLuma = count > 0 ? sumLuma / count : 0.0;
        var hasFlatColor = (maxLuma - minLuma) < 2.0;
        double? meanNormalZ = null;

        if (kind == PbrMapKind.Diffuse)
        {
            if (hasFlatColor)
            {
                issues.Add(new PbrValidationIssue(mapName, "flat_diffuse", "Diffuse/BaseColor карта полностью однотонная (возможен сбой генерации).", IsError: false));
            }
            if (meanLuma < 4.0)
            {
                issues.Add(new PbrValidationIssue(mapName, "black_diffuse", $"Diffuse/BaseColor почти полностью чёрная (средняя яркость={meanLuma:F1}).", IsError: true));
            }
        }
        else if (kind == PbrMapKind.Normal)
        {
            meanNormalZ = count > 0 ? sumB / count : 0.0;
            if (meanNormalZ < 120.0)
            {
                issues.Add(new PbrValidationIssue(
                    mapName,
                    "invalid_normal_z_channel",
                    $"Карта нормалей не похожа на Tangent Space Normal (среднее Z/B={meanNormalZ:F1}, ожидается >= 120).",
                    IsError: true));
            }
        }
        else if (kind is PbrMapKind.Roughness or PbrMapKind.Metallic or PbrMapKind.Ao or PbrMapKind.Mask)
        {
            if (maxChannelSpread > 12.0)
            {
                issues.Add(new PbrValidationIssue(
                    mapName,
                    "non_grayscale_scalar_map",
                    $"Карта {mapName} содержит цветной разброс каналов ({maxChannelSpread:F0}), ожидается grayscale (Non-Color).",
                    IsError: false));
            }

            if (kind == PbrMapKind.Ao && meanLuma < 15.0)
            {
                issues.Add(new PbrValidationIssue(mapName, "crushed_ao", $"Карта AO слишком тёмная (среднее={meanLuma:F1}).", IsError: true));
            }
        }

        var hasError = issues.Any(i => i.IsError);
        return new PbrMapValidationResult(
            filePath,
            kind,
            width,
            height,
            isPot,
            hasFlatColor,
            Math.Round(meanLuma, 2),
            Math.Round(minLuma, 2),
            Math.Round(maxLuma, 2),
            meanNormalZ.HasValue ? Math.Round(meanNormalZ.Value, 2) : null,
            !hasError,
            issues);
    }

    public static PbrSetValidationReport ValidatePbrTextureSet(IEnumerable<(PbrMapKind Kind, string Path)> maps)
    {
        var results = new List<PbrMapValidationResult>();
        var allIssues = new List<PbrValidationIssue>();

        foreach (var (kind, path) in maps)
        {
            var r = ValidatePbrMap(path, kind);
            results.Add(r);
            allIssues.AddRange(r.Issues);
        }

        var validDims = results
            .Where(m => m.Width > 0 && m.Height > 0)
            .Select(m => (m.Width, m.Height))
            .Distinct()
            .ToList();
        if (validDims.Count > 1)
        {
            allIssues.Add(new PbrValidationIssue(
                "Set",
                "dimension_mismatch",
                "Разрешение карт PBR в наборе не совпадает: " + string.Join(", ", validDims.Select(d => $"{d.Width}x{d.Height}")),
                IsError: true));
        }

        var passed = results.Count > 0 && !allIssues.Any(i => i.IsError);
        var warnCount = allIssues.Count(i => !i.IsError);
        var errCount = allIssues.Count(i => i.IsError);
        var summary = passed
            ? $"PBR-набор валиден ({results.Count} карт, предупреждений={warnCount})."
            : $"PBR-набор не прошёл проверку ({errCount} ошиб., {warnCount} предупрежд.): {string.Join("; ", allIssues.Where(i => i.IsError).Select(i => i.Detail))}";

        return new PbrSetValidationReport(passed, results, allIssues, summary);
    }

    private static bool IsPowerOfTwo(int value)
        => value > 0 && (value & (value - 1)) == 0;

    private static byte ToByte(double v)
        => (byte)Math.Clamp((int)Math.Round(v), 0, 255);

    private static BitmapSource LoadAsBgra32(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        if (frame.Format == PixelFormats.Bgra32)
        {
            return frame;
        }

        var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        converted.Freeze();
        return converted;
    }

    private static void SaveNormalizedPngBytes(byte[] rawBytes, string outputPath)
    {
        using var ms = new MemoryStream(rawBytes);
        var decoder = BitmapDecoder.Create(ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(decoder.Frames[0]));
        using var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    private static void SavePngFromBuffer(string path, int width, int height, byte[] bgraPixels)
    {
        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, bgraPixels, width * 4);
        bmp.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    private static string SanitizeToken(string raw)
        => Regex.Replace((raw ?? string.Empty).Trim(), @"[^A-Za-z0-9_]+", "_").Trim('_');
}
