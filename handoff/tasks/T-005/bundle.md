# Пакет задачи T-005

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "task": "T-005",
  "turn": "agent",
  "base": "9064fe7",
  "round": 1,
  "bounces": 0,
  "updated": "2026-12-16T02:43:00-08:00",
  "comment": "T-001 (Variant A + .001+ + spec sync) and T-011 (SyncBundledScripts + tests) implemented. Next agent: verify via pwsh tools/verify.ps1 on Windows, then complete T-005 (MaxCopilotAgentSteps + loop guard)."
}
```


## Задача

# T-005 — Конфигурируемый лимит шагов агента и защита от зацикливания

- **Статус:** готова к работе (`turn = agent`)
- **База:** `9064fe7` + локальные патчи `T-001`, `T-011`
- **Тип:** фича / стабильность агентного цикла
- **Оценка:** 1 день

## Цель

1. Вынести жёсткий `const int maxIterations = 5` (`AiCopilotViewModel.cs:926`) в настройку `AppSettings.MaxCopilotAgentSteps` (по умолчанию `14`, допустимый диапазон `5..30`) с полем ввода на вкладке локального ИИ в `SettingsWindow.xaml`.
2. Добавить детектор повторения одинакового `agent_tool` (совпадение `tool` + нормализованных параметров/кода 2 раза подряд) в `AiCopilotViewModel.RunAgentLoopAsync`, чтобы локальная модель не сжигала весь бюджет шагов вхолостую, а получала короткую подсказку сменить действие или остановиться.

## Ограничения

- Работать только в контуре `AppSettings.cs`, `AiCopilotViewModel.cs`, `Views/SettingsWindow.xaml` и `Universal3DHub.Tests/`.
- Не менять существующую логику `FloatingCommandWindow`, `AutoYieldTo3DEditor`, а также мосты `max_*`, `ue5_*`, `Unity*`.
- Соблюдать совместимость десериализации `settings.json` (при выходе значения за `5..30` или при отсутствии поля использовать `Math.Clamp(..., 5, 30)` / default `14`).

## Критерии приёмки

1. `pwsh tools/verify.ps1` полностью зелёный (`STATUS: PASS`, записан в `logs/build.txt`).
2. `MaxCopilotAgentSteps` сериализуется в `AppSettings` и ограничивается диапазоном `5..30` при значении по умолчанию `14`.
3. Юнит-тесты проверяют: нормализацию/клэмпинг `MaxCopilotAgentSteps` и срабатывание защиты от дублирующегося вызова `agent_tool`.



## Исходники


### `Universal3DHub/Universal3DHub/Models/AppSettings.cs` (261 строк)

```csharp
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace Universal3DHub.Models;

