using System.ComponentModel.DataAnnotations;

namespace AiMultimodalChat.Core.Entities;

public enum ModelProvider
{
    OpenAI,
    Anthropic,
    Google,
    DeepSeek
}

public enum ModelCapability
{
    Text,
    Image,
    Audio,
    Video,
    Multimodal
}

public class AiModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    public string ModelId { get; set; } = string.Empty; // e.g., "gpt-4", "claude-3-sonnet"
    
    [Required]
    public ModelProvider Provider { get; set; }
    
    public string Description { get; set; } = string.Empty;
    public decimal CostPerToken { get; set; }
    public int MaxTokens { get; set; }
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    
    // JSON array of capabilities
    public string Capabilities { get; set; } = "[]";
    
    public bool HasCapability(ModelCapability capability)
    {
        return Capabilities.Contains(capability.ToString());
    }
}
