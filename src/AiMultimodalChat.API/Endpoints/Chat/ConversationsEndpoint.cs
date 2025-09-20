using AiMultimodalChat.Core.Entities;
using AiMultimodalChat.Infrastructure.Data;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AiMultimodalChat.API.Endpoints.Chat;

public class ConversationsEndpoint : Endpoint<EmptyRequest, object>
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;

    public ConversationsEndpoint(ApplicationDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public override void Configure()
    {
        Get("/chat/conversations");
        Roles("User", "Admin");
        AuthSchemes("Bearer");
    }

    public override async Task HandleAsync(EmptyRequest req, CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user == null)
        {
            ThrowError("Unauthorized");
            return;
        }

        var conversations = await _context.Conversations
            .Where(c => c.UserId == user.Id)
            .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.CreatedAt,
                c.UpdatedAt,
                MessageCount = c.Messages.Count
            })
            .ToListAsync(ct);

        await SendAsync(conversations, 200, ct);        
    }

    private async Task<User?> GetCurrentUserAsync()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null) return null;
        return await _userManager.FindByIdAsync(userId);
    }
}