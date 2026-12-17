using System.Globalization;
using System.Text;

namespace Universal3DHub.Models;

/// <summary>
/// Матрица возможностей и координатных осей 6 поддерживаемых 3D-станций.
/// Используется LiveBridgeService для маршрутизации и прозрачного fallback в Blender headless (--background),
/// а также ContextLoaderService для точного описания ограничений активной станции.
/// </summary>
public sealed record StationCapabilities(
    NodeType Station,
    string DisplayName,
    bool SupportsExec,
    bool SupportsDirectExportFbx,
    bool SupportsCaptureQaViews,
    bool SupportsDirectSceneQa,
    bool SupportsBlenderHeadlessFallback,
    string UpAxis,
    string ForwardAxis,
    double UnitScaleCm,
    string NormalConvention,
    string TransportMode,
    string BlenderFallbackExportAction)
{
    public static StationCapabilities Daz { get; } = new(
        Station: NodeType.DAZ,
        DisplayName: "DAZ Studio",
        SupportsExec: true,
        SupportsDirectExportFbx: true,
        SupportsCaptureQaViews: true,
        SupportsDirectSceneQa: true,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Y",
        ForwardAxis: "+Z",
        UnitScaleCm: 1.0,
        NormalConvention: "OpenGL",
        TransportMode: "FileQueue / Live Watch (daz_live_exec.dsa)",
        BlenderFallbackExportAction: "export_daz_fbx");

    public static StationCapabilities Blender { get; } = new(
        Station: NodeType.Blender,
        DisplayName: "Blender",
        SupportsExec: true,
        SupportsDirectExportFbx: true,
        SupportsCaptureQaViews: true,
        SupportsDirectSceneQa: true,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Z",
        ForwardAxis: "-Y",
        UnitScaleCm: 100.0,
        NormalConvention: "OpenGL",
        TransportMode: "Headless (--background) + TCP :17346",
        BlenderFallbackExportAction: "export_ue5_fbx");

    public static StationCapabilities Max3ds { get; } = new(
        Station: NodeType.Max3ds,
        DisplayName: "3ds Max",
        SupportsExec: true,
        SupportsDirectExportFbx: true,
        SupportsCaptureQaViews: true,
        SupportsDirectSceneQa: false,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Z",
        ForwardAxis: "-Y",
        UnitScaleCm: 1.0,
        NormalConvention: "DirectX",
        TransportMode: "TCP :17347 (max_live_listener.py)",
        BlenderFallbackExportAction: "export_modkit_fbx");

    public static StationCapabilities ModKit { get; } = new(
        Station: NodeType.ModKit,
        DisplayName: "inZOI ModKit",
        SupportsExec: false,
        SupportsDirectExportFbx: false,
        SupportsCaptureQaViews: false,
        SupportsDirectSceneQa: false,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Z",
        ForwardAxis: "+X",
        UnitScaleCm: 1.0,
        NormalConvention: "DirectX",
        TransportMode: "Staging / Disk Audit + Blender Headless Fallback",
        BlenderFallbackExportAction: "export_modkit_fbx");

    public static StationCapabilities Unreal { get; } = new(
        Station: NodeType.Unreal,
        DisplayName: "Unreal Engine 5",
        SupportsExec: true,
        SupportsDirectExportFbx: true,
        SupportsCaptureQaViews: true,
        SupportsDirectSceneQa: false,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Z",
        ForwardAxis: "+X",
        UnitScaleCm: 1.0,
        NormalConvention: "DirectX",
        TransportMode: "TCP :17348 (ue5_live_bridge.py)",
        BlenderFallbackExportAction: "export_ue5_fbx");

    public static StationCapabilities Unity { get; } = new(
        Station: NodeType.Unity,
        DisplayName: "Unity Editor",
        SupportsExec: false,
        SupportsDirectExportFbx: true,
        SupportsCaptureQaViews: true,
        SupportsDirectSceneQa: true,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Y",
        ForwardAxis: "+Z",
        UnitScaleCm: 100.0,
        NormalConvention: "OpenGL",
        TransportMode: "TCP :17349 (UnityLiveBridge.cs, без exec)",
        BlenderFallbackExportAction: "export_unity_fbx");

    private static readonly StationCapabilities LocalAiPlaceholder = new(
        Station: NodeType.LocalAI,
        DisplayName: "Local AI",
        SupportsExec: false,
        SupportsDirectExportFbx: false,
        SupportsCaptureQaViews: false,
        SupportsDirectSceneQa: false,
        SupportsBlenderHeadlessFallback: false,
        UpAxis: "+Z",
        ForwardAxis: "-Y",
        UnitScaleCm: 100.0,
        NormalConvention: "OpenGL",
        TransportMode: "OpenAI-compatible HTTP",
        BlenderFallbackExportAction: "export_ue5_fbx");

    public static IReadOnlyList<StationCapabilities> All { get; } =
    [
        Daz,
        Blender,
        Max3ds,
        ModKit,
        Unreal,
        Unity
    ];

    public static StationCapabilities ForStation(NodeType station)
    {
        return station switch
        {
            NodeType.DAZ => Daz,
            NodeType.Blender => Blender,
            NodeType.Max3ds => Max3ds,
            NodeType.ModKit => ModKit,
            NodeType.Unreal => Unreal,
            NodeType.Unity => Unity,
            NodeType.LocalAI => LocalAiPlaceholder,
            _ => throw new ArgumentOutOfRangeException(nameof(station), station, "Неизвестная станция 3D Hub.")
        };
    }

    public static StationCapabilities? ForContext(CopilotContext context)
    {
        return context switch
        {
            CopilotContext.DAZ => Daz,
            CopilotContext.Blender => Blender,
            CopilotContext.Max3ds => Max3ds,
            CopilotContext.ModKit => ModKit,
            CopilotContext.Unreal => Unreal,
            CopilotContext.Unity => Unity,
            _ => null
        };
    }

    public string FormatPromptSummary()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"ПРОФИЛЬ АКТИВНОЙ СТАНЦИИ ({DisplayName} / {Station}):");
        sb.AppendLine(
            $"- Оси и масштаб: upAxis={UpAxis}, forwardAxis={ForwardAxis}, 1 unit = {UnitScaleCm.ToString("0.##", CultureInfo.InvariantCulture)} cm, нормали={NormalConvention}.");
        sb.AppendLine($"- Транспорт: {TransportMode}.");
        sb.AppendLine(
            $"- Прямые возможности: exec={(SupportsExec ? "ДА" : "НЕТ")}, export_fbx={(SupportsDirectExportFbx ? "ДА" : "НЕТ -> Blender headless")}, capture_qa_views={(SupportsCaptureQaViews ? "ДА" : "НЕТ -> Blender headless")}, scene_qa={(SupportsDirectSceneQa ? "ДА" : "НЕТ -> Blender headless")}.");
        if (!SupportsExec)
        {
            sb.AppendLine(
                "- ОГРАНИЧЕНИЕ: Прямое выполнение произвольного кода (exec) для этой станции запрещено/недоступно; используй структурированные action-инструменты или автоматический Blender headless fallback.");
        }
        return sb.ToString().TrimEnd();
    }
}
