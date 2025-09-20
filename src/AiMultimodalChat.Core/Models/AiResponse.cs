namespace AiMultimodalChat.Core.Models;

public class AiResponse
{
    public string Content { get; set; } = string.Empty;
    public string? Model { get; set; }
    public decimal? Cost { get; set; }
    public int? TokensUsed { get; set; }
    public TimeSpan? ProcessingTime { get; set; }
    public bool IsStreaming { get; set; }
    public bool IsComplete { get; set; } = true;
    public string? Error { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}
