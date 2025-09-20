namespace AiMultimodalChat.Core.DTOs;

public class ChatResponseDto
{
    public string Content { get; set; } = string.Empty;
    public string? Model { get; set; }
    public Guid MessageId { get; set; }
    public Guid ConversationId { get; set; }
    public decimal? Cost { get; set; }
    public int? TokensUsed { get; set; }
    public bool IsComplete { get; set; } = true;
    public string? Error { get; set; }
}