public sealed class AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    // Интерфейс и поведение окна
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.System;
    public bool AutoYieldTo3DEditor { get; set; } = true;
    public double? FloatingCommandLeft { get; set; }
    public double? FloatingCommandTop { get; set; }
    public double FloatingCommandWidth { get; set; } = 420;
    public double FloatingCommandHeight { get; set; } = 195;

    // Рабочие директории
    public string WorkspaceRoot { get; set; } = @"D:\Ai_Box\3D_Hub_Workspace";
    public string ScriptsDirectory { get; set; } = @"D:\Ai_Box\3D_Hub_Workspace\Scripts";
    public string BoneMappingFilePath { get; set; } = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");

    // Исполняемые файлы 3D-пакетов и личные библиотеки DAZ
    public string BlenderExePath { get; set; } = @"C:\Program Files\Blender Foundation\Blender 4.2\blender.exe";
    public string MaxExePath { get; set; } = @"C:\Program Files\Autodesk\3ds Max 2024\3dsmax.exe";
    public string MaxBatchExePath { get; set; } = @"C:\Program Files\Autodesk\3ds Max 2024\3dsmaxbatch.exe";
    public string DazExePath { get; set; } = @"C:\Program Files\DAZ 3D\DAZStudio4\DAZStudio.exe";
    public string DazCustomLibrary1Dir { get; set; } = string.Empty;
    public string DazCustomLibrary2Dir { get; set; } = string.Empty;
    public string ModKitProjectsDir { get; set; } = @"D:\inZOI_ModKit\Projects";
    public string UnrealProjectsDir { get; set; } = @"D:\UE5_Projects\Imported";
    public string UnityProjectsDir { get; set; } = @"D:\Unity_Projects\MyProject\Assets\Imported";

    // Эталонные FBX-меши и скелет inZOI для автоподгонки одежды и переноса весов (Этап 3)
    public string ZoiFemaleBodyFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Female_Body.fbx";
    public string ZoiMaleBodyFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Male_Body.fbx";
    public string ZoiBaseSkeletonFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Base_Skeleton.fbx";

    // Настройки скелета и скиннинга
    public bool ForceMergeTwistToParent { get; set; } = false;
    public bool PreservePectoralBones { get; set; } = false;
    public bool ExportAnatomicalMeshes { get; set; } = false;
    public bool ExportMorphs { get; set; } = false;
    public bool PreserveCustomProportions { get; set; } = false;
    public int MaxBoneInfluencesPerVertex { get; set; } = 4;
    public int TargetAnimationFps { get; set; } = 30;
    public bool AutoConvertTexturesToUe5Pbr { get; set; } = true;
    public TargetTextureProfile TextureProfile { get; set; } = TargetTextureProfile.Ue5Inzoi;

    // Локальный ИИ (OpenAI-compatible API: LM Studio / Ollama / AgentOrchestrator) и Live Bridge
    public string LocalAiBaseUrl { get; set; } = "http://localhost:1234/v1";
    public string TextModelName { get; set; } = "qwen2.5-coder-14b-instruct";
    public string VlmModelName { get; set; } = "qwen2.5-vl-7b-instruct";
    public string LocalAiApiKey { get; set; } = "lm-studio";
    public bool UnloadModelBeforeHeavy3DStep { get; set; } = true;
    public string CustomUnloadEndpointUrl { get; set; } = string.Empty;
    public bool UseAgentOrchestratorFastForCopilot { get; set; } = true;
    public int AiTimeoutSeconds { get; set; } = 120;
    public int MaxAiRetries { get; set; } = 2;
    public int BlenderLivePort { get; set; } = 17346;
    public int MaxLivePort { get; set; } = 17347;
    public int UnrealLivePort { get; set; } = 17348;
    public int UnityLivePort { get; set; } = 17349;

    public string InboxDir => Path.Combine(WorkspaceRoot, "Inbox");
    public string StagingDir => Path.Combine(WorkspaceRoot, "Staging");
    public string OutboxDir => Path.Combine(WorkspaceRoot, "Outbox");
    public string BackupsDir => Path.Combine(WorkspaceRoot, "Backups");

    public void EnsureWorkspaceDirectories()
    {
        Directory.CreateDirectory(WorkspaceRoot);
        Directory.CreateDirectory(InboxDir);
        Directory.CreateDirectory(StagingDir);
        Directory.CreateDirectory(OutboxDir);
        Directory.CreateDirectory(BackupsDir);
        Directory.CreateDirectory(ScriptsDirectory);

        SyncBundledScripts();
        SyncBundledDocsIfMissing();
    }

    private void SyncBundledScripts()
    {
        var bundledScriptsDir = Path.Combine(AppContext.BaseDirectory, "Scripts");
        SyncBundledDirectoryWithBackup(
            bundledScriptsDir,
            ScriptsDirectory,
            Path.Combine(BackupsDir, "Scripts"),
            SearchOption.TopDirectoryOnly);
    }

    public static int SyncBundledDirectoryWithBackup(
        string sourceDir,
        string destDir,
        string backupsDir,
        SearchOption searchOption = SearchOption.TopDirectoryOnly)
    {
        if (string.IsNullOrWhiteSpace(sourceDir) || !Directory.Exists(sourceDir))
        {
            return 0;
        }

        Directory.CreateDirectory(destDir);
        var updatedCount = 0;

        foreach (var srcFile in Directory.GetFiles(sourceDir, "*.*", searchOption))
        {
            var relPath = Path.GetRelativePath(sourceDir, srcFile);
            var destFile = Path.Combine(destDir, relPath);
            var destParent = Path.GetDirectoryName(destFile);
            if (!string.IsNullOrWhiteSpace(destParent))
            {
                Directory.CreateDirectory(destParent);
            }

            if (!File.Exists(destFile))
            {
                File.Copy(srcFile, destFile, overwrite: false);
                updatedCount++;
                continue;
            }

            if (FilesHaveIdenticalContent(srcFile, destFile))
            {
                continue;
            }

            Directory.CreateDirectory(backupsDir);
            var baseName = Path.GetFileNameWithoutExtension(destFile);
            var ext = Path.GetExtension(destFile);
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmssfff");
            var backupPath = Path.Combine(backupsDir, $"{baseName}_{stamp}{ext}.bak");
            var suffix = 1;
            while (File.Exists(backupPath))
            {
                backupPath = Path.Combine(backupsDir, $"{baseName}_{stamp}_{suffix++}{ext}.bak");
            }

            File.Copy(destFile, backupPath, overwrite: false);
            File.Copy(srcFile, destFile, overwrite: true);
            updatedCount++;
        }

        return updatedCount;
    }

    private static bool FilesHaveIdenticalContent(string firstPath, string secondPath)
    {
        var firstInfo = new FileInfo(firstPath);
        var secondInfo = new FileInfo(secondPath);
        if (firstInfo.Length != secondInfo.Length)
        {
            return false;
        }

        using var firstStream = File.OpenRead(firstPath);
        using var secondStream = File.OpenRead(secondPath);
        var firstHash = SHA256.HashData(firstStream);
        var secondHash = SHA256.HashData(secondStream);
        return firstHash.AsSpan().SequenceEqual(secondHash);
    }

    private void SyncBundledDocsIfMissing()
    {
        var bundledDocsDir = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (!Directory.Exists(bundledDocsDir)) return;

        var targetDocsDir = Path.Combine(WorkspaceRoot, "Docs");
        Directory.CreateDirectory(targetDocsDir);
        foreach (var srcFile in Directory.GetFiles(bundledDocsDir, "*.*", SearchOption.AllDirectories))
        {
            var relPath = Path.GetRelativePath(bundledDocsDir, srcFile);
            var destFile = Path.Combine(targetDocsDir, relPath);
            var destParent = Path.GetDirectoryName(destFile);
            if (!string.IsNullOrWhiteSpace(destParent))
            {
                Directory.CreateDirectory(destParent);
            }
            if (!File.Exists(destFile))
            {
                File.Copy(srcFile, destFile, overwrite: false);
            }
        }
    }

    public AppSettings Clone()
    {
        var json = JsonSerializer.Serialize(this, JsonOptions);
        return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
    }

    public static string GetDefaultSettingsFilePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "Universal3DHub", "settings.json");
    }

    public static AppSettings Load(string? filePath = null)
    {
        var target = filePath ?? GetDefaultSettingsFilePath();
        if (!File.Exists(target))
        {
            var defaults = new AppSettings();
            defaults.ResolveBoneMappingDefault();
            return defaults;
        }

        try
        {
            var json = File.ReadAllText(target);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            loaded.ResolveBoneMappingDefault();
            return loaded;
        }
        catch
        {
            var fallback = new AppSettings();
            fallback.ResolveBoneMappingDefault();
            return fallback;
        }
    }

    public void Save(string? filePath = null)
    {
        var target = filePath ?? GetDefaultSettingsFilePath();
        var dir = Path.GetDirectoryName(target);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(target, json);
    }

    private void ResolveBoneMappingDefault()
    {
        if (!string.IsNullOrWhiteSpace(BoneMappingFilePath) && File.Exists(BoneMappingFilePath))
        {
            return;
        }

        var localCandidate = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");
        if (File.Exists(localCandidate))
        {
            BoneMappingFilePath = localCandidate;
            return;
        }

        var workspaceCandidate = Path.Combine(WorkspaceRoot, "bone_mapping.json");
        if (File.Exists(workspaceCandidate))
        {
            BoneMappingFilePath = workspaceCandidate;
        }
    }
}
```

### `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs` (строки 918-1057 из 1799)

```csharp
    private IReadOnlyList<AgentHandoffNote> GetCombinedHandoffs()
    {
        var manifest = _getActiveManifest();
        return manifest is { HandoffHistory.Count: > 0 } ? manifest.HandoffHistory : _sessionHandoffs;
    }

    private async Task RunAgentLoopAsync(CopilotContext station, AppSettings settings, CancellationToken ct)
    {
        const int maxIterations = 5;
        var conversation = Messages.ToList();
        var originalUserPrompt = conversation.LastOrDefault(m => m.IsUser)?.RawText ?? string.Empty;
        var modelOverride = ResolveCopilotModelOverride(settings);

        for (var step = 1; step <= maxIterations; step++)
        {
            ct.ThrowIfCancellationRequested();

            var systemPrompt = _contextLoader.BuildCopilotSystemPrompt(
                station,
                _getActiveManifest(),
                settings,
                isAgentLoopEnabled: true,
                latestSceneSnapshot: _latestSceneSnapshotJson,
                latestUserPrompt: originalUserPrompt,
                handoffs: GetCombinedHandoffs());

            var assistantMsg = new CopilotChatMessage
            {
                Role = "assistant",
                Context = station,
                RawText = $"[Шаг {step}/{maxIterations}] Анализ и подготовка...",
                Segments = [new CopilotSegment { Text = $"[Шаг {step}/{maxIterations}] Анализ и подготовка..." }]
            };
            Messages.Add(assistantMsg);

            var lastUiUpdate = DateTime.UtcNow;
            var rawReply = await _localAiService.StreamCopilotChatAsync(
                conversation,
                systemPrompt,
                settings,
                accumulated =>
                {
                    var now = DateTime.UtcNow;
                    if ((now - lastUiUpdate).TotalMilliseconds < 75) return;
                    lastUiUpdate = now;
                    var preview = LocalAiService.StripThinkBlocks(accumulated);
                    if (string.IsNullOrWhiteSpace(preview)) preview = $"[Шаг {step}/{maxIterations}] Модель размышляет...";
                    Application.Current?.Dispatcher.InvokeAsync(() =>
                    {
                        assistantMsg.RawText = preview;
                        assistantMsg.Segments = [new CopilotSegment { Text = preview }];
                    });
                },
                ct,
                activeContext: station,
                modelOverride: modelOverride);

            var reply = LocalAiService.StripThinkBlocks(rawReply);
            var toolReq = TryParseAgentToolRequest(reply);
            var segments = ParseMessageSegments(reply, station);

            if (toolReq is not null && !string.IsNullOrWhiteSpace(toolReq.Code) && !segments.Any(s => s.IsCode))
            {
                var (lang, targetNode) = toolReq.Tool.Trim().ToLowerInvariant() switch
                {
                    "exec_blender" => ("python", NodeType.Blender),
                    "exec_max" => ("pymxs", NodeType.Max3ds),
                    "exec_ue5" => ("ue5", NodeType.Unreal),
                    _ => ("daz", NodeType.DAZ)
                };
                segments.Add(new CopilotSegment
                {
                    CodeBlock = new CopilotCodeBlock
                    {
                        Language = lang,
                        TargetTool = targetNode,
                        Code = toolReq.Code
                    }
                });
            }

            assistantMsg.RawText = reply;
            assistantMsg.Segments = segments;
            conversation.Add(assistantMsg);
            LastCopilotError = string.Empty;

            if (toolReq is not null)
            {
                var (observation, shouldStopLoop) = await ExecuteAgentToolAsync(station, toolReq, step, maxIterations, settings, assistantMsg);
                if (shouldStopLoop)
                {
                    break;
                }

                conversation.Add(new CopilotChatMessage
                {
                    Role = "user",
                    Context = station,
                    RawText = observation,
                    Segments = [new CopilotSegment { Text = observation }]
                });
                continue;
            }

            // Если модель в авто-цикле сразу выдала блок кода (DAZ / Blender / 3ds Max / UE5), выполняем его с Undo
            var expectedToolNode = station switch
            {
                CopilotContext.DAZ => NodeType.DAZ,
                CopilotContext.Blender => NodeType.Blender,
                CopilotContext.Max3ds => NodeType.Max3ds,
                CopilotContext.Unreal => NodeType.Unreal,
                _ => (NodeType?)null
            };

            var autoBlock = expectedToolNode is null
                ? null
                : segments.Select(s => s.CodeBlock).FirstOrDefault(b => b is not null && b.TargetTool == expectedToolNode.Value);

            if (autoBlock is null)
            {
                break;
            }

            await ExecuteCodeBlockAsync(autoBlock);
            if (autoBlock.ExecutionSucceeded)
            {
                break;
            }

            var fixPrompt = $"[Агент {GetShortStationName(station)} Шаг {step}/{maxIterations}] Скрипт завершился с ошибкой:\n{autoBlock.ExecutionOutput}\nИсправь код и попробуй снова.";
            conversation.Add(new CopilotChatMessage
            {
                Role = "user",
                Context = station,
                RawText = fixPrompt,
                Segments = [new CopilotSegment { Text = fixPrompt }]
            });
        }
    }

