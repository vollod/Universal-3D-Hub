using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.Services.Nodes;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class CrossStationExtendedTests : IDisposable
{
    private readonly string _tempRoot;

    public CrossStationExtendedTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"U3DH_Phase2Tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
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
            // Игнорируем очистку временных файлов
        }
    }

    private static string ResolveRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))
                && Directory.Exists(Path.Combine(dir.FullName, "Scripts")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        var fallback = new DirectoryInfo(AppContext.BaseDirectory);
        while (fallback is not null)
        {
            if (Directory.Exists(Path.Combine(fallback.FullName, "Docs")))
            {
                return fallback.FullName;
            }
            fallback = fallback.Parent;
        }

        throw new DirectoryNotFoundException("Корневая папка репозитория с Docs/Scripts не найдена.");
    }

    private static string ResolveBoneMappingPath()
    {
        var root = ResolveRepoRoot();
        var path = Path.Combine(root, "bone_mapping.json");
        if (File.Exists(path)) return path;
        throw new FileNotFoundException("Файл bone_mapping.json не найден.", path);
    }

    private static void CreateSolidPng(string path, int width, int height, byte r, byte g, byte b, byte a = 255)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

        var stride = width * 4;
        var pixels = new byte[height * stride];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = b;
            pixels[i + 1] = g;
            pixels[i + 2] = r;
            pixels[i + 3] = a;
        }

        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        bmp.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    private static (byte B, byte G, byte R, byte A) ReadFirstPixelBgra(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        var source = frame.Format == PixelFormats.Bgra32
            ? frame
            : (BitmapSource)new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[4];
        source.CopyPixels(new System.Windows.Int32Rect(0, 0, 1, 1), pixels, 4, 0);
        return (pixels[0], pixels[1], pixels[2], pixels[3]);
    }

    private static string WriteSampleAsciiFbx(string path, bool includeRootBone = true, bool includeUv1 = true)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

        var sb = new StringBuilder();
        sb.AppendLine("; FBX 7.4.0 project file");
        sb.AppendLine("Objects:  {");
        if (includeRootBone)
        {
            sb.AppendLine("    Model: 1001, \"Model::root\", \"LimbNode\" {");
            sb.AppendLine("        Properties70:  {");
            sb.AppendLine("            P: \"Lcl Translation\", \"Lcl Translation\", \"\", \"A\",0,0,0");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
        }
        sb.AppendLine("    Model: 1002, \"Model::DressMesh\", \"Mesh\" {");
        sb.AppendLine("    }");
        sb.AppendLine("    Geometry: 2001, \"Geometry::DressGeo\", \"Mesh\" {");
        sb.AppendLine("        LayerElementUV: 0 { Name: \"UVChannel_0\" }");
        if (includeUv1)
        {
            sb.AppendLine("        LayerElementUV: 1 { Name: \"UV1\" }");
        }
        sb.AppendLine("    }");
        sb.AppendLine("}");
        File.WriteAllText(path, sb.ToString(), Encoding.ASCII);
        return path;
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public int CallCount { get; private set; }
        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            LastRequestUri = request.RequestUri;
            return Task.FromResult(responder(request));
        }
    }

    // -------------------------------------------------------------------------
    // 1. Cross-Station Texture & Materials Bridge (T-119)
    // -------------------------------------------------------------------------

    [Fact]
    public void TexturePipeline_ConvertNormalMapFormat_FlipsGreenChannelBetweenOpenGlAndDirectX()
    {
        var texSvc = new TexturePipelineService();
        var openGlPath = Path.Combine(_tempRoot, "sample_normal_gl.png");
        var directXPath = Path.Combine(_tempRoot, "sample_normal_dx.png");
        var roundTripGlPath = Path.Combine(_tempRoot, "sample_normal_gl_rt.png");

        CreateSolidPng(openGlPath, 8, 8, r: 128, g: 30, b: 255);

        var flippedToDx = texSvc.ConvertNormalMapFormat(
            openGlPath,
            directXPath,
            NormalMapConvention.DirectX,
            NormalMapConvention.OpenGL);
        Assert.True(flippedToDx);
        var dxPixel = ReadFirstPixelBgra(directXPath);
        Assert.Equal(225, dxPixel.G);
        Assert.Equal(128, dxPixel.R);

        var flippedToGl = texSvc.ConvertNormalMapFormat(
            directXPath,
            roundTripGlPath,
            NormalMapConvention.OpenGL,
            NormalMapConvention.DirectX);
        Assert.True(flippedToGl);
        var rtPixel = ReadFirstPixelBgra(roundTripGlPath);
        Assert.Equal(30, rtPixel.G);
    }

    [Fact]
    public void TexturePipeline_OrmAndUnityMaskMap_PackUnpackAndRoundTrip_PreservesExactChannels()
    {
        var texSvc = new TexturePipelineService();
        var workDir = Path.Combine(_tempRoot, "orm_mask_rt");
        Directory.CreateDirectory(workDir);

        var ormPath = Path.Combine(workDir, "T_Jacket_ORM.png");
        // ORM: R=AO (200), G=Roughness (60), B=Metallic (220)
        CreateSolidPng(ormPath, 8, 8, r: 200, g: 60, b: 220);

        var maskMapPath = Path.Combine(workDir, "T_Jacket_MaskMap.png");
        var urpMetalSmoothPath = Path.Combine(workDir, "T_Jacket_MetallicSmoothness.png");
        texSvc.ConvertOrmToUnityMaskMap(ormPath, maskMapPath, urpMetalSmoothPath);

        // Unity MaskMap: R=Metallic (220), G=AO (200), B=255, A=Smoothness (255 - 60 = 195)
        var maskPx = ReadFirstPixelBgra(maskMapPath);
        Assert.Equal(220, maskPx.R);
        Assert.Equal(200, maskPx.G);
        Assert.Equal(255, maskPx.B);
        Assert.Equal(195, maskPx.A);

        var urpPx = ReadFirstPixelBgra(urpMetalSmoothPath);
        Assert.Equal(220, urpPx.R);
        Assert.Equal(195, urpPx.A);

        var unpackedOrm = texSvc.UnpackOrmChannels(ormPath, Path.Combine(workDir, "unpacked_orm"), "Jacket");
        Assert.True(File.Exists(unpackedOrm.AoPath!));
        Assert.True(File.Exists(unpackedOrm.RoughnessPath!));
        Assert.True(File.Exists(unpackedOrm.MetallicPath!));
        Assert.Equal(200, ReadFirstPixelBgra(unpackedOrm.AoPath!).R);
        Assert.Equal(60, ReadFirstPixelBgra(unpackedOrm.RoughnessPath!).R);
        Assert.Equal(220, ReadFirstPixelBgra(unpackedOrm.MetallicPath!).R);

        var unpackedMask = texSvc.UnpackUnityMaskMapChannels(maskMapPath, Path.Combine(workDir, "unpacked_mask"), "Jacket");
        Assert.Equal(195, ReadFirstPixelBgra(unpackedMask.SmoothnessPath!).R);
        Assert.Equal(60, ReadFirstPixelBgra(unpackedMask.RoughnessPath!).R);

        var roundTripOrmPath = Path.Combine(workDir, "T_Jacket_ORM_rt.png");
        texSvc.ConvertUnityMaskMapToOrm(maskMapPath, roundTripOrmPath);
        var rtOrmPx = ReadFirstPixelBgra(roundTripOrmPath);
        Assert.Equal(200, rtOrmPx.R);
        Assert.Equal(60, rtOrmPx.G);
        Assert.Equal(220, rtOrmPx.B);
    }

    [Fact]
    public void TexturePipeline_ConvertMaterialsSpecForStation_TranslatesDazSpecGlossToUe5AndUnity()
    {
        var texSvc = new TexturePipelineService();
        var srcDir = Path.Combine(_tempRoot, "mat_bridge_src");
        Directory.CreateDirectory(srcDir);

        var diffPath = Path.Combine(srcDir, "armor_diff.png");
        var specPath = Path.Combine(srcDir, "armor_spec.png");
        var glossPath = Path.Combine(srcDir, "armor_gloss.png");
        var normalGlPath = Path.Combine(srcDir, "armor_normal_gl.png");
        CreateSolidPng(diffPath, 8, 8, r: 180, g: 150, b: 120);
        CreateSolidPng(specPath, 8, 8, r: 210, g: 180, b: 90);
        CreateSolidPng(glossPath, 8, 8, r: 200, g: 200, b: 200);
        CreateSolidPng(normalGlPath, 8, 8, r: 128, g: 40, b: 255);

        var dazSpecPath = Path.Combine(srcDir, "materials_spec.json");
        var dazSpec = new
        {
            schema = 1,
            sourceStation = "daz",
            normalFormat = "OpenGL",
            workflow = "SpecGloss",
            materials = new[]
            {
                new
                {
                    name = "Armor_Plate",
                    baseColor = new[] { 0.7, 0.58, 0.45, 1.0 },
                    specularColor = new[] { 0.85, 0.72, 0.35, 1.0 },
                    glossiness = 0.78,
                    textures = new
                    {
                        diffuse = diffPath,
                        specularColor = specPath,
                        glossiness = glossPath,
                        normal = normalGlPath
                    }
                }
            }
        };
        File.WriteAllText(dazSpecPath, JsonSerializer.Serialize(dazSpec));

        var ue5OutDir = Path.Combine(_tempRoot, "mat_bridge_ue5");
        var ue5Conv = texSvc.ConvertMaterialsSpecForStation(dazSpecPath, NodeType.Unreal, outputDir: ue5OutDir);
        Assert.Equal(1, ue5Conv.MaterialCount);
        Assert.Equal(NormalMapConvention.OpenGL, ue5Conv.SourceNormalConvention);
        Assert.Equal(NormalMapConvention.DirectX, ue5Conv.TargetNormalConvention);
        Assert.Equal(PbrWorkflow.SpecGloss, ue5Conv.SourceWorkflow);
        Assert.Equal(PbrWorkflow.MetalRough, ue5Conv.TargetWorkflow);
        Assert.Equal(1, ue5Conv.NormalMapsConvertedCount);
        Assert.True(File.Exists(ue5Conv.OutputSpecPath));

        var ue5NormPx = ReadFirstPixelBgra(Path.Combine(ue5OutDir, "T_Armor_Plate_N.png"));
        Assert.Equal(215, ue5NormPx.G);
        Assert.True(File.Exists(Path.Combine(ue5OutDir, "T_Armor_Plate_ORM.png")));

        var unityOutDir = Path.Combine(_tempRoot, "mat_bridge_unity");
        var unityConv = texSvc.ConvertMaterialsSpecForStation(ue5Conv.OutputSpecPath, NodeType.Unity, outputDir: unityOutDir);
        Assert.Equal(NormalMapConvention.OpenGL, unityConv.TargetNormalConvention);
        Assert.Equal(1, unityConv.NormalMapsConvertedCount);
        Assert.Equal(1, unityConv.OrmMaskMapConvertedCount);
        Assert.True(File.Exists(Path.Combine(unityOutDir, "T_Armor_Plate_MaskMap.png")));
        var unityNormPx = ReadFirstPixelBgra(Path.Combine(unityOutDir, "T_Armor_Plate_Normal.png"));
        Assert.Equal(40, unityNormPx.G);
    }

    // -------------------------------------------------------------------------
    // 2. Provenance & Scene Checkpoints (T-120)
    // -------------------------------------------------------------------------

    [Fact]
    public void Provenance_RecordsConversionsMorphsAndValidatesStationContract()
    {
        var manifest = new PipelineManifest
        {
            JobId = "Prov_01",
            AssetName = "ElfTunic",
            CurrentSkeleton = SkeletonType.Genesis8Female,
            TargetSkeleton = SkeletonType.Ue5Mannequin,
            FbxFilePath = Path.Combine(_tempRoot, "elf_tunic.fbx")
        };

        var prov = LiveBridgeService.RecordAssetProvenance(
            manifest,
            NodeType.DAZ,
            NodeType.Unreal,
            manifest.FbxFilePath,
            bakedMorphs: ["EarPointed", "WaistWidth"],
            activeMorphValues: new Dictionary<string, double> { ["WaistWidth"] = 0.35, ["UnusedMorph"] = 0.0 },
            skeletonGeneration: "Genesis8Female");

        Assert.Equal(NodeType.DAZ, prov.SourceStation);
        Assert.Equal(NodeType.Unreal, prov.TargetStation);
        Assert.Equal("DirectX", prov.NormalFormat);
        Assert.Equal("+Z", prov.TargetUpAxis);
        Assert.Equal("+X", prov.TargetForwardAxis);
        Assert.Contains("EarPointed", prov.BakedMorphs);
        Assert.Contains("WaistWidth", prov.BakedMorphs);
        Assert.Contains("NormalYFlip:OpenGL->DirectX", prov.AppliedConversions);

        var ue5Validation = LiveBridgeService.ValidateAssetProvenance(prov, NodeType.Unreal);
        Assert.True(ue5Validation.IsCompatible);
        Assert.Empty(ue5Validation.Warnings);

        var blenderValidation = LiveBridgeService.ValidateAssetProvenance(prov, NodeType.Blender);
        Assert.False(blenderValidation.IsCompatible);
        Assert.NotEmpty(blenderValidation.Warnings);
    }

    [Fact]
    public async Task SceneCheckpoint_OfflineFallbackSaveListAndRestore_RestoresFbxAndManifest()
    {
        var jobDir = Path.Combine(_tempRoot, "cp_job");
        var cpRoot = Path.Combine(jobDir, "checkpoints");
        Directory.CreateDirectory(jobDir);

        var fbxPath = WriteSampleAsciiFbx(Path.Combine(jobDir, "hero.fbx"));
        var originalBytes = await File.ReadAllBytesAsync(fbxPath);
        var matSpecPath = Path.Combine(jobDir, "materials_spec.json");
        await File.WriteAllTextAsync(matSpecPath, """{"schema":1,"materials":[{"name":"Cloth"}]}""");

        var manifest = new PipelineManifest
        {
            JobId = "CpJob",
            AssetName = "HeroOutfit",
            FbxFilePath = fbxPath,
            MaterialSpecsPath = matSpecPath,
            CreativeContext = new CreativeContextState { CurrentGoal = "Original Goal" }
        };

        var settings = new AppSettings
        {
            StagingDir = jobDir,
            WorkspaceRoot = ResolveRepoRoot(),
            BlenderExePath = string.Empty,
            BlenderLivePort = 59997,
            MaxLivePort = 59996,
            UnrealLivePort = 59995,
            UnityLivePort = 59994,
            UnloadModelBeforeHeavy3DStep = false
        };

        var bridge = new LiveBridgeService(new ProcessRunnerService());
        var saveRes = await bridge.SaveSceneCheckpointAsync(
            NodeType.ModKit,
            settings,
            cpRoot,
            label: "before_edit",
            manifest: manifest,
            allowOfflineSnapshotFallback: true);

        Assert.True(saveRes.Ok, saveRes.Error);
        Assert.NotNull(saveRes.Checkpoint);
        Assert.Equal("ModKitDiskSnapshot", saveRes.Checkpoint!.Strategy);
        Assert.True(File.Exists(saveRes.Checkpoint.SnapshotPath));

        var list = LiveBridgeService.ListSceneCheckpoints(cpRoot);
        Assert.Single(list);
        Assert.Equal(saveRes.Checkpoint.CheckpointId, list[0].CheckpointId);

        // Mutate working FBX and manifest to simulate destructive step
        await File.WriteAllTextAsync(fbxPath, "; CORRUPTED");
        manifest.CreativeContext.CurrentGoal = "Mutated Goal";

        var cpFolder = Path.GetDirectoryName(saveRes.Checkpoint.SnapshotPath)!;
        var restoreRes = await bridge.RestoreSceneCheckpointAsync(cpFolder, settings, manifest);
        Assert.True(restoreRes.Ok, restoreRes.Error);
        Assert.Equal(originalBytes, await File.ReadAllBytesAsync(fbxPath));
        Assert.Equal("Original Goal", manifest.CreativeContext.CurrentGoal);
    }

    // -------------------------------------------------------------------------
    // 3. VRAM Budget Dispatcher & Command Heartbeat (T-121)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task LocalAiService_VramBudgetDispatcher_ClassifiesWorkloadsUnloadsAndDeduplicates()
    {
        var runner = new ProcessRunnerService();
        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"unloaded":["qwen2.5-14b-instruct"]}""", Encoding.UTF8, "application/json")
        });
        using var localAi = new LocalAiService(runner, handler);

        Assert.True(LocalAiService.IsHeavyUe5OrDazIrayStep(NodeType.Unreal, "import_fbx"));
        Assert.True(LocalAiService.IsHeavyUe5OrDazIrayStep(NodeType.DAZ, "iray_render"));
        Assert.False(LocalAiService.IsHeavyUe5OrDazIrayStep(NodeType.Blender, "inspect_scene"));

        var settings = new AppSettings
        {
            UnloadModelBeforeHeavy3DStep = true,
            CustomUnloadEndpointUrl = "http://127.0.0.1:49999/v1/unload"
        };

        // Light step skips HTTP unload
        var lightRes = await localAi.PrepareVramForHeavyStepAsync(settings, NodeType.Blender, "inspect_scene");
        Assert.True(lightRes.Ok);
        Assert.False(lightRes.Executed);
        Assert.Equal("Skipped", lightRes.BackendUsed);
        Assert.Equal(0, handler.CallCount);

        // Heavy UE5 step triggers custom unload endpoint
        var heavyRes = await localAi.PrepareVramForHeavyStepAsync(settings, NodeType.Unreal, "import_fbx");
        Assert.True(heavyRes.Ok);
        Assert.True(heavyRes.Executed);
        Assert.True(heavyRes.VerifiedEmpty);
        Assert.Equal("CustomEndpoint", heavyRes.BackendUsed);
        Assert.Contains("qwen2.5-14b-instruct", heavyRes.UnloadedModels);
        Assert.Equal(1, handler.CallCount);
        Assert.Contains("/v1/unload", handler.LastRequestUri!.ToString());

        var snap = localAi.GetVramBudgetSnapshot(settings);
        Assert.True(snap.Constrained8To12GbProfileEnabled);
        Assert.True(snap.IsUnloadedState);

        // Immediate second heavy step hits deduplication window
        var cachedRes = await localAi.PrepareVramForHeavyStepAsync(settings, NodeType.Unreal, "apply_materials_spec");
        Assert.True(cachedRes.Ok);
        Assert.False(cachedRes.Executed);
        Assert.True(cachedRes.VerifiedEmpty);
        Assert.Equal(1, handler.CallCount);

        // Recording inference resets VRAM dirty state so next heavy step unloads again
        localAi.MarkModelInferenceActivity();
        var afterInferenceRes = await localAi.PrepareVramForHeavyStepAsync(settings, NodeType.DAZ, "iray_render");
        Assert.True(afterInferenceRes.Ok);
        Assert.True(afterInferenceRes.Executed);
        Assert.Equal(2, handler.CallCount);
    }

    [Fact]
    public void HeartbeatPolicy_And_StreamProgressFrame_ParseCorrectly()
    {
        var heavyPolicy = LiveBridgeService.ResolveHeartbeatPolicy(NodeType.Unreal, "import_fbx", 30);
        Assert.Equal(TimeSpan.FromSeconds(30), heavyPolicy.EffectiveInactivityTimeout);
        Assert.True(heavyPolicy.EffectiveMaxWallClock >= TimeSpan.FromSeconds(900));

        var ok = LiveBridgeService.TryParseStreamProgressFrame(
            """{"type":"heartbeat","phase":"cooking_textures","percent":62.5,"message":"Cooking LODs"}""",
            NodeType.Unreal,
            "import_fbx",
            out var progress);

        Assert.True(ok);
        Assert.NotNull(progress);
        Assert.True(progress!.IsHeartbeat);
        Assert.Equal(NodeType.Unreal, progress.Station);
        Assert.Equal("cooking_textures", progress.Phase);
        Assert.Equal(62.5, progress.ProgressPercent);
        Assert.Equal("Cooking LODs", progress.Message);
    }

    // -------------------------------------------------------------------------
    // 4. ModKit Zoi Posture, mod_descriptor.json & Reverse Unpack (T-122)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ModKitAdapter_PrepareModKitPackage_ValidatesZoiPostureAndWritesDescriptor()
    {
        var jobDir = Path.Combine(_tempRoot, "modkit_zoi_ok");
        var texDir = Path.Combine(jobDir, "Textures");
        var modOutDir = Path.Combine(_tempRoot, "modkit_out_ok");
        Directory.CreateDirectory(texDir);

        var fbxPath = WriteSampleAsciiFbx(Path.Combine(jobDir, "ZoiOutfit.fbx"));
        CreateSolidPng(Path.Combine(texDir, "Zoi_BaseColor.png"), 16, 16, 200, 120, 100);
        CreateSolidPng(Path.Combine(texDir, "Zoi_Normal_GL.png"), 16, 16, 128, 30, 255);

        var manifest = new PipelineManifest
        {
            JobId = "ZoiJobOk",
            AssetName = "ZoiEveningGown",
            AssetType = AssetType.Clothing,
            Direction = TransferDirection.ToModKit,
            TargetSkeleton = SkeletonType.InzoiBase,
            FbxFilePath = fbxPath,
            TexturesDir = texDir,
            MaterialSlots = ["MI_Gown_Main"]
        };

        var settings = new AppSettings
        {
            StagingDir = jobDir,
            ModKitProjectsDir = modOutDir,
            WorkspaceRoot = ResolveRepoRoot(),
            BlenderExePath = string.Empty,
            UnloadModelBeforeHeavy3DStep = false
        };

        var ctx = new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = Path.Combine(jobDir, "manifest.json"),
            Manifest = manifest,
            Settings = settings,
            Log = _ => { },
            ReportCliError = _ => { }
        };

        var adapter = new ModKitAdapter();
        var res = await adapter.PrepareModKitPackageAsync(
            ctx,
            new ModKitPrepareOptions(
                ConvertTextures: true,
                RunBlenderHeadlessPass: false,
                RequireUcxCollisionForStaticProp: false,
                RequireUv1: true,
                KnownHasUv1: true,
                KnownWeightsNormalized: true,
                KnownMaxBoneInfluences: 4,
                KnownHeightCm: 168.5,
                KnownUpperArmDownDeg: ModKitAdapter.ZoiRefUpperArmDownDeg,
                KnownElbowForwardBendDeg: ModKitAdapter.ZoiRefElbowBendDeg,
                KnownThighOutwardSplayDeg: ModKitAdapter.ZoiRefThighSplayDeg,
                KnownHeelOffsetCm: 4.0,
                KnownMinZCm: 4.0,
                GenerateModDescriptor: true,
                ModVersion: "2.1.0",
                RequireZoiHeightAndPoseCheck: true));

        Assert.True(res.Ok, res.Error);
        Assert.NotNull(res.Report);
        Assert.True(res.Report!.Passed);
        Assert.NotNull(res.Report.Checks.ZoiPosture);
        Assert.True(res.Report.Checks.ZoiPosture!.PostureVerified);
        Assert.Equal(4.0, res.Report.Checks.ZoiPosture.HeelOffsetCm);

        Assert.False(string.IsNullOrWhiteSpace(res.ModDescriptorPath));
        Assert.True(File.Exists(res.ModDescriptorPath!));
        Assert.NotNull(res.Descriptor);
        Assert.Equal("2.1.0", res.Descriptor!.Version);
        Assert.Equal("DirectX", res.Descriptor.CoordinateSystem.NormalFormat);
        Assert.Contains("HeelOffset", res.Descriptor.Tags);
    }

    [Fact]
    public async Task ModKitAdapter_PrepareModKitPackage_FlagsMeterScaleAndOutOfRangeZoiHeight()
    {
        var jobDir = Path.Combine(_tempRoot, "modkit_zoi_fail");
        Directory.CreateDirectory(jobDir);
        var fbxPath = WriteSampleAsciiFbx(Path.Combine(jobDir, "BadScale.fbx"));

        var manifest = new PipelineManifest
        {
            JobId = "ZoiJobBad",
            AssetName = "BadScaleAvatar",
            AssetType = AssetType.Character,
            Direction = TransferDirection.ToModKit,
            TargetSkeleton = SkeletonType.InzoiBase,
            FbxFilePath = fbxPath
        };
        var settings = new AppSettings
        {
            StagingDir = jobDir,
            ModKitProjectsDir = Path.Combine(_tempRoot, "modkit_out_bad"),
            WorkspaceRoot = ResolveRepoRoot(),
            BlenderExePath = string.Empty
        };
        var ctx = new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = Path.Combine(jobDir, "manifest.json"),
            Manifest = manifest,
            Settings = settings,
            Log = _ => { },
            ReportCliError = _ => { }
        };

        var adapter = new ModKitAdapter();
        var meterRes = await adapter.PrepareModKitPackageAsync(
            ctx,
            new ModKitPrepareOptions(
                ConvertTextures: false,
                RunBlenderHeadlessPass: false,
                FailOnErrors: false,
                KnownHeightCm: 1.69,
                RequireZoiHeightAndPoseCheck: true));

        Assert.NotNull(meterRes.Report);
        Assert.Contains(meterRes.Report!.Issues, i => i.Code == "zoi_meter_scale_detected" && i.Severity == "error");

        var tallRes = await adapter.PrepareModKitPackageAsync(
            ctx,
            new ModKitPrepareOptions(
                ConvertTextures: false,
                RunBlenderHeadlessPass: false,
                FailOnErrors: false,
                KnownHeightCm: 210.0,
                KnownUpperArmDownDeg: -10.0,
                RequireZoiHeightAndPoseCheck: true));

        Assert.NotNull(tallRes.Report);
        Assert.Contains(tallRes.Report!.Issues, i => i.Code == "zoi_height_out_of_range" && i.Severity == "error");
        Assert.Contains(tallRes.Report.Issues, i => i.Code == "zoi_apose_mismatch" && i.Severity == "error");
    }

    [Fact]
    public async Task ModKitAdapter_UnpackModKitAssetAsync_ConvertsDxNormalsUnpacksOrmAndWritesProvenance()
    {
        var pkgDir = Path.Combine(_tempRoot, "packaged_mod", "CasualHoodie");
        var pkgTexDir = Path.Combine(pkgDir, "Textures");
        Directory.CreateDirectory(pkgTexDir);

        WriteSampleAsciiFbx(Path.Combine(pkgDir, "CasualHoodie.fbx"));
        CreateSolidPng(Path.Combine(pkgTexDir, "T_Hoodie_D.png"), 8, 8, r: 140, g: 160, b: 190);
        CreateSolidPng(Path.Combine(pkgTexDir, "T_Hoodie_N.png"), 8, 8, r: 128, g: 20, b: 255);
        CreateSolidPng(Path.Combine(pkgTexDir, "T_Hoodie_ORM.png"), 8, 8, r: 180, g: 90, b: 240);

        var descriptorJson = """
            {
              "schemaVersion": "1.0",
              "modId": "hub_casualhoodie",
              "displayName": "CasualHoodie",
              "cleanAssetName": "CasualHoodie",
              "assetType": "Clothing",
              "targetSkeleton": "InzoiBase",
              "version": "1.0.0",
              "createdUtc": "2026-01-01T00:00:00Z",
              "entryFbx": "CasualHoodie.fbx",
              "texturesDir": "Textures",
              "qaReportFile": "modkit_qa_report.json",
              "coordinateSystem": { "upAxis": "+Z", "forwardAxis": "+X", "unitScaleCm": 1.0, "normalFormat": "DirectX" },
              "zoiSpec": {
                "heightCm": 170.0,
                "expectedMinHeightCm": 165.0,
                "expectedMaxHeightCm": 175.0,
                "heightWithinRange": true,
                "upperArmDownDeg": -49.97,
                "elbowForwardBendDeg": 35.92,
                "thighOutwardSplayDeg": 2.5,
                "aPoseWithinTolerance": true,
                "aPoseDeviationsDeg": {},
                "heelOffsetCm": 0.0,
                "minZCm": 0.0,
                "groundedAtZero": true,
                "postureVerified": true
              },
              "materialSlots": ["MI_Hoodie"],
              "textureMaps": [],
              "ucxCollisionMeshes": [],
              "qaPassed": true,
              "tags": ["Clothing"]
            }
            """;
        await File.WriteAllTextAsync(Path.Combine(pkgDir, "mod_descriptor.json"), descriptorJson);

        var jobDir = Path.Combine(_tempRoot, "unpack_job");
        Directory.CreateDirectory(jobDir);
        var manifest = new PipelineManifest
        {
            JobId = "UnpackJob",
            AssetName = "CasualHoodie",
            Direction = TransferDirection.ToDaz,
            TargetSkeleton = SkeletonType.Genesis8Female
        };
        var settings = new AppSettings
        {
            StagingDir = jobDir,
            ModKitProjectsDir = Path.Combine(_tempRoot, "packaged_mod"),
            WorkspaceRoot = ResolveRepoRoot(),
            BlenderExePath = string.Empty
        };
        var ctx = new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = Path.Combine(jobDir, "manifest.json"),
            Manifest = manifest,
            Settings = settings,
            Log = _ => { },
            ReportCliError = _ => { }
        };

        var adapter = new ModKitAdapter();
        var unpackRes = await adapter.UnpackModKitAssetAsync(
            ctx,
            sourcePackageDirOverride: pkgDir,
            convertTexturesToOpenGl: true,
            runBlenderHeadlessPass: false);

        Assert.True(unpackRes.Ok, unpackRes.Error);
        Assert.True(File.Exists(unpackRes.WorkingFbxPath));
        Assert.True(File.Exists(unpackRes.MaterialsSpecPath));
        Assert.True(File.Exists(Path.Combine(jobDir, "modkit_unpack_provenance.json")));

        var normOpenGl = Path.Combine(unpackRes.UnpackedTexturesDir, "Hoodie_Normal_OpenGL.png");
        Assert.True(File.Exists(normOpenGl));
        Assert.Equal(235, ReadFirstPixelBgra(normOpenGl).G);

        Assert.Equal(180, ReadFirstPixelBgra(Path.Combine(unpackRes.UnpackedTexturesDir, "Hoodie_AO.png")).R);
        Assert.Equal(90, ReadFirstPixelBgra(Path.Combine(unpackRes.UnpackedTexturesDir, "Hoodie_Roughness.png")).R);
        Assert.Equal(240, ReadFirstPixelBgra(Path.Combine(unpackRes.UnpackedTexturesDir, "Hoodie_Metallic.png")).R);

        var specContent = await File.ReadAllTextAsync(unpackRes.MaterialsSpecPath);
        Assert.Contains("OpenGL", specContent);
        Assert.Contains("MI_Hoodie", specContent);
    }

    // -------------------------------------------------------------------------
    // 5. AiCopilot Phase 2 Tool Routing & Script Parity (T-123)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task AiCopilot_ExecutesPhase2Tools_ProvenanceCheckpointsMaterialsVramAndModKit()
    {
        var repoRoot = ResolveRepoRoot();
        var boneMappingPath = ResolveBoneMappingPath();
        var jobDir = Path.Combine(_tempRoot, "copilot_phase2_job");
        var texDir = Path.Combine(jobDir, "Textures");
        var cpDir = Path.Combine(jobDir, "checkpoints");
        var modOutDir = Path.Combine(_tempRoot, "copilot_modkit_out");
        Directory.CreateDirectory(texDir);

        var fbxPath = WriteSampleAsciiFbx(Path.Combine(jobDir, "Phase2Asset.fbx"));
        var diffPath = Path.Combine(texDir, "Dress_BaseColor.png");
        var normPath = Path.Combine(texDir, "Dress_Normal_GL.png");
        CreateSolidPng(diffPath, 8, 8, 210, 100, 90);
        CreateSolidPng(normPath, 8, 8, 128, 35, 255);

        var dazSpecPath = Path.Combine(jobDir, "materials_spec.json");
        await File.WriteAllTextAsync(dazSpecPath, JsonSerializer.Serialize(new
        {
            schema = 1,
            sourceStation = "daz",
            normalFormat = "OpenGL",
            workflow = "MetalRough",
            materials = new[]
            {
                new
                {
                    name = "Dress_Fabric",
                    roughness = 0.65,
                    metallic = 0.0,
                    textures = new { diffuse = diffPath, normal = normPath }
                }
            }
        }));

        var manifestPath = Path.Combine(jobDir, "manifest.json");
        var manifest = new PipelineManifest
        {
            JobId = "CopilotP2",
            AssetName = "Phase2Dress",
            AssetType = AssetType.Clothing,
            Direction = TransferDirection.ToModKit,
            CurrentSkeleton = SkeletonType.Genesis8Female,
            TargetSkeleton = SkeletonType.InzoiBase,
            FbxFilePath = fbxPath,
            TexturesDir = texDir,
            MaterialSpecsPath = dazSpecPath,
            MaterialSlots = ["MI_Dress"]
        };
        manifest.SaveToFile(manifestPath);

        var settings = new AppSettings
        {
            WorkspaceRoot = repoRoot,
            BoneMappingFilePath = boneMappingPath,
            StagingDir = jobDir,
            ModKitProjectsDir = modOutDir,
            BlenderExePath = string.Empty,
            BlenderLivePort = 59991,
            MaxLivePort = 59992,
            UnrealLivePort = 59993,
            UnityLivePort = 59994,
            UnloadModelBeforeHeavy3DStep = true,
            AutoYieldTo3DEditor = false,
            CustomUnloadEndpointUrl = "http://127.0.0.1:49998/v1/unload"
        };

        var runner = new ProcessRunnerService();
        using var vramHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"unloaded":["qwen2.5-14b"]}""", Encoding.UTF8, "application/json")
        });
        using var localAi = new LocalAiService(runner, vramHandler);

        var vm = new AiCopilotViewModel(
            () => settings,
            () => manifest,
            () => manifestPath,
            () => new DraftAssetSnapshot("Phase2Dress", AssetType.Clothing, TransferDirection.ToModKit, SkeletonType.Genesis8Female, SkeletonType.InzoiBase, fbxPath, texDir),
            localAi,
            runner,
            _ => { },
            _ => { });

        // 1. record_provenance & validate_provenance
        var provRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.Unreal,
            """
            ```agent_tool
            {"tool":"record_provenance","from":"DAZ","to":"Unreal","bakedMorphs":["Elf_Ears"]}
            ```
            """,
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ record_provenance OK]", provRes.Observation);
        Assert.Equal(NodeType.Unreal, manifest.Provenance.TargetStation);

        var valProvRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.Unreal,
            """{"tool":"validate_provenance","targetStation":"Unreal"}""",
            settings);
        Assert.Contains("COMPATIBLE", valProvRes.Observation);

        // 2. convert_materials_spec (DAZ -> ModKit)
        var matOutDir = Path.Combine(jobDir, "mat_conv_modkit");
        var matConvRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            JsonSerializer.Serialize(new
            {
                tool = "convert_materials_spec",
                targetStation = "ModKit",
                specPath = dazSpecPath,
                outputDir = matOutDir
            }),
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ convert_materials_spec OK]", matConvRes.Observation);
        Assert.True(File.Exists(Path.Combine(matOutDir, "T_Dress_Fabric_N.png")));
        Assert.Equal(220, ReadFirstPixelBgra(Path.Combine(matOutDir, "T_Dress_Fabric_N.png")).G);

        // 3. save_checkpoint, list_checkpoints, restore_checkpoint
        var cpSaveRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            JsonSerializer.Serialize(new
            {
                tool = "save_checkpoint",
                station = "ModKit",
                checkpointDir = cpDir,
                label = "copilot_snap"
            }),
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ save_checkpoint OK]", cpSaveRes.Observation);

        var cpListRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            JsonSerializer.Serialize(new { tool = "list_checkpoints", checkpointDir = cpDir }),
            settings);
        Assert.Contains("copilot_snap", cpListRes.Observation);

        var originalFbxBytes = await File.ReadAllBytesAsync(fbxPath);
        await File.WriteAllTextAsync(fbxPath, "; OVERWRITTEN");
        var savedCp = LiveBridgeService.ListSceneCheckpoints(cpDir)[0];
        var cpRestoreRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            JsonSerializer.Serialize(new
            {
                tool = "restore_checkpoint",
                checkpointDir = cpDir,
                checkpointId = savedCp.CheckpointId
            }),
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ restore_checkpoint OK]", cpRestoreRes.Observation);
        Assert.Equal(originalFbxBytes, await File.ReadAllBytesAsync(fbxPath));

        // 4. prepare_vram
        var vramRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.Unreal,
            """{"tool":"prepare_vram","station":"Unreal","action":"import_fbx"}""",
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ prepare_vram OK]", vramRes.Observation);
        Assert.Equal(1, vramHandler.CallCount);

        // 5. prepare_modkit_package (with Zoi options) & unpack_modkit_package
        var prepModRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            """{"tool":"prepare_modkit_package","runBlenderHeadlessPass":false,"knownHeightCm":169.0,"knownHasUv1":true,"knownWeightsNormalized":true,"knownMaxBoneInfluences":4,"modVersion":"1.2.3","requireUcx":false}""",
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ prepare_modkit_package OK]", prepModRes.Observation);
        Assert.Contains("mod_descriptor.json", prepModRes.Observation);

        var unpackModRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            JsonSerializer.Serialize(new
            {
                tool = "unpack_modkit_package",
                packageDir = Path.Combine(modOutDir, "Phase2Dress"),
                convertTexturesToOpenGl = true,
                runBlenderHeadlessPass = false
            }),
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ unpack_modkit_package OK]", unpackModRes.Observation);
        Assert.True(File.Exists(manifest.MaterialSpecsPath));
    }

    [Fact]
    public void AllStationScripts_ContainPhase2Contracts_AndUnityStrictlyForbidsExec()
    {
        var scriptsDir = Path.Combine(ResolveRepoRoot(), "Scripts");
        Assert.True(Directory.Exists(scriptsDir));

        var dazText = File.ReadAllText(Path.Combine(scriptsDir, "daz_live_exec.dsa"));
        Assert.Contains("extract_materials_spec", dazText);
        Assert.Contains("capture_scene_pose_hierarchy", dazText);
        Assert.Contains("daz_heartbeat.txt", dazText);

        var blenderText = File.ReadAllText(Path.Combine(scriptsDir, "blender_live_addon.py"));
        Assert.Contains("capture_scene_pose_hierarchy", blenderText);
        Assert.Contains("apply_baked_animation", blenderText);

        var maxText = File.ReadAllText(Path.Combine(scriptsDir, "max_live_listener.py"));
        Assert.Contains("extract_materials_spec", maxText);
        Assert.Contains("apply_materials_spec", maxText);
        Assert.Contains("capture_scene_pose_hierarchy", maxText);

        var ue5Text = File.ReadAllText(Path.Combine(scriptsDir, "ue5_live_bridge.py"));
        Assert.Contains("extract_materials_spec", ue5Text);
        Assert.Contains("apply_materials_spec", ue5Text);
        Assert.Contains("capture_scene_pose_hierarchy", ue5Text);

        var unityText = File.ReadAllText(Path.Combine(scriptsDir, "UnityLiveBridge.cs"));
        Assert.Contains("apply_materials_spec", unityText);
        Assert.Contains("capture_scene_pose_hierarchy", unityText);
        Assert.DoesNotContain("\"exec\"", unityText, StringComparison.OrdinalIgnoreCase);
        Assert.False(LiveBridgeService.GetStationCapabilities(NodeType.Unity).SupportsExec);

        var workerText = File.ReadAllText(Path.Combine(scriptsDir, "blender_worker.py"));
        Assert.Contains("measure_zoi_posture_and_heel", workerText);
        Assert.Contains("unpack_modkit", workerText);
    }
}
