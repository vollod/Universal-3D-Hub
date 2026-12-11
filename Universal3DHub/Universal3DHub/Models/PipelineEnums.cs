using System.Text.Json.Serialization;

namespace Universal3DHub.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NodeType
{
    DAZ,
    Blender,
    [JsonStringEnumMemberName("3dsMax")]
    Max3ds,
    ModKit,
    LocalAI
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AssetType
{
    StaticProp,
    Clothing,
    Hair,
    Character,
    Animation
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TransferDirection
{
    ToModKit,
    ToDaz,
    Custom
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SkeletonType
{
    None,
    Genesis1Female,
    Genesis1Male,
    Genesis2Female,
    Genesis2Male,
    Genesis3Female,
    Genesis3Male,
    Genesis8Female,
    Genesis8Male,
    Genesis9,
    InzoiBase
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StepExecutionMode
{
    Auto,
    Manual
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StepStatus
{
    Pending,
    Running,
    WaitingForUser,
    Completed,
    Failed,
    Skipped
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AppThemeMode
{
    System,
    Light,
    Dark
}