```

### `Universal3DHub/Universal3DHub/Views/SettingsWindow.xaml` (строки 243-325 из 333)

```xml
                        <Grid Margin="0,0,0,12">
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width="210" />
                                <ColumnDefinition Width="*" />
                            </Grid.ColumnDefinitions>
                            <Grid.RowDefinitions>
                                <RowDefinition Height="Auto" />
                                <RowDefinition Height="Auto" />
                                <RowDefinition Height="Auto" />
                                <RowDefinition Height="Auto" />
                                <RowDefinition Height="Auto" />
                                <RowDefinition Height="Auto" />
                                <RowDefinition Height="Auto" />
                                <RowDefinition Height="Auto" />
                                <RowDefinition Height="Auto" />
                                <RowDefinition Height="Auto" />
                                <RowDefinition Height="Auto" />
                            </Grid.RowDefinitions>

                            <TextBlock Grid.Row="0" Grid.Column="0" Text="Base URL (OpenAI-compatible)" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="0" Grid.Column="1"
                                     Text="{Binding EditableSettings.LocalAiBaseUrl}"
                                     Margin="0,0,0,8"
                                     ToolTip="Agent Orchestrator: http://127.0.0.1:5055/v1 | LM Studio: http://localhost:1234/v1 | Ollama: http://localhost:11434/v1 | Strata: http://127.0.0.1:8080/v1" />

                            <TextBlock Grid.Row="1" Grid.Column="0" Text="Текстовая модель (bpy/pymxs)" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="1" Grid.Column="1"
                                     Text="{Binding EditableSettings.TextModelName}"
                                     Margin="0,0,0,8"
                                     ToolTip="Agent Orchestrator: agent-orchestrator-auto (3 роли) или agent-orchestrator-fast | Либо имя GGUF (qwen3.5-9B-super-coder, qwen4-35b-a3b)" />

                            <TextBlock Grid.Row="2" Grid.Column="0" Text="VLM модель (анализ рендеров)" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="2" Grid.Column="1"
                                     Text="{Binding EditableSettings.VlmModelName}"
                                     Margin="0,0,0,8"
                                     ToolTip="Для Agent Orchestrator: agent-orchestrator-vision | Для LM Studio/Ollama: qwen2.5-vl-7b-instruct" />

                            <TextBlock Grid.Row="3" Grid.Column="0" Text="API Key (опционально)" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="3" Grid.Column="1" Text="{Binding EditableSettings.LocalAiApiKey}" Margin="0,0,0,8" />

                            <TextBlock Grid.Row="4" Grid.Column="0" Text="Custom VRAM Unload URL" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="4" Grid.Column="1"
                                     Text="{Binding EditableSettings.CustomUnloadEndpointUrl}"
                                     Margin="0,0,0,8"
                                     ToolTip="Для Agent Orchestrator: http://127.0.0.1:5055/v1/unload (с автоматической передачей Bearer API Key, если указан)" />

                            <TextBlock Grid.Row="5" Grid.Column="0" Text="Таймаут запроса (сек.)" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="5" Grid.Column="1"
                                     Text="{Binding EditableSettings.AiTimeoutSeconds}"
                                     Margin="0,0,0,8"
                                     ToolTip="Для Agent Orchestrator (agent-orchestrator-auto: 3 роли на 8 ГБ VRAM) рекомендуется 300–600 сек." />

                            <TextBlock Grid.Row="6" Grid.Column="0" Text="Повторов при сбое JSON" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="6" Grid.Column="1" Text="{Binding EditableSettings.MaxAiRetries}" Margin="0,0,0,8" />

                            <TextBlock Grid.Row="7" Grid.Column="0" Text="Blender Live Bridge Port" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="7" Grid.Column="1" Text="{Binding EditableSettings.BlenderLivePort}" Margin="0,0,0,8" />

                            <TextBlock Grid.Row="8" Grid.Column="0" Text="3ds Max Live Bridge Port" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="8" Grid.Column="1" Text="{Binding EditableSettings.MaxLivePort}" Margin="0,0,0,8" />

                            <TextBlock Grid.Row="9" Grid.Column="0" Text="Unreal UE5 Live Bridge Port" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="9" Grid.Column="1" Text="{Binding EditableSettings.UnrealLivePort}" Margin="0,0,0,8" />

                            <TextBlock Grid.Row="10" Grid.Column="0" Text="Unity Live Bridge Port" VerticalAlignment="Center" Margin="0,0,8,8" />
                            <TextBox Grid.Row="10" Grid.Column="1" Text="{Binding EditableSettings.UnityLivePort}" Margin="0,0,0,8" />
                        </Grid>

                        <CheckBox Content="Использовать agent-orchestrator-fast в интерактивном чате 3D-Копилота (быстрые шаги без 3-ролевого ожидания)"
                                  IsChecked="{Binding EditableSettings.UseAgentOrchestratorFastForCopilot}"
                                  Margin="0,0,0,8" />
                        <CheckBox Content="Выгружать ИИ-модель из VRAM перед запуском тяжелых 3D-шагов (Blender / Max / ModKit / UE5 / Unity)"
                                  IsChecked="{Binding EditableSettings.UnloadModelBeforeHeavy3DStep}"
                                  Margin="0,0,0,14" />

                        <StackPanel Orientation="Horizontal">
                            <Button Content="Проверить подключение ИИ" Command="{Binding TestAiConnectionCommand}" Margin="0,0,10,0" />
                            <TextBlock Text="{Binding AiTestResult}" VerticalAlignment="Center" Foreground="{DynamicResource BodyTextBrush}" TextWrapping="Wrap" />
                        </StackPanel>
                    </StackPanel>
                </ScrollViewer>
            </TabItem>
        </TabControl>
