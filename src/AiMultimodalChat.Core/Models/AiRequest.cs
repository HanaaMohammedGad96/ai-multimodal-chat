using AiMultimodalChat.Core.Entities;

namespace AiMultimodalChat.Core.Models;

public class AiRequest
{
    public string Model { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public InputType InputType { get; set; } = InputType.Text;
    public string? FilePath { get; set; }
    public string? FileName { get; set; }
    public string? MimeType { get; set; }
    public long? FileSize { get; set; }
    public List<Message>? ConversationHistory { get; set; }
    public Dictionary<string, object>? Parameters { get; set; }
}
