using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public enum NormalMapConvention
{
    Auto = 0,
    OpenGL = 1,
    DirectX = 2
}

public enum PbrWorkflow
{
    Auto = 0,
    MetalRough = 1,
    SpecGloss = 2
}

public sealed record PackedChannelPaths(
    string? AoPath,
    string? RoughnessPath,
    string? MetallicPath,
    string? SmoothnessPath = null);

public sealed record MaterialSpecConversionResult(
    int MaterialCount,
    int NormalMapsConvertedCount,
    int OrmMaskMapConvertedCount,
    int WorkflowConvertedCount,
    NormalMapConvention SourceNormalConvention,
    NormalMapConvention TargetNormalConvention,
    PbrWorkflow SourceWorkflow,
    PbrWorkflow TargetWorkflow,
    string OutputSpecPath,
    string OutputDir,
    IReadOnlyList<string> GeneratedFiles);

public sealed record TextureConversionSummary(
    int ConvertedDiffuseCount,
    int ConvertedNormalCount,
    int PackedOrmCount,
    int ConvertedMaskCount,
    IReadOnlyList<string> OutputFiles);

/// <summary>
/// Конвейер конвертации PBR-текстур в стандарт inZOI ModKit / Unreal Engine 5:
/// - T_&lt;Name&gt;_D.png (BaseColor / Albedo)
/// - T_&lt;Name&gt;_N.png (Normal Map DirectX с инверсией зеленого канала Y из OpenGL)
/// - T_&lt;Name&gt;_ORM.png (R=AO, G=Roughness, B=Metallic)
/// - T_&lt;Name&gt;_M.png (Opacity / Alpha Mask)
/// </summary>
public sealed partial class TexturePipelineService
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".tga"
    };

    private static readonly int[] AllowedPotSizes = [512, 1024, 2048, 4096];

    public TextureConversionSummary ProcessForModKit(JobContext context)
        => ProcessForTarget(context, TargetTextureProfile.Ue5Inzoi);

    public TextureConversionSummary ProcessForTarget(JobContext context, TargetTextureProfile profile)
    {
        var assetPrefix = SanitizeToken(context.Manifest.AssetName);
        if (string.IsNullOrWhiteSpace(assetPrefix))
        {
            assetPrefix = "Asset";
        }

        var outputDir = string.IsNullOrWhiteSpace(context.Manifest.TexturesDir)
            ? Path.Combine(context.JobDirectory, "Textures")
            : context.Manifest.TexturesDir;
        Directory.CreateDirectory(outputDir);

        var sourceFiles = CollectSourceTextureFiles(context, outputDir);
        if (sourceFiles.Count == 0)
        {
            context.Log("[TexturePipeline] Исходные текстуры не найдены — конвертация PBR пропущена.");
            return new TextureConversionSummary(0, 0, 0, 0, []);
        }

        var grouped = GroupTexturesByMaterialSet(sourceFiles, assetPrefix);
        var generated = new List<string>();
        var diffuseCount = 0;
        var normalCount = 0;
        var ormCount = 0;
        var maskCount = 0;

        foreach (var (setName, files) in grouped)
        {
            var baseTag = grouped.Count == 1
                ? $"T_{assetPrefix}"
                : $"T_{assetPrefix}_{SanitizeToken(setName)}";

            var diffuseSrc = FindFirstByRole(files, TextureRole.Diffuse);
            var normalSrc = FindFirstByRole(files, TextureRole.Normal);
            var aoSrc = FindFirstByRole(files, TextureRole.Ao);
            var roughSrc = FindFirstByRole(files, TextureRole.Roughness);
            var glossSrc = FindFirstByRole(files, TextureRole.Glossiness);
            var metalSrc = FindFirstByRole(files, TextureRole.Metallic);
            var maskSrc = FindFirstByRole(files, TextureRole.Mask);

            if (profile == TargetTextureProfile.Ue5Inzoi)
            {
                if (diffuseSrc is not null)
                {
                    var outDiffuse = Path.Combine(outputDir, $"{baseTag}_D.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(diffuseSrc));
                    SavePng(outDiffuse, bmp);
                    generated.Add(outDiffuse);
                    diffuseCount++;
                    context.Log($"[TexturePipeline/UE5] BaseColor -> {Path.GetFileName(outDiffuse)} ({bmp.PixelWidth}x{bmp.PixelHeight})");
                }

                if (normalSrc is not null)
                {
                    var outNormal = Path.Combine(outputDir, $"{baseTag}_N.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(normalSrc));
                    var alreadyDx = IsAlreadyDirectXNormal(normalSrc);
                    if (!alreadyDx)
                    {
                        bmp = InvertGreenChannel(bmp);
                    }
                    SavePng(outNormal, bmp);
                    generated.Add(outNormal);
                    normalCount++;
                    context.Log($"[TexturePipeline/UE5] Normal ({(alreadyDx ? "DirectX" : "OpenGL -> DirectX Y-Invert")}) -> {Path.GetFileName(outNormal)} ({bmp.PixelWidth}x{bmp.PixelHeight})");
                }

                if (aoSrc is not null || roughSrc is not null || glossSrc is not null || metalSrc is not null)
                {
                    var outOrm = Path.Combine(outputDir, $"{baseTag}_ORM.png");
                    var packed = PackOrmTexture(aoSrc, roughSrc, glossSrc, metalSrc);
                    SavePng(outOrm, packed);
                    generated.Add(outOrm);
                    ormCount++;
                    context.Log($"[TexturePipeline/UE5] Packed ORM (R=AO, G=Rough, B=Metal) -> {Path.GetFileName(outOrm)} ({packed.PixelWidth}x{packed.PixelHeight})");
                }

                if (maskSrc is not null)
                {
                    var outMask = Path.Combine(outputDir, $"{baseTag}_M.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(maskSrc));
                    SavePng(outMask, bmp);
                    generated.Add(outMask);
                    maskCount++;
                    context.Log($"[TexturePipeline/UE5] Mask/Opacity -> {Path.GetFileName(outMask)}");
                }
            }
            else
            {
                // Unity HDRP / URP: OpenGL Normal (БЕЗ инверсии Y из DAZ/Blender), MaskMap (R=Metallic, G=AO, B=Detail, A=Smoothness)
                if (diffuseSrc is not null)
                {
                    var outAlbedo = Path.Combine(outputDir, $"{baseTag}_Albedo.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(diffuseSrc));
                    SavePng(outAlbedo, bmp);
                    generated.Add(outAlbedo);
                    diffuseCount++;
                    context.Log($"[TexturePipeline/Unity] Albedo -> {Path.GetFileName(outAlbedo)} ({bmp.PixelWidth}x{bmp.PixelHeight})");
                }

                if (normalSrc is not null)
                {
                    var outNormal = Path.Combine(outputDir, $"{baseTag}_Normal.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(normalSrc));
                    var isDxSource = IsAlreadyDirectXNormal(normalSrc);
                    if (isDxSource)
                    {
                        bmp = InvertGreenChannel(bmp); // Приводим DirectX обратно в OpenGL для Unity
                    }
                    SavePng(outNormal, bmp);
                    generated.Add(outNormal);
                    normalCount++;
                    context.Log($"[TexturePipeline/Unity] Normal ({(isDxSource ? "DirectX -> OpenGL Y-Invert" : "OpenGL без инверсии Y")}) -> {Path.GetFileName(outNormal)}");
                }

                if (aoSrc is not null || roughSrc is not null || glossSrc is not null || metalSrc is not null)
                {
                    var outMaskMap = Path.Combine(outputDir, $"{baseTag}_MaskMap.png");
                    var maskBmp = PackUnityMaskMap(aoSrc, roughSrc, glossSrc, metalSrc);
                    SavePng(outMaskMap, maskBmp);
                    generated.Add(outMaskMap);
                    ormCount++;
                    context.Log($"[TexturePipeline/Unity] MaskMap (R=Metal, G=AO, B=Detail, A=Smoothness) -> {Path.GetFileName(outMaskMap)}");

                    if (profile == TargetTextureProfile.UnityUrp)
                    {
                        var outUrpMetal = Path.Combine(outputDir, $"{baseTag}_MetallicSmoothness.png");
                        var urpBmp = PackUnityUrpMetallicSmoothness(roughSrc, glossSrc, metalSrc);
                        SavePng(outUrpMetal, urpBmp);
                        generated.Add(outUrpMetal);
                        context.Log($"[TexturePipeline/Unity URP] MetallicSmoothness (_MetallicGlossMap: RGB=Metal, A=Smoothness) -> {Path.GetFileName(outUrpMetal)}");
                    }
                }

                if (maskSrc is not null)
                {
                    var outOpacity = Path.Combine(outputDir, $"{baseTag}_Alpha.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(maskSrc));
                    SavePng(outOpacity, bmp);
                    generated.Add(outOpacity);
                    maskCount++;
                }
            }
        }

        return new TextureConversionSummary(diffuseCount, normalCount, ormCount, maskCount, generated);
    }

    private static List<string> CollectSourceTextureFiles(JobContext context, string outputDir)
    {
        var candidates = new List<string>();
        var dirsToScan = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (Directory.Exists(outputDir))
        {
            dirsToScan.Add(outputDir);
        }

        // Проверяем .fbm папку рядом с FBX (DAZ Studio и Blender path_mode='COPY' складывают текстуры туда)
        if (!string.IsNullOrWhiteSpace(context.Manifest.FbxFilePath))
        {
            var fbxDir = Path.GetDirectoryName(context.Manifest.FbxFilePath);
            var fbxStem = Path.GetFileNameWithoutExtension(context.Manifest.FbxFilePath);
            if (!string.IsNullOrWhiteSpace(fbxDir))
            {
                var fbmCandidate = Path.Combine(fbxDir, $"{fbxStem}.fbm");
                if (Directory.Exists(fbmCandidate))
                {
                    dirsToScan.Add(fbmCandidate);
                }
            }
        }

        foreach (var dir in dirsToScan)
        {
            foreach (var file in Directory.GetFiles(dir, "*.*", SearchOption.TopDirectoryOnly))
            {
                var ext = Path.GetExtension(file);
                if (!SupportedExtensions.Contains(ext)) continue;

                // Пропускаем уже сконвертированные выходные файлы T_*_D/N/ORM/M.png
                var stem = Path.GetFileNameWithoutExtension(file);
                if (AlreadyConvertedRegex().IsMatch(stem)) continue;

                candidates.Add(file);
            }
        }

        return candidates;
    }

    private enum TextureRole
    {
        Unknown,
        Diffuse,
        Normal,
        Ao,
        Roughness,
        Glossiness,
        Metallic,
        Mask
    }

    private static TextureRole ClassifyRole(string filePath)
    {
        var stem = Path.GetFileNameWithoutExtension(filePath).ToLowerInvariant();

        if (stem.EndsWith("_orm") || stem.Contains("occlusionroughnessmetallic")) return TextureRole.Unknown;
        if (MatchesSuffixOrToken(stem, ["_n", "_nrm", "_norm", "_normal", "normalmap", "_bump", "bump", "_dx"])) return TextureRole.Normal;
        if (MatchesSuffixOrToken(stem, ["_ao", "_occlusion", "ambientocclusion", "_occ"])) return TextureRole.Ao;
        if (MatchesSuffixOrToken(stem, ["_gloss", "_glossiness", "gloss"])) return TextureRole.Glossiness;
        if (MatchesSuffixOrToken(stem, ["_r", "_rough", "_roughness", "roughness"])) return TextureRole.Roughness;
        if (MatchesSuffixOrToken(stem, ["_m", "_metal", "_metallic", "_metalness", "metallic"])) return TextureRole.Metallic;
        if (MatchesSuffixOrToken(stem, ["_o", "_opacity", "_alpha", "_mask", "_cutout", "transparency"])) return TextureRole.Mask;
        if (MatchesSuffixOrToken(stem, ["_d", "_diff", "_diffuse", "_albedo", "_basecolor", "_base_color", "_color", "_col", "albedo", "diffuse"])) return TextureRole.Diffuse;

        return TextureRole.Unknown;
    }

    private static bool MatchesSuffixOrToken(string stem, string[] markers)
    {
        foreach (var marker in markers)
        {
            if (stem.EndsWith(marker, StringComparison.Ordinal)) return true;
            if (stem.Contains($"{marker}_", StringComparison.Ordinal)) return true;
            if (!marker.StartsWith('_') && stem.Contains(marker, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    private static Dictionary<string, List<string>> GroupTexturesByMaterialSet(List<string> files, string defaultSet)
    {
        var groups = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            var role = ClassifyRole(file);
            if (role == TextureRole.Unknown) continue;

            var stem = Path.GetFileNameWithoutExtension(file);
            var setKey = StripRoleToken(stem);
            if (string.IsNullOrWhiteSpace(setKey))
            {
                setKey = defaultSet;
            }

            if (!groups.TryGetValue(setKey, out var list))
            {
                list = [];
                groups[setKey] = list;
            }
            list.Add(file);
        }

        if (groups.Count == 0 && files.Count > 0)
        {
            groups[defaultSet] = files;
        }

        return groups;
    }

    private static string StripRoleToken(string stem)
    {
        var cleaned = Regex.Replace(
            stem,
            @"(_(base_?color|diffuse|albedo|color|normal|nrm|norm|bump|roughness|rough|glossiness|gloss|metallic|metalness|metal|ambient_?occlusion|occlusion|opacity|alpha|mask|cutout|dx|ao|col|diff|d|n|r|m|o))$",
            "",
            RegexOptions.IgnoreCase);
        return SanitizeToken(cleaned);
    }

    private static string? FindFirstByRole(List<string> files, TextureRole targetRole)
    {
        return files.FirstOrDefault(f => ClassifyRole(f) == targetRole);
    }

    private static bool IsAlreadyDirectXNormal(string path)
    {
        var stem = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
        return stem.Contains("directx") || stem.EndsWith("_dx") || stem.Contains("_n_dx");
    }

    private static BitmapSource LoadAsBgra32(string path)
    {
        var ext = Path.GetExtension(path);
        BitmapSource raw = ext.Equals(".tga", StringComparison.OrdinalIgnoreCase)
            ? DecodeTga(path)
            : DecodeStandardBitmap(path);

        if (raw.Format != PixelFormats.Bgra32)
        {
            raw = new FormatConvertedBitmap(raw, PixelFormats.Bgra32, null, 0);
        }
        raw.Freeze();
        return raw;
    }

    private static BitmapSource DecodeStandardBitmap(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        frame.Freeze();
        return frame;
    }

    private static BitmapSource DecodeTga(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 18)
        {
            throw new InvalidDataException($"Некорректный заголовок TGA: {path}");
        }

        var idLength = bytes[0];
        var imageType = bytes[2];
        var width = BitConverter.ToUInt16(bytes, 12);
        var height = BitConverter.ToUInt16(bytes, 14);
        var bpp = bytes[16];
        var descriptor = bytes[17];
        var topToBottom = (descriptor & 0x20) != 0;

        if (width == 0 || height == 0 || (bpp != 8 && bpp != 24 && bpp != 32))
        {
            throw new NotSupportedException($"Неподдерживаемый формат TGA ({bpp} bpp, type {imageType}): {path}");
        }

        var bytesPerPixel = bpp / 8;
        var offset = 18 + idLength;
        var totalPixels = width * height;
        var bgra = new byte[totalPixels * 4];

        void WritePixel(int pixelIdx, int srcOffset)
        {
            var row = pixelIdx / width;
            var col = pixelIdx % width;
            var targetRow = topToBottom ? row : (height - 1 - row);
            var dst = (targetRow * width + col) * 4;

            if (bytesPerPixel == 1)
            {
                var g = bytes[srcOffset];
                bgra[dst] = g;
                bgra[dst + 1] = g;
                bgra[dst + 2] = g;
                bgra[dst + 3] = 255;
            }
            else if (bytesPerPixel == 3)
            {
                bgra[dst] = bytes[srcOffset];
                bgra[dst + 1] = bytes[srcOffset + 1];
                bgra[dst + 2] = bytes[srcOffset + 2];
                bgra[dst + 3] = 255;
            }
            else
            {
                bgra[dst] = bytes[srcOffset];
                bgra[dst + 1] = bytes[srcOffset + 1];
                bgra[dst + 2] = bytes[srcOffset + 2];
                bgra[dst + 3] = bytes[srcOffset + 3];
            }
        }

        if (imageType is 2 or 3)
        {
            for (var p = 0; p < totalPixels; p++)
            {
                WritePixel(p, offset + p * bytesPerPixel);
            }
        }
        else if (imageType is 10 or 11)
        {
            var p = 0;
            while (p < totalPixels && offset < bytes.Length)
            {
                var header = bytes[offset++];
                var count = (header & 0x7F) + 1;
                if ((header & 0x80) != 0)
                {
                    for (var k = 0; k < count && p < totalPixels; k++)
                    {
                        WritePixel(p++, offset);
                    }
                    offset += bytesPerPixel;
                }
                else
                {
                    for (var k = 0; k < count && p < totalPixels; k++)
                    {
                        WritePixel(p++, offset);
                        offset += bytesPerPixel;
                    }
                }
            }
        }
        else
        {
            throw new NotSupportedException($"Неподдерживаемый тип сжатия TGA ({imageType}): {path}");
        }

        var wb = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, bgra, width * 4);
        wb.Freeze();
        return wb;
    }

    private static BitmapSource ResizeToNearestPowerOfTwo(BitmapSource source, int? forcedWidth = null, int? forcedHeight = null)
    {
        var targetW = forcedWidth ?? NearestAllowedPot(source.PixelWidth);
        var targetH = forcedHeight ?? NearestAllowedPot(source.PixelHeight);

        if (source.PixelWidth == targetW && source.PixelHeight == targetH)
        {
            return source;
        }

        var scaleX = (double)targetW / source.PixelWidth;
        var scaleY = (double)targetH / source.PixelHeight;
        var scaled = new TransformedBitmap(source, new ScaleTransform(scaleX, scaleY));
        var bgra = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);
        bgra.Freeze();
        return bgra;
    }

    private static int NearestAllowedPot(int dim)
    {
        var best = AllowedPotSizes[0];
        var bestDist = Math.Abs(dim - best);
        foreach (var candidate in AllowedPotSizes)
        {
            var dist = Math.Abs(dim - candidate);
            if (dist < bestDist)
            {
                best = candidate;
                bestDist = dist;
            }
        }
        return best;
    }

    private static BitmapSource InvertGreenChannel(BitmapSource source)
    {
        var width = source.PixelWidth;
        var height = source.PixelHeight;
        var stride = width * 4;
        var pixels = new byte[height * stride];
        source.CopyPixels(pixels, stride, 0);

        for (var i = 0; i < pixels.Length; i += 4)
        {
            // Bgra32: index+1 is Green (Y) channel
            pixels[i + 1] = (byte)(255 - pixels[i + 1]);
        }

        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }

    private static BitmapSource PackOrmTexture(string? aoPath, string? roughPath, string? glossPath, string? metalPath)
    {
        var firstValid = aoPath ?? roughPath ?? glossPath ?? metalPath
            ?? throw new InvalidOperationException("Нет ни одного канала для упаковки ORM.");
        var refBmp = LoadAsBgra32(firstValid);
        var width = NearestAllowedPot(refBmp.PixelWidth);
        var height = NearestAllowedPot(refBmp.PixelHeight);
        var stride = width * 4;

        byte[]? ExtractLuma(string? filePath)
        {
            if (filePath is null) return null;
            var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(filePath), width, height);
            var buf = new byte[height * stride];
            bmp.CopyPixels(buf, stride, 0);
            var luma = new byte[width * height];
            for (var p = 0; p < luma.Length; p++)
            {
                var off = p * 4;
                // Взвешенная яркость (подходит и для grayscale, и для RGB)
                luma[p] = (byte)((buf[off + 2] * 77 + buf[off + 1] * 150 + buf[off] * 29) >> 8);
            }
            return luma;
        }

        var aoLuma = ExtractLuma(aoPath);
        var roughLuma = ExtractLuma(roughPath);
        var glossLuma = roughLuma is null ? ExtractLuma(glossPath) : null;
        var metalLuma = ExtractLuma(metalPath);

        var packed = new byte[height * stride];
        var pixelCount = width * height;
        for (var p = 0; p < pixelCount; p++)
        {
            var rAo = aoLuma is not null ? aoLuma[p] : (byte)255;
            var gRough = roughLuma is not null
                ? roughLuma[p]
                : glossLuma is not null
                    ? (byte)(255 - glossLuma[p])
                    : (byte)180;
            var bMetal = metalLuma is not null ? metalLuma[p] : (byte)0;

            var off = p * 4;
            // Bgra32: B, G, R, A
            packed[off] = bMetal;
            packed[off + 1] = gRough;
            packed[off + 2] = rAo;
            packed[off + 3] = 255;
        }

        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, packed, stride);
        result.Freeze();
        return result;
    }

    /// <summary>
    /// Упаковывает карту Unity HDRP/URP MaskMap: R=Metallic, G=AO, B=DetailMask (255), A=Smoothness (255 - Roughness).
    /// </summary>
    private static BitmapSource PackUnityMaskMap(string? aoPath, string? roughPath, string? glossPath, string? metalPath)
    {
        var firstValid = metalPath ?? aoPath ?? roughPath ?? glossPath
            ?? throw new InvalidOperationException("Нет ни одного канала для упаковки Unity MaskMap.");
        var refBmp = LoadAsBgra32(firstValid);
        var width = NearestAllowedPot(refBmp.PixelWidth);
        var height = NearestAllowedPot(refBmp.PixelHeight);
        var stride = width * 4;

        byte[]? ExtractLuma(string? filePath)
        {
            if (filePath is null) return null;
            var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(filePath), width, height);
            var buf = new byte[height * stride];
            bmp.CopyPixels(buf, stride, 0);
            var luma = new byte[width * height];
            for (var p = 0; p < luma.Length; p++)
            {
                var off = p * 4;
                luma[p] = (byte)((buf[off + 2] * 77 + buf[off + 1] * 150 + buf[off] * 29) >> 8);
            }
            return luma;
        }

        var aoLuma = ExtractLuma(aoPath);
        var roughLuma = ExtractLuma(roughPath);
        var glossLuma = roughLuma is null ? ExtractLuma(glossPath) : null;
        var metalLuma = ExtractLuma(metalPath);

        var packed = new byte[height * stride];
        var pixelCount = width * height;
        for (var p = 0; p < pixelCount; p++)
        {
            var rMetal = metalLuma is not null ? metalLuma[p] : (byte)0;
            var gAo = aoLuma is not null ? aoLuma[p] : (byte)255;
            byte bDetail = 255;
            var aSmooth = glossLuma is not null
                ? glossLuma[p]
                : roughLuma is not null
                    ? (byte)(255 - roughLuma[p])
                    : (byte)75;

            var off = p * 4;
            // Bgra32: B, G, R, A
            packed[off] = bDetail;
            packed[off + 1] = gAo;
            packed[off + 2] = rMetal;
            packed[off + 3] = aSmooth;
        }

        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, packed, stride);
        result.Freeze();
        return result;
    }

    private static BitmapSource PackUnityUrpMetallicSmoothness(string? roughPath, string? glossPath, string? metalPath)
    {
        var firstValid = metalPath ?? roughPath ?? glossPath
            ?? throw new InvalidOperationException("Нет каналов для Unity URP MetallicSmoothness.");
        var refBmp = LoadAsBgra32(firstValid);
        var width = NearestAllowedPot(refBmp.PixelWidth);
        var height = NearestAllowedPot(refBmp.PixelHeight);
        var stride = width * 4;

        byte[]? ExtractLuma(string? filePath)
        {
            if (filePath is null) return null;
            var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(filePath), width, height);
            var buf = new byte[height * stride];
            bmp.CopyPixels(buf, stride, 0);
            var luma = new byte[width * height];
            for (var p = 0; p < luma.Length; p++)
            {
                var off = p * 4;
                luma[p] = (byte)((buf[off + 2] * 77 + buf[off + 1] * 150 + buf[off] * 29) >> 8);
            }
            return luma;
        }

        var roughLuma = ExtractLuma(roughPath);
        var glossLuma = roughLuma is null ? ExtractLuma(glossPath) : null;
        var metalLuma = ExtractLuma(metalPath);

        var packed = new byte[height * stride];
        var pixelCount = width * height;
        for (var p = 0; p < pixelCount; p++)
        {
            var metal = metalLuma is not null ? metalLuma[p] : (byte)0;
            var smooth = glossLuma is not null
                ? glossLuma[p]
                : roughLuma is not null
                    ? (byte)(255 - roughLuma[p])
                    : (byte)75;

            var off = p * 4;
            packed[off] = metal;
            packed[off + 1] = metal;
            packed[off + 2] = metal;
            packed[off + 3] = smooth;
        }

        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, packed, stride);
        result.Freeze();
        return result;
    }

    public static NormalMapConvention ResolveStationNormalConvention(NodeType station)
    {
        var conv = StationCapabilities.ForStation(station).NormalConvention;
        return conv.Equals("DirectX", StringComparison.OrdinalIgnoreCase)
            ? NormalMapConvention.DirectX
            : NormalMapConvention.OpenGL;
    }

    public static PbrWorkflow ResolveStationPbrWorkflow(NodeType station)
        => station switch
        {
            NodeType.Blender or NodeType.Unreal or NodeType.ModKit or NodeType.Unity => PbrWorkflow.MetalRough,
            _ => PbrWorkflow.MetalRough
        };

    public static NormalMapConvention DetectNormalMapConvention(string? pathOrToken, NodeType? stationHint = null)
    {
        if (!string.IsNullOrWhiteSpace(pathOrToken))
        {
            var token = Path.GetFileNameWithoutExtension(pathOrToken).Trim().ToLowerInvariant();
            if (token.Length == 0)
            {
                token = pathOrToken.Trim().ToLowerInvariant();
            }

            if (token.Contains("directx", StringComparison.Ordinal)
                || token.EndsWith("_dx", StringComparison.Ordinal)
                || token.Contains("_n_dx", StringComparison.Ordinal)
                || token.Equals("dx", StringComparison.Ordinal))
            {
                return NormalMapConvention.DirectX;
            }

            if (token.Contains("opengl", StringComparison.Ordinal)
                || token.EndsWith("_gl", StringComparison.Ordinal)
                || token.Contains("_n_gl", StringComparison.Ordinal)
                || token.Equals("gl", StringComparison.Ordinal))
            {
                return NormalMapConvention.OpenGL;
            }
        }

        return stationHint.HasValue
            ? ResolveStationNormalConvention(stationHint.Value)
            : NormalMapConvention.OpenGL;
    }

    /// <summary>
    /// Конвертирует Normal Map между OpenGL (+Y) и DirectX (-Y) с инверсией зеленого канала.
    /// Возвращает true, если канал Y был инвертирован.
    /// </summary>
    public bool ConvertNormalMapFormat(
        string sourcePath,
        string outputPath,
        NormalMapConvention targetConvention,
        NormalMapConvention sourceHint = NormalMapConvention.Auto)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);

        var srcConv = sourceHint == NormalMapConvention.Auto
            ? DetectNormalMapConvention(sourcePath)
            : sourceHint;
        var dstConv = targetConvention == NormalMapConvention.Auto
            ? NormalMapConvention.OpenGL
            : targetConvention;

        var bmp = LoadAsBgra32(sourcePath);
        var flipped = srcConv != dstConv;
        if (flipped)
        {
            bmp = InvertGreenChannel(bmp);
        }

        SavePng(outputPath, bmp);
        return flipped;
    }

    public bool EnsureNormalMapForStation(
        string sourcePath,
        string outputPath,
        NodeType targetStation,
        NodeType? sourceStation = null)
    {
        var sourceHint = sourceStation.HasValue
            ? ResolveStationNormalConvention(sourceStation.Value)
            : DetectNormalMapConvention(sourcePath);
        var targetConvention = ResolveStationNormalConvention(targetStation);
        return ConvertNormalMapFormat(sourcePath, outputPath, targetConvention, sourceHint);
    }

    /// <summary>
    /// Конвертирует UE5/ModKit/Max _ORM (R=AO, G=Roughness, B=Metallic)
    /// в Unity _MaskMap (R=Metallic, G=AO, B=255, A=Smoothness) и опционально URP _MetallicSmoothness.
    /// </summary>
    public void ConvertOrmToUnityMaskMap(
        string ormPath,
        string outputMaskMapPath,
        string? outputUrpMetallicSmoothnessPath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ormPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputMaskMapPath);

        var bmp = LoadAsBgra32(ormPath);
        var width = bmp.PixelWidth;
        var height = bmp.PixelHeight;
        var stride = width * 4;
        var srcPixels = new byte[height * stride];
        bmp.CopyPixels(srcPixels, stride, 0);

        var maskPixels = new byte[height * stride];
        var urpPixels = !string.IsNullOrWhiteSpace(outputUrpMetallicSmoothnessPath)
            ? new byte[height * stride]
            : null;

        for (var off = 0; off < srcPixels.Length; off += 4)
        {
            // Bgra32: [0]=B (Metallic), [1]=G (Roughness), [2]=R (AO)
            var bMetal = srcPixels[off];
            var gRough = srcPixels[off + 1];
            var rAo = srcPixels[off + 2];
            var smoothness = (byte)(255 - gRough);

            // Unity MaskMap (Bgra32): B=255 (Detail), G=AO, R=Metallic, A=Smoothness
            maskPixels[off] = 255;
            maskPixels[off + 1] = rAo;
            maskPixels[off + 2] = bMetal;
            maskPixels[off + 3] = smoothness;

            if (urpPixels is not null)
            {
                urpPixels[off] = bMetal;
                urpPixels[off + 1] = bMetal;
                urpPixels[off + 2] = bMetal;
                urpPixels[off + 3] = smoothness;
            }
        }

        var maskBmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, maskPixels, stride);
        maskBmp.Freeze();
        SavePng(outputMaskMapPath, maskBmp);

        if (urpPixels is not null && !string.IsNullOrWhiteSpace(outputUrpMetallicSmoothnessPath))
        {
            var urpBmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, urpPixels, stride);
            urpBmp.Freeze();
            SavePng(outputUrpMetallicSmoothnessPath, urpBmp);
        }
    }

    /// <summary>
    /// Конвертирует Unity _MaskMap (R=Metallic, G=AO, A=Smoothness)
    /// в UE5/ModKit/Max _ORM (R=AO, G=Roughness, B=Metallic, A=255).
    /// </summary>
    public void ConvertUnityMaskMapToOrm(string maskMapPath, string outputOrmPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(maskMapPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputOrmPath);

        var bmp = LoadAsBgra32(maskMapPath);
        var width = bmp.PixelWidth;
        var height = bmp.PixelHeight;
        var stride = width * 4;
        var srcPixels = new byte[height * stride];
        bmp.CopyPixels(srcPixels, stride, 0);

        var ormPixels = new byte[height * stride];
        for (var off = 0; off < srcPixels.Length; off += 4)
        {
            // Unity MaskMap (Bgra32): [1]=G (AO), [2]=R (Metallic), [3]=A (Smoothness)
            var gAo = srcPixels[off + 1];
            var rMetal = srcPixels[off + 2];
            var aSmooth = srcPixels[off + 3];
            var rough = (byte)(255 - aSmooth);

            // ORM (Bgra32): [0]=B (Metallic), [1]=G (Roughness), [2]=R (AO), [3]=255
            ormPixels[off] = rMetal;
            ormPixels[off + 1] = rough;
            ormPixels[off + 2] = gAo;
            ormPixels[off + 3] = 255;
        }

        var ormBmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, ormPixels, stride);
        ormBmp.Freeze();
        SavePng(outputOrmPath, ormBmp);
    }

    public PackedChannelPaths UnpackOrmChannels(string ormPath, string outputDir, string assetPrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ormPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDir);
        Directory.CreateDirectory(outputDir);

        var cleanPrefix = string.IsNullOrWhiteSpace(assetPrefix) ? "Asset" : SanitizeToken(assetPrefix);
        var bmp = LoadAsBgra32(ormPath);
        var width = bmp.PixelWidth;
        var height = bmp.PixelHeight;
        var stride = width * 4;
        var srcPixels = new byte[height * stride];
        bmp.CopyPixels(srcPixels, stride, 0);

        var aoBuf = new byte[height * stride];
        var roughBuf = new byte[height * stride];
        var metalBuf = new byte[height * stride];

        for (var off = 0; off < srcPixels.Length; off += 4)
        {
            var m = srcPixels[off];
            var r = srcPixels[off + 1];
            var a = srcPixels[off + 2];
            WriteGrayPixel(aoBuf, off, a);
            WriteGrayPixel(roughBuf, off, r);
            WriteGrayPixel(metalBuf, off, m);
        }

        var aoOut = Path.Combine(outputDir, $"{cleanPrefix}_AO.png");
        var roughOut = Path.Combine(outputDir, $"{cleanPrefix}_Roughness.png");
        var metalOut = Path.Combine(outputDir, $"{cleanPrefix}_Metallic.png");
        SaveGrayscalePng(aoOut, width, height, stride, aoBuf);
        SaveGrayscalePng(roughOut, width, height, stride, roughBuf);
        SaveGrayscalePng(metalOut, width, height, stride, metalBuf);
        return new PackedChannelPaths(aoOut, roughOut, metalOut);
    }

    public PackedChannelPaths UnpackUnityMaskMapChannels(string maskMapPath, string outputDir, string assetPrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(maskMapPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDir);
        Directory.CreateDirectory(outputDir);

        var cleanPrefix = string.IsNullOrWhiteSpace(assetPrefix) ? "Asset" : SanitizeToken(assetPrefix);
        var bmp = LoadAsBgra32(maskMapPath);
        var width = bmp.PixelWidth;
        var height = bmp.PixelHeight;
        var stride = width * 4;
        var srcPixels = new byte[height * stride];
        bmp.CopyPixels(srcPixels, stride, 0);

        var metalBuf = new byte[height * stride];
        var aoBuf = new byte[height * stride];
        var smoothBuf = new byte[height * stride];
        var roughBuf = new byte[height * stride];

        for (var off = 0; off < srcPixels.Length; off += 4)
        {
            var ao = srcPixels[off + 1];
            var metal = srcPixels[off + 2];
            var smooth = srcPixels[off + 3];
            var rough = (byte)(255 - smooth);
            WriteGrayPixel(metalBuf, off, metal);
            WriteGrayPixel(aoBuf, off, ao);
            WriteGrayPixel(smoothBuf, off, smooth);
            WriteGrayPixel(roughBuf, off, rough);
        }

        var aoOut = Path.Combine(outputDir, $"{cleanPrefix}_AO.png");
        var roughOut = Path.Combine(outputDir, $"{cleanPrefix}_Roughness.png");
        var metalOut = Path.Combine(outputDir, $"{cleanPrefix}_Metallic.png");
        var smoothOut = Path.Combine(outputDir, $"{cleanPrefix}_Smoothness.png");
        SaveGrayscalePng(aoOut, width, height, stride, aoBuf);
        SaveGrayscalePng(roughOut, width, height, stride, roughBuf);
        SaveGrayscalePng(metalOut, width, height, stride, metalBuf);
        SaveGrayscalePng(smoothOut, width, height, stride, smoothBuf);
        return new PackedChannelPaths(aoOut, roughOut, metalOut, smoothOut);
    }

    /// <summary>
    /// Преобразует набор карт Specular/Glossiness (Diffuse, Specular, Glossiness)
    /// в Metallic/Roughness (BaseColor, Roughness, Metallic) по формуле glTF 2.0.
    /// </summary>
    public (string BaseColorPath, string RoughnessPath, string MetallicPath) ConvertSpecGlossToMetalRoughMaps(
        string? diffusePath,
        string? specularPath,
        string? glossPath,
        string outputDir,
        string assetPrefix,
        int fallbackWidth = 8,
        int fallbackHeight = 8)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDir);
        Directory.CreateDirectory(outputDir);
        var cleanPrefix = string.IsNullOrWhiteSpace(assetPrefix) ? "Asset" : SanitizeToken(assetPrefix);

        var firstPath = new[] { diffusePath, specularPath, glossPath }.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p));
        int width = Math.Max(1, fallbackWidth);
        int height = Math.Max(1, fallbackHeight);
        if (firstPath is not null)
        {
            var refBmp = LoadAsBgra32(firstPath);
            width = refBmp.PixelWidth;
            height = refBmp.PixelHeight;
        }

        var stride = width * 4;
        var pixelCount = width * height;
        var diffBytes = LoadPixelsOrSolid(diffusePath, width, height, 204, 204, 204, 255);
        var specBytes = LoadPixelsOrSolid(specularPath, width, height, 59, 59, 59, 255);
        var glossBytes = LoadPixelsOrSolid(glossPath, width, height, 128, 128, 128, 255);

        var baseColorBuf = new byte[height * stride];
        var roughBuf = new byte[height * stride];
        var metalBuf = new byte[height * stride];

        const double dielectricF0 = 0.04;
        const double epsilon = 1e-6;

        for (var p = 0; p < pixelCount; p++)
        {
            var off = p * 4;
            var diffR = SrgbByteToLinear(diffBytes[off + 2]);
            var diffG = SrgbByteToLinear(diffBytes[off + 1]);
            var diffB = SrgbByteToLinear(diffBytes[off]);
            var diffA = diffBytes[off + 3];

            var specR = SrgbByteToLinear(specBytes[off + 2]);
            var specG = SrgbByteToLinear(specBytes[off + 1]);
            var specB = SrgbByteToLinear(specBytes[off]);

            var glossByte = (byte)((glossBytes[off + 2] * 77 + glossBytes[off + 1] * 150 + glossBytes[off] * 29) >> 8);
            var roughByte = (byte)(255 - glossByte);

            var maxSpec = Math.Max(specR, Math.Max(specG, specB));
            var oneMinusSpec = 1.0 - maxSpec;

            var diffBright = PerceivedBrightness(diffR, diffG, diffB);
            var specBright = PerceivedBrightness(specR, specG, specB);
            var metallic = SolveMetallic(diffBright, specBright, oneMinusSpec, dielectricF0);
            var metalByte = (byte)Math.Clamp((int)Math.Round(metallic * 255.0), 0, 255);

            var baseDiffScale = oneMinusSpec / (1.0 - dielectricF0) / Math.Max(1.0 - metallic, epsilon);
            var baseDiffR = diffR * baseDiffScale;
            var baseDiffG = diffG * baseDiffScale;
            var baseDiffB = diffB * baseDiffScale;

            var metalBlendInv = dielectricF0 * (1.0 - metallic);
            var metalDiv = Math.Max(metallic, epsilon);
            var baseSpecR = (specR - metalBlendInv) / metalDiv;
            var baseSpecG = (specG - metalBlendInv) / metalDiv;
            var baseSpecB = (specB - metalBlendInv) / metalDiv;

            var t = metallic * metallic;
            var baseR = Math.Clamp(baseDiffR * (1.0 - t) + baseSpecR * t, 0.0, 1.0);
            var baseG = Math.Clamp(baseDiffG * (1.0 - t) + baseSpecG * t, 0.0, 1.0);
            var baseB = Math.Clamp(baseDiffB * (1.0 - t) + baseSpecB * t, 0.0, 1.0);

            baseColorBuf[off] = LinearToSrgbByte(baseB);
            baseColorBuf[off + 1] = LinearToSrgbByte(baseG);
            baseColorBuf[off + 2] = LinearToSrgbByte(baseR);
            baseColorBuf[off + 3] = diffA;

            WriteGrayPixel(roughBuf, off, roughByte);
            WriteGrayPixel(metalBuf, off, metalByte);
        }

        var baseOut = Path.Combine(outputDir, $"{cleanPrefix}_BaseColor.png");
        var roughOut = Path.Combine(outputDir, $"{cleanPrefix}_Roughness.png");
        var metalOut = Path.Combine(outputDir, $"{cleanPrefix}_Metallic.png");
        SavePng(baseOut, CreateFrozenBitmap(width, height, stride, baseColorBuf));
        SaveGrayscalePng(roughOut, width, height, stride, roughBuf);
        SaveGrayscalePng(metalOut, width, height, stride, metalBuf);
        return (baseOut, roughOut, metalOut);
    }

    /// <summary>
    /// Преобразует набор карт Metallic/Roughness (BaseColor, Metallic, Roughness)
    /// в Specular/Glossiness (Diffuse, Specular, Glossiness) по формуле glTF 2.0.
    /// </summary>
    public (string DiffusePath, string SpecularPath, string GlossinessPath) ConvertMetalRoughToSpecGlossMaps(
        string? baseColorPath,
        string? metallicPath,
        string? roughnessPath,
        string outputDir,
        string assetPrefix,
        int fallbackWidth = 8,
        int fallbackHeight = 8)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDir);
        Directory.CreateDirectory(outputDir);
        var cleanPrefix = string.IsNullOrWhiteSpace(assetPrefix) ? "Asset" : SanitizeToken(assetPrefix);

        var firstPath = new[] { baseColorPath, metallicPath, roughnessPath }.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p));
        int width = Math.Max(1, fallbackWidth);
        int height = Math.Max(1, fallbackHeight);
        if (firstPath is not null)
        {
            var refBmp = LoadAsBgra32(firstPath);
            width = refBmp.PixelWidth;
            height = refBmp.PixelHeight;
        }

        var stride = width * 4;
        var pixelCount = width * height;
        var baseBytes = LoadPixelsOrSolid(baseColorPath, width, height, 204, 204, 204, 255);
        var metalBytes = LoadPixelsOrSolid(metallicPath, width, height, 0, 0, 0, 255);
        var roughBytes = LoadPixelsOrSolid(roughnessPath, width, height, 128, 128, 128, 255);

        var diffBuf = new byte[height * stride];
        var specBuf = new byte[height * stride];
        var glossBuf = new byte[height * stride];

        const double dielectricF0 = 0.04;
        const double epsilon = 1e-6;

        for (var p = 0; p < pixelCount; p++)
        {
            var off = p * 4;
            var baseR = SrgbByteToLinear(baseBytes[off + 2]);
            var baseG = SrgbByteToLinear(baseBytes[off + 1]);
            var baseB = SrgbByteToLinear(baseBytes[off]);
            var baseA = baseBytes[off + 3];

            var metalByte = (byte)((metalBytes[off + 2] * 77 + metalBytes[off + 1] * 150 + metalBytes[off] * 29) >> 8);
            var roughByte = (byte)((roughBytes[off + 2] * 77 + roughBytes[off + 1] * 150 + roughBytes[off] * 29) >> 8);
            var metallic = metalByte / 255.0;
            var glossByte = (byte)(255 - roughByte);

            var specR = Math.Clamp(dielectricF0 * (1.0 - metallic) + baseR * metallic, 0.0, 1.0);
            var specG = Math.Clamp(dielectricF0 * (1.0 - metallic) + baseG * metallic, 0.0, 1.0);
            var specB = Math.Clamp(dielectricF0 * (1.0 - metallic) + baseB * metallic, 0.0, 1.0);
            var maxSpec = Math.Max(specR, Math.Max(specG, specB));
            var oneMinusSpec = Math.Max(1.0 - maxSpec, epsilon);

            var diffScale = (1.0 - dielectricF0) * (1.0 - metallic) / oneMinusSpec;
            var diffR = Math.Clamp(baseR * diffScale, 0.0, 1.0);
            var diffG = Math.Clamp(baseG * diffScale, 0.0, 1.0);
            var diffB = Math.Clamp(baseB * diffScale, 0.0, 1.0);

            diffBuf[off] = LinearToSrgbByte(diffB);
            diffBuf[off + 1] = LinearToSrgbByte(diffG);
            diffBuf[off + 2] = LinearToSrgbByte(diffR);
            diffBuf[off + 3] = baseA;

            specBuf[off] = LinearToSrgbByte(specB);
            specBuf[off + 1] = LinearToSrgbByte(specG);
            specBuf[off + 2] = LinearToSrgbByte(specR);
            specBuf[off + 3] = 255;

            WriteGrayPixel(glossBuf, off, glossByte);
        }

        var diffOut = Path.Combine(outputDir, $"{cleanPrefix}_Diffuse.png");
        var specOut = Path.Combine(outputDir, $"{cleanPrefix}_Specular.png");
        var glossOut = Path.Combine(outputDir, $"{cleanPrefix}_Glossiness.png");
        SavePng(diffOut, CreateFrozenBitmap(width, height, stride, diffBuf));
        SavePng(specOut, CreateFrozenBitmap(width, height, stride, specBuf));
        SaveGrayscalePng(glossOut, width, height, stride, glossBuf);
        return (diffOut, specOut, glossOut);
    }

    /// <summary>
    /// Сквозной конвертер materials_spec.json и связанных PBR-карт между любыми из 6 станций:
    /// - OpenGL <-> DirectX Y-flip нормалей по таблице StationCapabilities
    /// - SpecGloss <-> MetalRough конвертация карт и скаляров
    /// - Упаковка / распаковка _ORM (UE5/ModKit/Max) <-> Unity _MaskMap (+ _MetallicSmoothness)
    /// </summary>
    public MaterialSpecConversionResult ConvertMaterialsSpecForStation(
        string sourceSpecPath,
        NodeType targetStation,
        string? outputDir = null,
        string? outputSpecPath = null,
        NodeType? sourceStationOverride = null,
        PbrWorkflow? targetWorkflowOverride = null,
        bool convertTextureFiles = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceSpecPath);
        if (!File.Exists(sourceSpecPath))
        {
            throw new FileNotFoundException($"Файл materials_spec.json не найден: {sourceSpecPath}", sourceSpecPath);
        }

        var rawJson = File.ReadAllText(sourceSpecPath);
        var rootObj = JsonNode.Parse(rawJson)?.AsObject()
            ?? throw new InvalidDataException($"Некорректный JSON в {sourceSpecPath}");

        var specDir = Path.GetDirectoryName(Path.GetFullPath(sourceSpecPath)) ?? Environment.CurrentDirectory;
        var resolvedOutSpecPath = !string.IsNullOrWhiteSpace(outputSpecPath)
            ? Path.GetFullPath(outputSpecPath)
            : Path.Combine(
                !string.IsNullOrWhiteSpace(outputDir) ? Path.GetFullPath(outputDir) : Path.Combine(specDir, $"Materials_{targetStation}"),
                "materials_spec.json");
        var resolvedOutDir = !string.IsNullOrWhiteSpace(outputDir)
            ? Path.GetFullPath(outputDir)
            : Path.GetDirectoryName(resolvedOutSpecPath) ?? specDir;
        Directory.CreateDirectory(resolvedOutDir);

        var sourceStationStr = TryGetNodeString(rootObj["sourceStation"]);
        var sourceStation = sourceStationOverride ?? ParseStationToken(sourceStationStr, NodeType.DAZ);
        var normalFmtStr = TryGetNodeString(rootObj["normalFormat"]);
        var sourceNormalConv = !string.IsNullOrWhiteSpace(normalFmtStr)
            ? DetectNormalMapConvention(normalFmtStr, sourceStation)
            : ResolveStationNormalConvention(sourceStation);
        var targetNormalConv = ResolveStationNormalConvention(targetStation);

        var materialsArr = rootObj["materials"] as JsonArray ?? [];
        var sourceWorkflow = DetectSpecWorkflow(rootObj, materialsArr);
        var targetWorkflow = targetWorkflowOverride is null or PbrWorkflow.Auto
            ? ResolveStationPbrWorkflow(targetStation)
            : targetWorkflowOverride.Value;

        var generatedFiles = new List<string>();
        var uniqueTextureOut = new List<string>();
        var normalCount = 0;
        var ormMaskCount = 0;
        var workflowCount = 0;

        void RegisterOutTex(string path)
        {
            var norm = path.Replace('\\', '/');
            if (!generatedFiles.Contains(norm, StringComparer.OrdinalIgnoreCase))
            {
                generatedFiles.Add(norm);
            }
            if (!uniqueTextureOut.Contains(norm, StringComparer.OrdinalIgnoreCase))
            {
                uniqueTextureOut.Add(norm);
            }
        }

        for (var idx = 0; idx < materialsArr.Count; idx++)
        {
            if (materialsArr[idx] is not JsonObject matObj)
            {
                continue;
            }

            var rawMatName = TryGetNodeString(matObj["name"]);
            var matPrefix = SanitizeToken(string.IsNullOrWhiteSpace(rawMatName) ? $"Material_{idx}" : rawMatName);
            var texturesObj = matObj["textures"] as JsonObject ?? new JsonObject();
            matObj["textures"] = texturesObj;

            // 1. Скалярное преобразование SpecGloss <-> MetalRough
            var scalarConverted = ConvertMaterialScalars(matObj, sourceWorkflow, targetWorkflow);
            if (scalarConverted)
            {
                workflowCount++;
            }

            // Поиск исходных путей текстур
            var diffuseFile = ResolveExistingTexturePath(texturesObj, ["diffuse", "baseColor", "albedo"], specDir);
            var specularFile = ResolveExistingTexturePath(texturesObj, ["specular", "specularColor"], specDir);
            var glossFile = ResolveExistingTexturePath(texturesObj, ["glossiness", "gloss"], specDir);
            var metallicFile = ResolveExistingTexturePath(texturesObj, ["metallic", "metalness"], specDir);
            var roughnessFile = ResolveExistingTexturePath(texturesObj, ["roughness", "rough"], specDir);
            var aoFile = ResolveExistingTexturePath(texturesObj, ["ao", "ambientOcclusion", "occlusion"], specDir);
            var normalFile = ResolveExistingTexturePath(texturesObj, ["normal", "normalMap", "bump"], specDir);
            var ormFile = ResolveExistingTexturePath(texturesObj, ["orm", "arm"], specDir);
            var maskMapFile = ResolveExistingTexturePath(texturesObj, ["maskMap", "unityMaskMap", "metallicSmoothness"], specDir);
            var opacityFile = ResolveExistingTexturePath(texturesObj, ["opacity", "opacityMask", "alpha", "mask", "cutout"], specDir);

            if (convertTextureFiles)
            {
                // 2. SpecGloss <-> MetalRough для карт
                if (sourceWorkflow != targetWorkflow ||
                    (targetWorkflow == PbrWorkflow.MetalRough && (specularFile is not null || glossFile is not null) && roughnessFile is null && metallicFile is null))
                {
                    if (targetWorkflow == PbrWorkflow.MetalRough && (diffuseFile is not null || specularFile is not null || glossFile is not null))
                    {
                        var (baseOut, roughOut, metalOut) = ConvertSpecGlossToMetalRoughMaps(
                            diffuseFile, specularFile, glossFile, resolvedOutDir, matPrefix);
                        diffuseFile = baseOut;
                        roughnessFile = roughOut;
                        metallicFile = metalOut;
                        texturesObj["diffuse"] = baseOut.Replace('\\', '/');
                        texturesObj["baseColor"] = baseOut.Replace('\\', '/');
                        texturesObj["roughness"] = roughOut.Replace('\\', '/');
                        texturesObj["metallic"] = metalOut.Replace('\\', '/');
                        RegisterOutTex(baseOut);
                        RegisterOutTex(roughOut);
                        RegisterOutTex(metalOut);
                        if (!scalarConverted)
                        {
                            workflowCount++;
                        }
                    }
                    else if (targetWorkflow == PbrWorkflow.SpecGloss && (diffuseFile is not null || metallicFile is not null || roughnessFile is not null))
                    {
                        var (diffOut, specOut, glossOut) = ConvertMetalRoughToSpecGlossMaps(
                            diffuseFile, metallicFile, roughnessFile, resolvedOutDir, matPrefix);
                        diffuseFile = diffOut;
                        specularFile = specOut;
                        glossFile = glossOut;
                        texturesObj["diffuse"] = diffOut.Replace('\\', '/');
                        texturesObj["specular"] = specOut.Replace('\\', '/');
                        texturesObj["glossiness"] = glossOut.Replace('\\', '/');
                        RegisterOutTex(diffOut);
                        RegisterOutTex(specOut);
                        RegisterOutTex(glossOut);
                        if (!scalarConverted)
                        {
                            workflowCount++;
                        }
                    }
                }

                // 3. Normal Map OpenGL <-> DirectX Y-flip
                if (normalFile is not null)
                {
                    var normOutName = targetStation == NodeType.Unity
                        ? $"T_{matPrefix}_Normal.png"
                        : $"T_{matPrefix}_N.png";
                    var normOut = Path.Combine(resolvedOutDir, normOutName);
                    var perMapSrcConv = DetectNormalMapConvention(normalFile, sourceStation);
                    if (!string.IsNullOrWhiteSpace(normalFmtStr) && perMapSrcConv == ResolveStationNormalConvention(sourceStation))
                    {
                        perMapSrcConv = sourceNormalConv;
                    }

                    if (ConvertNormalMapFormat(normalFile, normOut, targetNormalConv, perMapSrcConv))
                    {
                        normalCount++;
                    }
                    texturesObj["normal"] = normOut.Replace('\\', '/');
                    RegisterOutTex(normOut);
                }

                // 4. Упаковка / распаковка _ORM <-> Unity _MaskMap
                if (targetStation == NodeType.Unity)
                {
                    if (ormFile is not null && maskMapFile is null)
                    {
                        var maskOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_MaskMap.png");
                        var urpOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_MetallicSmoothness.png");
                        ConvertOrmToUnityMaskMap(ormFile, maskOut, urpOut);
                        texturesObj["maskMap"] = maskOut.Replace('\\', '/');
                        texturesObj["metallicSmoothness"] = urpOut.Replace('\\', '/');
                        texturesObj["orm"] = maskOut.Replace('\\', '/');
                        RegisterOutTex(maskOut);
                        RegisterOutTex(urpOut);
                        ormMaskCount++;
                    }
                    else if (maskMapFile is null && (aoFile is not null || roughnessFile is not null || glossFile is not null || metallicFile is not null))
                    {
                        var maskOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_MaskMap.png");
                        var urpOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_MetallicSmoothness.png");
                        SavePng(maskOut, PackUnityMaskMap(aoFile, roughnessFile, glossFile, metallicFile));
                        SavePng(urpOut, PackUnityUrpMetallicSmoothness(roughnessFile, glossFile, metallicFile));
                        texturesObj["maskMap"] = maskOut.Replace('\\', '/');
                        texturesObj["metallicSmoothness"] = urpOut.Replace('\\', '/');
                        texturesObj["orm"] = maskOut.Replace('\\', '/');
                        RegisterOutTex(maskOut);
                        RegisterOutTex(urpOut);
                        ormMaskCount++;
                    }
                }
                else if (targetStation is NodeType.Unreal or NodeType.ModKit or NodeType.Max3ds)
                {
                    if (maskMapFile is not null && ormFile is null)
                    {
                        var ormOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_ORM.png");
                        ConvertUnityMaskMapToOrm(maskMapFile, ormOut);
                        var unpacked = UnpackOrmChannels(ormOut, resolvedOutDir, $"T_{matPrefix}");
                        texturesObj["orm"] = ormOut.Replace('\\', '/');
                        RegisterOutTex(ormOut);
                        if (!string.IsNullOrWhiteSpace(unpacked.AoPath))
                        {
                            texturesObj["ao"] = unpacked.AoPath.Replace('\\', '/');
                            RegisterOutTex(unpacked.AoPath);
                        }
                        if (!string.IsNullOrWhiteSpace(unpacked.RoughnessPath))
                        {
                            texturesObj["roughness"] = unpacked.RoughnessPath.Replace('\\', '/');
                            RegisterOutTex(unpacked.RoughnessPath);
                        }
                        if (!string.IsNullOrWhiteSpace(unpacked.MetallicPath))
                        {
                            texturesObj["metallic"] = unpacked.MetallicPath.Replace('\\', '/');
                            RegisterOutTex(unpacked.MetallicPath);
                        }
                        ormMaskCount++;
                    }
                    else if (ormFile is null && (aoFile is not null || roughnessFile is not null || glossFile is not null || metallicFile is not null))
                    {
                        var ormOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_ORM.png");
                        SavePng(ormOut, PackOrmTexture(aoFile, roughnessFile, glossFile, metallicFile));
                        texturesObj["orm"] = ormOut.Replace('\\', '/');
                        RegisterOutTex(ormOut);
                        ormMaskCount++;
                    }
                }
                else if ((targetStation is NodeType.Blender or NodeType.DAZ) && (ormFile is not null || maskMapFile is not null) && roughnessFile is null && metallicFile is null)
                {
                    var unpacked = ormFile is not null
                        ? UnpackOrmChannels(ormFile, resolvedOutDir, $"T_{matPrefix}")
                        : UnpackUnityMaskMapChannels(maskMapFile!, resolvedOutDir, $"T_{matPrefix}");
                    if (!string.IsNullOrWhiteSpace(unpacked.AoPath))
                    {
                        texturesObj["ao"] = unpacked.AoPath.Replace('\\', '/');
                        RegisterOutTex(unpacked.AoPath);
                    }
                    if (!string.IsNullOrWhiteSpace(unpacked.RoughnessPath))
                    {
                        texturesObj["roughness"] = unpacked.RoughnessPath.Replace('\\', '/');
                        RegisterOutTex(unpacked.RoughnessPath);
                    }
                    if (!string.IsNullOrWhiteSpace(unpacked.MetallicPath))
                    {
                        texturesObj["metallic"] = unpacked.MetallicPath.Replace('\\', '/');
                        RegisterOutTex(unpacked.MetallicPath);
                    }
                    ormMaskCount++;
                }

                // Регистрируем существующие diffuse/opacity для итогового отчёта
                if (diffuseFile is not null) RegisterOutTex(diffuseFile);
                if (opacityFile is not null) RegisterOutTex(opacityFile);
            }
        }

        var targetCaps = StationCapabilities.ForStation(targetStation);
        rootObj["convertedFromStation"] = sourceStation.ToString();
        rootObj["sourceStation"] = targetStation.ToString().ToLowerInvariant();
        rootObj["targetStation"] = targetStation.ToString();
        rootObj["normalFormat"] = targetNormalConv.ToString();
        rootObj["workflow"] = targetWorkflow.ToString();
        rootObj["coordinateSystem"] = new JsonObject
        {
            ["upAxis"] = targetCaps.UpAxis,
            ["forwardAxis"] = targetCaps.ForwardAxis,
            ["unitScaleCm"] = targetCaps.UnitScaleCm
        };
        rootObj["materialsCount"] = materialsArr.Count;
        var texFilesNode = new JsonArray();
        foreach (var path in uniqueTextureOut)
        {
            texFilesNode.Add(path);
        }
        rootObj["textureFiles"] = texFilesNode;
        rootObj["textureFilesCount"] = uniqueTextureOut.Count;
        rootObj["specPath"] = resolvedOutSpecPath.Replace('\\', '/');

        var specDirOut = Path.GetDirectoryName(resolvedOutSpecPath);
        if (!string.IsNullOrWhiteSpace(specDirOut))
        {
            Directory.CreateDirectory(specDirOut);
        }
        File.WriteAllText(resolvedOutSpecPath, rootObj.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

        return new MaterialSpecConversionResult(
            MaterialCount: materialsArr.Count,
            NormalMapsConvertedCount: normalCount,
            OrmMaskMapConvertedCount: ormMaskCount,
            WorkflowConvertedCount: workflowCount,
            SourceNormalConvention: sourceNormalConv,
            TargetNormalConvention: targetNormalConv,
            SourceWorkflow: sourceWorkflow,
            TargetWorkflow: targetWorkflow,
            OutputSpecPath: resolvedOutSpecPath,
            OutputDir: resolvedOutDir,
            GeneratedFiles: generatedFiles);
    }

    private static string? TryGetNodeString(JsonNode? node)
        => node is JsonValue val && val.TryGetValue<string>(out var str) ? str : null;

    private static PbrWorkflow DetectSpecWorkflow(JsonObject rootObj, JsonArray materialsArr)
    {
        var wfStr = TryGetNodeString(rootObj["workflow"]);
        if (!string.IsNullOrWhiteSpace(wfStr))
        {
            if (wfStr.Contains("spec", StringComparison.OrdinalIgnoreCase) || wfStr.Contains("gloss", StringComparison.OrdinalIgnoreCase))
            {
                return PbrWorkflow.SpecGloss;
            }
            if (wfStr.Contains("metal", StringComparison.OrdinalIgnoreCase) || wfStr.Contains("rough", StringComparison.OrdinalIgnoreCase))
            {
                return PbrWorkflow.MetalRough;
            }
        }

        foreach (var node in materialsArr)
        {
            if (node is not JsonObject mat) continue;
            var hasSpecGloss = mat.ContainsKey("glossiness") || mat.ContainsKey("specularColor");
            var hasMetalRough = mat.ContainsKey("roughness") || mat.ContainsKey("metallic");
            if (hasSpecGloss && !hasMetalRough)
            {
                return PbrWorkflow.SpecGloss;
            }
            if (mat["textures"] is JsonObject tex
                && (tex.ContainsKey("glossiness") || tex.ContainsKey("specularColor"))
                && !tex.ContainsKey("roughness")
                && !tex.ContainsKey("metallic"))
            {
                return PbrWorkflow.SpecGloss;
            }
        }

        return PbrWorkflow.MetalRough;
    }

    private static bool ConvertMaterialScalars(JsonObject matObj, PbrWorkflow sourceWorkflow, PbrWorkflow targetWorkflow)
    {
        var changed = false;

        if (matObj.TryGetPropertyValue("roughness", out var rNode) && rNode is JsonValue && !matObj.ContainsKey("glossiness"))
        {
            var rVal = Math.Clamp(ReadJsonDouble(rNode, 0.5), 0.0, 1.0);
            matObj["glossiness"] = Math.Round(1.0 - rVal, 4);
        }
        else if (matObj.TryGetPropertyValue("glossiness", out var gNode) && gNode is JsonValue && !matObj.ContainsKey("roughness"))
        {
            var gVal = Math.Clamp(ReadJsonDouble(gNode, 0.5), 0.0, 1.0);
            matObj["roughness"] = Math.Round(1.0 - gVal, 4);
            changed = true;
        }

        if (targetWorkflow == PbrWorkflow.MetalRough && sourceWorkflow == PbrWorkflow.SpecGloss)
        {
            var baseCol = ReadJsonColor4(matObj["baseColor"] ?? matObj["diffuse"], [0.8, 0.8, 0.8, 1.0]);
            var specCol = ReadJsonColor4(matObj["specularColor"] ?? matObj["specular"], [0.23, 0.23, 0.23, 1.0]);
            var maxSpec = Math.Max(specCol[0], Math.Max(specCol[1], specCol[2]));
            var metallic = SolveMetallic(
                PerceivedBrightness(baseCol[0], baseCol[1], baseCol[2]),
                PerceivedBrightness(specCol[0], specCol[1], specCol[2]),
                1.0 - maxSpec,
                0.04);
            matObj["metallic"] = Math.Round(metallic, 4);
            changed = true;
        }
        else if (targetWorkflow == PbrWorkflow.SpecGloss && sourceWorkflow == PbrWorkflow.MetalRough)
        {
            var baseCol = ReadJsonColor4(matObj["baseColor"], [0.8, 0.8, 0.8, 1.0]);
            var metallic = Math.Clamp(ReadJsonDouble(matObj["metallic"], 0.0), 0.0, 1.0);
            var rough = Math.Clamp(ReadJsonDouble(matObj["roughness"], 0.5), 0.0, 1.0);
            matObj["glossiness"] = Math.Round(1.0 - rough, 4);
            matObj["specularColor"] = new JsonArray(
                Math.Round(0.04 * (1.0 - metallic) + baseCol[0] * metallic, 4),
                Math.Round(0.04 * (1.0 - metallic) + baseCol[1] * metallic, 4),
                Math.Round(0.04 * (1.0 - metallic) + baseCol[2] * metallic, 4),
                1.0);
            changed = true;
        }

        return changed;
    }

    private static double ReadJsonDouble(JsonNode? node, double fallback)
    {
        if (node is null) return fallback;
        try
        {
            return node.GetValue<double>();
        }
        catch
        {
            return double.TryParse(node.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : fallback;
        }
    }

    private static double[] ReadJsonColor4(JsonNode? node, double[] fallback)
    {
        if (node is JsonArray arr && arr.Count >= 3)
        {
            return
            [
                Math.Clamp(ReadJsonDouble(arr[0], fallback[0]), 0.0, 1.0),
                Math.Clamp(ReadJsonDouble(arr[1], fallback[1]), 0.0, 1.0),
                Math.Clamp(ReadJsonDouble(arr[2], fallback[2]), 0.0, 1.0),
                arr.Count > 3 ? Math.Clamp(ReadJsonDouble(arr[3], 1.0), 0.0, 1.0) : 1.0
            ];
        }
        if (node is JsonValue)
        {
            var v = Math.Clamp(ReadJsonDouble(node, fallback[0]), 0.0, 1.0);
            return [v, v, v, 1.0];
        }
        return fallback;
    }

    private static string? ResolveExistingTexturePath(JsonObject texturesObj, string[] candidateKeys, string baseDir)
    {
        foreach (var key in candidateKeys)
        {
            foreach (var kv in texturesObj)
            {
                if (!kv.Key.Equals(key, StringComparison.OrdinalIgnoreCase) || kv.Value is null)
                {
                    continue;
                }

                var rawPath = TryGetNodeString(kv.Value)?.Trim();
                if (string.IsNullOrWhiteSpace(rawPath) || rawPath.StartsWith("/Game/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (File.Exists(rawPath))
                {
                    return rawPath;
                }

                var relCandidate = Path.Combine(baseDir, rawPath);
                if (File.Exists(relCandidate))
                {
                    return relCandidate;
                }

                var texSubCandidate = Path.Combine(baseDir, "Textures", Path.GetFileName(rawPath));
                if (File.Exists(texSubCandidate))
                {
                    return texSubCandidate;
                }
            }
        }
        return null;
    }

    private static NodeType ParseStationToken(string? raw, NodeType fallback)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return fallback;
        }
        if (Enum.TryParse<NodeType>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }
        return raw.Trim().ToLowerInvariant() switch
        {
            "daz" or "daz studio" => NodeType.DAZ,
            "blender" => NodeType.Blender,
            "max" or "3ds max" or "max3ds" => NodeType.Max3ds,
            "modkit" or "inzoi" or "inzoi modkit" => NodeType.ModKit,
            "ue5" or "unreal" or "unreal engine" => NodeType.Unreal,
            "unity" or "unity editor" => NodeType.Unity,
            _ => fallback
        };
    }

    private static byte[] LoadPixelsOrSolid(string? path, int width, int height, byte r, byte g, byte b, byte a)
    {
        var stride = width * 4;
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(path), width, height);
            var buf = new byte[height * stride];
            bmp.CopyPixels(buf, stride, 0);
            return buf;
        }

        var solid = new byte[height * stride];
        for (var off = 0; off < solid.Length; off += 4)
        {
            solid[off] = b;
            solid[off + 1] = g;
            solid[off + 2] = r;
            solid[off + 3] = a;
        }
        return solid;
    }

    private static void WriteGrayPixel(byte[] bgra, int off, byte value)
    {
        bgra[off] = value;
        bgra[off + 1] = value;
        bgra[off + 2] = value;
        bgra[off + 3] = 255;
    }

    private static void SaveGrayscalePng(string path, int width, int height, int stride, byte[] bgraPixels)
        => SavePng(path, CreateFrozenBitmap(width, height, stride, bgraPixels));

    private static BitmapSource CreateFrozenBitmap(int width, int height, int stride, byte[] bgraPixels)
    {
        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, bgraPixels, stride);
        bmp.Freeze();
        return bmp;
    }

    private static double SrgbByteToLinear(byte channel)
    {
        var c = channel / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    private static byte LinearToSrgbByte(double linear)
    {
        var c = Math.Clamp(linear, 0.0, 1.0);
        var srgb = c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;
        return (byte)Math.Clamp((int)Math.Round(srgb * 255.0), 0, 255);
    }

    private static double PerceivedBrightness(double r, double g, double b)
        => Math.Sqrt(Math.Max(0.0, 0.299 * r * r + 0.587 * g * g + 0.114 * b * b));

    private static double SolveMetallic(double diffuseBrightness, double specularBrightness, double oneMinusSpecularStrength, double dielectricF0)
    {
        if (specularBrightness < dielectricF0)
        {
            return 0.0;
        }

        var a = dielectricF0;
        var b = (diffuseBrightness * oneMinusSpecularStrength / (1.0 - dielectricF0) + specularBrightness) - 2.0 * dielectricF0;
        var c = dielectricF0 - specularBrightness;
        var discriminant = Math.Max(b * b - 4.0 * a * c, 0.0);
        return Math.Clamp((-b + Math.Sqrt(discriminant)) / (2.0 * a), 0.0, 1.0);
    }

    private static void SavePng(string path, BitmapSource bitmap)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    private static string SanitizeToken(string raw)
    {
        var cleaned = Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_]+", "_").Trim('_');
        return cleaned;
    }

    [GeneratedRegex(@"^T_.+_(D|N|ORM|M|Albedo|Normal|MaskMap|MetallicSmoothness|Alpha)$", RegexOptions.IgnoreCase)]
    private static partial Regex AlreadyConvertedRegex();
}
