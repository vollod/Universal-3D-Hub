using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class TexturePipelineServiceTests : IDisposable
{
    private readonly string _tempRoot;

    public TexturePipelineServiceTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"U3DH_TexTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    [Fact]
    public void ProcessForTarget_Ue5Inzoi_InvertsNormalYAndPacksOrm()
    {
        var jobDir = Path.Combine(_tempRoot, "JobUe5");
        var texDir = Path.Combine(jobDir, "Textures");
        Directory.CreateDirectory(texDir);

        CreateSolidPng(Path.Combine(texDir, "Jacket_diffuse.png"), 200, 120, 60);
        CreateSolidPng(Path.Combine(texDir, "Jacket_normal.png"), 128, 200, 255); // OpenGL G=200
        CreateSolidPng(Path.Combine(texDir, "Jacket_ao.png"), 180, 180, 180);
        CreateSolidPng(Path.Combine(texDir, "Jacket_roughness.png"), 100, 100, 100);
        CreateSolidPng(Path.Combine(texDir, "Jacket_metallic.png"), 50, 50, 50);

        var ctx = CreateJobContext(jobDir, texDir, "TestJacket", TargetTextureProfile.Ue5Inzoi);
        var summary = new TexturePipelineService().ProcessForTarget(ctx, TargetTextureProfile.Ue5Inzoi);

        Assert.Equal(1, summary.ConvertedDiffuseCount);
        Assert.Equal(1, summary.ConvertedNormalCount);
        Assert.Equal(1, summary.PackedOrmCount);

        var normalOut = Path.Combine(texDir, "T_TestJacket_N.png");
        var ormOut = Path.Combine(texDir, "T_TestJacket_ORM.png");
        Assert.True(File.Exists(Path.Combine(texDir, "T_TestJacket_D.png")));
        Assert.True(File.Exists(normalOut));
        Assert.True(File.Exists(ormOut));

        var (nr, ng, nb, _) = ReadTopLeftPixel(normalOut);
        Assert.Equal(128, nr);
        Assert.Equal(55, ng); // 255 - 200 (DirectX Y-Invert)
        Assert.Equal(255, nb);

        var (ormR, ormG, ormB, ormA) = ReadTopLeftPixel(ormOut);
        Assert.Equal(180, ormR); // AO
        Assert.Equal(100, ormG); // Roughness
        Assert.Equal(50, ormB);  // Metallic
        Assert.Equal(255, ormA);
    }

    [Fact]
    public void ProcessForTarget_UnityUrp_PreservesOpenGlNormalAndPacksMaskMap()
    {
        var jobDir = Path.Combine(_tempRoot, "JobUnity");
        var texDir = Path.Combine(jobDir, "Textures");
        Directory.CreateDirectory(texDir);

        CreateSolidPng(Path.Combine(texDir, "Hero_albedo.png"), 90, 140, 210);
        CreateSolidPng(Path.Combine(texDir, "Hero_normal.png"), 128, 200, 255); // OpenGL G=200
        CreateSolidPng(Path.Combine(texDir, "Hero_ao.png"), 210, 210, 210);
        CreateSolidPng(Path.Combine(texDir, "Hero_roughness.png"), 60, 60, 60); // Smoothness = 195
        CreateSolidPng(Path.Combine(texDir, "Hero_metallic.png"), 240, 240, 240);

        var ctx = CreateJobContext(jobDir, texDir, "Hero", TargetTextureProfile.UnityUrp);
        var summary = new TexturePipelineService().ProcessForTarget(ctx, TargetTextureProfile.UnityUrp);

        Assert.Equal(1, summary.ConvertedDiffuseCount);
        Assert.Equal(1, summary.ConvertedNormalCount);
        Assert.Equal(1, summary.PackedOrmCount);

        var normalOut = Path.Combine(texDir, "T_Hero_Normal.png");
        var maskOut = Path.Combine(texDir, "T_Hero_MaskMap.png");
        var urpMetalOut = Path.Combine(texDir, "T_Hero_MetallicSmoothness.png");
        Assert.True(File.Exists(Path.Combine(texDir, "T_Hero_Albedo.png")));
        Assert.True(File.Exists(normalOut));
        Assert.True(File.Exists(maskOut));
        Assert.True(File.Exists(urpMetalOut));

        var (_, ng, _, _) = ReadTopLeftPixel(normalOut);
        Assert.Equal(200, ng); // OpenGL нормаль сохранена без инверсии

        var (mr, mg, mb, ma) = ReadTopLeftPixel(maskOut);
        Assert.Equal(240, mr); // Metallic
        Assert.Equal(210, mg); // AO
        Assert.Equal(255, mb); // Detail
        Assert.Equal(195, ma); // Smoothness = 255 - 60
    }

    private static JobContext CreateJobContext(string jobDir, string texDir, string assetName, TargetTextureProfile profile)
    {
        return new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = Path.Combine(jobDir, "manifest.json"),
            Manifest = new PipelineManifest
            {
                AssetName = assetName,
                TexturesDir = texDir,
                RiggingOptions = new RiggingOptionsContract { TextureProfile = profile }
            },
            Settings = new AppSettings { TextureProfile = profile },
            Log = _ => { },
            ReportCliError = _ => { }
        };
    }

    private static void CreateSolidPng(string path, byte r, byte g, byte b, byte a = 255)
    {
        const int width = 8;
        const int height = 8;
        const int stride = width * 4;
        var pixels = new byte[height * stride];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = b;
            pixels[i + 1] = g;
            pixels[i + 2] = r;
            pixels[i + 3] = a;
        }

        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    private static (byte R, byte G, byte B, byte A) ReadTopLeftPixel(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = new FormatConvertedBitmap(decoder.Frames[0], PixelFormats.Bgra32, null, 0);
        var buf = new byte[4];
        frame.CopyPixels(new System.Windows.Int32Rect(0, 0, 1, 1), buf, 4, 0);
        return (buf[2], buf[1], buf[0], buf[3]);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot))
            {
                Directory.Delete(_tempRoot, recursive: true);
            }
        }
        catch
        {
            // Игнорируем очистку временной папки
        }
    }
}