```

### `Universal3DHub/Universal3DHub.Tests/ContextLoaderAndCopilotTests.cs` (105 строк)

```csharp
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class ContextLoaderAndCopilotTests
{
    private static string ResolveWorkspaceRootWithDocs()
    {
        var bundledDocs = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (Directory.Exists(bundledDocs)) return AppContext.BaseDirectory;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))) return dir.FullName;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Папка Docs не найдена для тестов.");
    }

    [Fact]
    public void ContextLoader_LoadsAll19KnowledgeDocumentsIncluding15Skills()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs()
        };

        var loader = new ContextLoaderService();
        loader.Reload(settings);

        Assert.Equal(19, loader.LoadedDocuments.Count);
        Assert.Equal(15, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void BuildCopilotSystemPrompt_InjectsCreativeContextAndStationSkills()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs()
        };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var manifest = new PipelineManifest
        {
            AssetName = "VampireDwarfArmor",
            AssetType = AssetType.Clothing,
            CreativeContext = new CreativeContextState
            {
                CurrentGoal = "Сделать карлика с эльфийскими ушами",
                AppliedMorphsAndShapeKeys = ["Elf_Ears: 1.0", "Dwarf_Short: 0.7"]
            }
        };

        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Unity,
            manifest,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Создай URP материал и сделай эльфийские уши",
            handoffs: [new AgentHandoffNote { FromAgent = "Blender", ToAgent = "Unity", Summary = "Экспортирован FBX" }]);

        Assert.Contains("Unity URP/HDRP", prompt);
        Assert.Contains("Сделать карлика с эльфийскими ушами", prompt);
        Assert.Contains("Blender -> Unity", prompt);
        Assert.Contains("skills/unity_humanoid_and_urp.md", prompt);
        Assert.Contains("skills/creative_proportions_fantasy.md", prompt);
    }

    [Fact]
    public void ParseMessageSegments_InfersEditorTargetsAndSkipsAgentToolFence()
    {
        var markdown = """
                       Сначала выполним шаг агента:
                       ```agent_tool
                       {"tool":"inspect_scene"}
                       ```
                       Вот готовый скрипт Blender:
                       ```python
                       import bpy
                       bpy.ops.object.select_all(action='SELECT')
                       ```
                       И скрипт для Unity:
                       ```csharp
                       using UnityEditor;
                       public class TestImport {}
                       ```
                       """;

        var segments = AiCopilotViewModel.ParseMessageSegments(markdown, CopilotContext.General);

        var codeBlocks = segments.Where(s => s.IsCode).Select(s => s.CodeBlock!).ToList();
        Assert.Equal(2, codeBlocks.Count);
        Assert.Equal(NodeType.Blender, codeBlocks[0].TargetTool);
        Assert.Equal(NodeType.Unity, codeBlocks[1].TargetTool);
        Assert.DoesNotContain(segments, s => (s.Text ?? string.Empty).Contains("inspect_scene", StringComparison.Ordinal));
    }
}
```



## Контракт ответа (обязателен)

## 5. Формат ответа Gemini

Ровно четыре блока, в таком порядке. Без преамбул и извинений.

````markdown
## ПЛАН
1–5 пунктов: что и зачем.

## ПАТЧ
```diff
--- a/путь/файл.cs
+++ b/путь/файл.cs
@@ ...
```
Новый файл целиком — блоком ```file path=путь/файл.cs

## ПРОВЕРКА
Команды и критерии, по которым видно, что готово.

## РИСКИ
Что может сломаться и куда смотреть глазами.
````

Правила:
- **Один патч — одна задача.** Не «заодно поправил ещё пять файлов».
- **Не выдумывать API.** Ссылаться только на то, что есть в `context.md`.
- **Unified diff обязателен**; при сомнении — полный файл в блоке `file`.
- Если данных не хватает — блок `## ПЛАН` с одним пунктом «нужен файл X» и пустой `## ПАТЧ`.