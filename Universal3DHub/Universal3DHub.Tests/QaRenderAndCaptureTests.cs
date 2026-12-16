using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class QaRenderAndCaptureTests
{
    [Fact]
    public void BuildExpectedQaViewPaths_ProducesPredictableFourAnglePngPaths()
    {
        var paths = LiveBridgeService.BuildExpectedQaViewPaths(@"D:\Hub\Staging\ElfDress\qa_views");

        Assert.Equal(4, paths.Count);
        Assert.Equal("front", paths[0].View);
        Assert.EndsWith("/qa_front.png", paths[0].Path, StringComparison.Ordinal);
        Assert.Equal("side_r", paths[1].View);
        Assert.EndsWith("/qa_side_r.png", paths[1].Path, StringComparison.Ordinal);
        Assert.Equal("back", paths[2].View);
        Assert.EndsWith("/qa_back.png", paths[2].Path, StringComparison.Ordinal);
        Assert.Equal("top_3q", paths[3].View);
        Assert.EndsWith("/qa_top_3q.png", paths[3].Path, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseQaCaptureViews_ParsesBothViewsArrayAndImagePathsFallback()
    {
        var jsonWithViews = """
                            {
                              "outputDir": "D:/Hub/Staging/Test/qa_views",
                              "views": [
                                { "view": "front", "path": "D:/Hub/Staging/Test/qa_views/qa_front.png" },
                                { "view": "back", "path": "D:/Hub/Staging/Test/qa_views/qa_back.png" }
                              ]
                            }
                            """;

        var parsed = LiveBridgeService.ParseQaCaptureViews(jsonWithViews);
        Assert.Equal(2, parsed.Count);
        Assert.Equal("front", parsed[0].View);
        Assert.Equal("D:/Hub/Staging/Test/qa_views/qa_back.png", parsed[1].Path);

        var jsonImagePathsOnly = """
                                 {
                                   "imagePaths": [
                                     "C:/tmp/qa_front.png",
                                     "C:/tmp/qa_side_r.png"
                                   ]
                                 }
                                 """;

        var fallbackParsed = LiveBridgeService.ParseQaCaptureViews(jsonImagePathsOnly);
        Assert.Equal(2, fallbackParsed.Count);
        Assert.Equal("front", fallbackParsed[0].View);
        Assert.Equal("side_r", fallbackParsed[1].View);
    }

    [Fact]
    public void ResolveQaViewsOutputDir_And_BuildQaVlmObservationPrompt_WorkAsExpected()
    {
        var settings = new AppSettings { WorkspaceRoot = Path.Combine(Path.GetTempPath(), "U3DH_QaWs") };
        var manifest = new PipelineManifest { AssetName = "Elven Gown v2!" };

        var dir = AiCopilotViewModel.ResolveQaViewsOutputDir(settings, manifest);
        Assert.Contains("Elven_Gown_v2", dir, StringComparison.Ordinal);
        Assert.EndsWith("qa_views", dir, StringComparison.Ordinal);

        var views = LiveBridgeService.BuildExpectedQaViewPaths(dir);
        var withVlm = AiCopilotViewModel.BuildQaVlmObservationPrompt(
            CopilotContext.Blender,
            "Genesis8Female",
            "клиппинг юбки",
            views,
            hasCollageAttached: true);

        Assert.Contains("снято ракурсов = 4", withVlm, StringComparison.Ordinal);
        Assert.Contains("клиппинг юбки", withVlm, StringComparison.Ordinal);
        Assert.Contains("Коллаж 2x2", withVlm, StringComparison.Ordinal);
        Assert.Contains("qa_top_3q.png", withVlm, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeQaCollageFromFiles_CreatesValidPngCollageFromFourViews()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"U3DH_QaCollage_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var expected = LiveBridgeService.BuildExpectedQaViewPaths(tempDir);
            foreach (var v in expected)
            {
                WriteSolidTestPng(v.Path, 16, 16, Colors.CornflowerBlue);
            }

            var collagePath = Path.Combine(tempDir, "qa_collage.png");
            var captureService = new WindowCaptureService();
            var result = captureService.ComposeQaCollageFromFiles(expected, collagePath, canvasSize: 512);

            Assert.NotNull(result);
            Assert.Equal(512, result!.Width);
            Assert.Equal(512, result.Height);
            Assert.True(File.Exists(collagePath));

            var decoded = Convert.FromBase64String(result.Base64Png);
            Assert.True(decoded.Length > 100);
            // PNG magic bytes: 89 50 4E 47
            Assert.Equal(0x89, decoded[0]);
            Assert.Equal(0x50, decoded[1]);
            Assert.Equal(0x4E, decoded[2]);
            Assert.Equal(0x47, decoded[3]);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void ParseSceneQaReport_ParsesFailingMetricsAndIssuesAccurately()
    {
        var json = """
                   {
                     "passed": false,
                     "issueCount": 3,
                     "unmappedBones": 1,
                     "nanMatricesCount": 0,
                     "emptyMaterialSlotsCount": 1,
                     "clippingPairCount": 1,
                     "minZ": -0.045,
                     "floorDelta": -0.045,
                     "issues": [
                       {
                         "code": "unmapped_bone",
                         "severity": "error",
                         "object": "Dress_Mesh",
                         "zone": "thigh_l.001",
                         "detail": "Группа вершин 'thigh_l.001' не найдена."
                       },
                       {
                         "code": "empty_material_slot",
                         "severity": "error",
                         "object": "Dress_Mesh",
                         "zone": "slot_0",
                         "detail": "Пустой слот материала [0]."
                       },
                       {
                         "code": "mesh_clipping",
                         "severity": "warning",
                         "object": "Body <-> Dress_Mesh",
                         "zone": "chest",
                         "detail": "Пересечение BVHTree (12 граней, зона: chest)."
                       }
                     ]
                   }
                   """;

        var report = LiveBridgeService.ParseSceneQaReport(json);
        Assert.NotNull(report);
        Assert.False(report!.Passed);
        Assert.Equal(3, report.IssueCount);
        Assert.Equal(1, report.UnmappedBones);
        Assert.Equal(1, report.EmptyMaterialSlotsCount);
        Assert.Equal(1, report.ClippingPairCount);
        Assert.Equal(-0.045, report.FloorDelta);
        Assert.Equal(3, report.Issues.Count);
        Assert.Equal("chest", report.Issues[2].Zone);

        var summary = LiveBridgeService.FormatSceneQaSummary(report);
        Assert.Contains("Статус QA: FAIL", summary, StringComparison.Ordinal);
        Assert.Contains("unmappedBones=1", summary, StringComparison.Ordinal);
        Assert.Contains("delta=-0.045 м", summary, StringComparison.Ordinal);
        Assert.Contains("chest", summary, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseSceneQaReport_ParsesPassingCleanSceneReport()
    {
        var json = """
                   {
                     "passed": true,
                     "issueCount": 0,
                     "unmappedBones": 0,
                     "nanMatricesCount": 0,
                     "emptyMaterialSlotsCount": 0,
                     "clippingPairCount": 0,
                     "minZ": 0.0,
                     "floorDelta": 0.0,
                     "issues": []
                   }
                   """;

        var report = LiveBridgeService.ParseSceneQaReport(json);
        Assert.NotNull(report);
        Assert.True(report!.Passed);
        Assert.Equal(0, report.IssueCount);
        Assert.Equal(0, report.UnmappedBones);
        Assert.Empty(report.Issues);

        var summary = LiveBridgeService.FormatSceneQaSummary(report);
        Assert.Contains("Статус QA: PASS", summary, StringComparison.Ordinal);
    }

    private static void WriteSolidTestPng(string path, int width, int height, Color color)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = color.B;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.R;
            pixels[i + 3] = 255;
        }

        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        bmp.Freeze();

        using var fs = File.Create(path);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        encoder.Save(fs);
    }
}
