using System.ComponentModel.DataAnnotations;

namespace AiMultimodalChat.Core.DTOs;

public class ChatRequestDto
{
    [Required]
    public string Model { get; set; } = string.Empty;
    
    [Required]
    public string Prompt { get; set; } = string.Empty;
    
    public string InputType { get; set; } = "text";
    
    public Guid? ConversationId { get; set; }
    
    public object? File { get; set; } // Will be IFormFile in the API layer
    
    public Dictionary<string, object>? Parameters { get; set; }
}
