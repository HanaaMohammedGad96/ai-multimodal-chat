using AiMultimodalChat.Core.DTOs;
using AiMultimodalChat.Core.Entities;
using AiMultimodalChat.Core.Models;
using AiMultimodalChat.API.Services;
using AiMultimodalChat.Infrastructure.Data;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AiMultimodalChat.API.Endpoints.Chat;

public class ChatEndpoint : Endpoint<EmptyRequest, ChatResponseDto>
{
    private readonly IAiProviderService _aiProviderService;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly IWebHostEnvironment _environment;

    public ChatEndpoint(
        IAiProviderService aiProviderService,
        ApplicationDbContext context,
        UserManager<User> userManager,
        IWebHostEnvironment environment)
    {
        _aiProviderService = aiProviderService;
        _context = context;
        _userManager = userManager;
        _environment = environment;
    }

    public override void Configure()
    {
        Post("/chat");
        Roles("User", "Admin");
        AuthSchemes("Bearer");
        AllowFileUploads();
    }

    public override async Task HandleAsync(EmptyRequest req, CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user == null)
        {
            ThrowError("Unauthorized");
            return;
        }

        // Get form data
        var model = Form["model"];
        var prompt = Form["prompt"];
        var inputType = Form["inputType"];
        var conversationIdStr = Form["conversationId"];
        var file = Files.GetFile("file");

        if (string.IsNullOrEmpty(model) || string.IsNullOrEmpty(prompt))
        {
            ThrowError("Model and prompt are required");
            return;
        }

        // Handle file upload if present
        string? filePath = null;
        if (file != null)
        {
            filePath = await SaveUploadedFileAsync(file);
        }

        // Get or create conversation
        Guid? conversationId = null;
        if (Guid.TryParse(conversationIdStr, out var convId))
        {
            conversationId = convId;
        }

        var conversation = await GetOrCreateConversationAsync(conversationId, user.Id, prompt!);

        // Save user message
        var userMessage = new Message
        {
            ConversationId = conversation.Id,
            Role = MessageRole.User,
            Content = prompt,
            InputType = Enum.Parse<InputType>(inputType.ToString() ?? "text", true),
            FilePath = filePath,
            FileName = file?.FileName,
            FileSize = file?.Length,
            MimeType = file?.ContentType,
            Model = model
        };

        _context.Messages.Add(userMessage);
        await _context.SaveChangesAsync(ct);

        // Get conversation history for context
        var conversationHistory = await _context.Messages
            .Where(m => m.ConversationId == conversation.Id && m.Id != userMessage.Id)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

        // Create AI request
        var aiRequest = new AiRequest
        {
            Model = model,
            Prompt = prompt,
            InputType = userMessage.InputType ?? InputType.Text,
            FilePath = filePath,
            FileName = file?.FileName,
            MimeType = file?.ContentType,
            FileSize = file?.Length,
            ConversationHistory = conversationHistory
        };

        // Generate AI response
        var aiResponse = await _aiProviderService.GenerateAsync(aiRequest, ct);

        // Save AI response
        var assistantMessage = new Message
        {
            ConversationId = conversation.Id,
            Role = MessageRole.Assistant,
            Content = aiResponse.Content,
            Model = model
        };

        _context.Messages.Add(assistantMessage);
        await _context.SaveChangesAsync(ct);

        await SendAsync(new ChatResponseDto
        {
            Content = aiResponse.Content,
            Model = model,
            MessageId = assistantMessage.Id,
            ConversationId = conversation.Id,
            Cost = aiResponse.Cost,
            TokensUsed = aiResponse.TokensUsed,
            IsComplete = aiResponse.IsComplete,
            Error = aiResponse.Error
        }, 200, ct);
    }

    private async Task<User?> GetCurrentUserAsync()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null) return null;
        return await _userManager.FindByIdAsync(userId);
    }

    private async Task<Conversation> GetOrCreateConversationAsync(Guid? conversationId, string userId, string prompt)
    {
        if (conversationId.HasValue)
        {
            var existingConversation = await _context.Conversations
                .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId);
            
            if (existingConversation != null)
            {
                existingConversation.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return existingConversation;
            }
        }

        // Create new conversation
        var title = prompt.Length > 50 ? prompt[..47] + "..." : prompt;
        var conversation = new Conversation
        {
            UserId = userId,
            Title = title
        };

        _context.Conversations.Add(conversation);
        await _context.SaveChangesAsync();
        return conversation;
    }

    private async Task<string> SaveUploadedFileAsync(IFormFile file)
    {
        var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads");
        if (!Directory.Exists(uploadsPath))
        {
            Directory.CreateDirectory(uploadsPath);
        }

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(uploadsPath, fileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return filePath;
    }
}