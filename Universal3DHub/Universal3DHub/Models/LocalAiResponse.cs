using System.Text.Json.Serialization;

namespace Universal3DHub.Models;

public sealed class LocalAiResponse
{
    [JsonPropertyName("action")]
    public string Action { get; set; } = "approve";

    [JsonPropertyName("targetTool")]
    public string TargetTool { get; set; } = "Blender";

    [JsonPropertyName("scriptCode")]
    public string ScriptCode { get; set; } = string.Empty;

    [JsonPropertyName("boneMappingSuggestions")]
    public Dictionary<string, string> BoneMappingSuggestions { get; set; } = new();

    [JsonPropertyName("comment")]
    public string Comment { get; set; } = string.Empty;
}

public sealed class OpenAiChatRequest
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("temperature")]
    public double Temperature { get; set; } = 0.1;

    [JsonPropertyName("stream")]
    public bool Stream { get; set; }

    [JsonPropertyName("messages")]
    public List<OpenAiMessage> Messages { get; set; } = [];
}

public sealed class OpenAiMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = "user";

    [JsonPropertyName("content")]
    public object Content { get; set; } = string.Empty;
}

public sealed class OpenAiContentPart
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; set; }

    [JsonPropertyName("image_url")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OpenAiImageUrl? ImageUrl { get; set; }
}

public sealed class OpenAiImageUrl
{
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;
}

public sealed class OpenAiChatCompletionResponse
{
    [JsonPropertyName("choices")]
    public List<OpenAiChoice> Choices { get; set; } = [];
}

public sealed class OpenAiChoice
{
    [JsonPropertyName("message")]
    public OpenAiChoiceMessage? Message { get; set; }

    [JsonPropertyName("delta")]
    public OpenAiChoiceMessage? Delta { get; set; }
}

public sealed class OpenAiChoiceMessage
{
    [JsonPropertyName("content")]
    public string? Content { get; set; }
}
