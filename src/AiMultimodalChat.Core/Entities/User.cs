using Microsoft.AspNetCore.Identity;

namespace AiMultimodalChat.Core.Entities;

public class User : IdentityUser
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
    
    // Navigation properties
    public virtual ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();
}
