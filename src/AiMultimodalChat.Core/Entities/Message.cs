using System.ComponentModel.DataAnnotations;

namespace AiMultimodalChat.Core.Entities;

public enum MessageRole
{
    User,
    Assistant,
    System
}

public enum InputType
{
    Text,
    Image,
    Audio,
    Video
}

public class Message
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    public Guid ConversationId { get; set; }
    
    [Required]
    public MessageRole Role { get; set; }
    
    [Required]
    public string Content { get; set; } = string.Empty;
    
    public InputType? InputType { get; set; }
    public string? Model { get; set; }
    public string? FilePath { get; set; }
    public string? FileName { get; set; }
    public long? FileSize { get; set; }
    public string? MimeType { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual Conversation Conversation { get; set; } = null!;
}
