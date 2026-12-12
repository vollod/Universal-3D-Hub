using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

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
