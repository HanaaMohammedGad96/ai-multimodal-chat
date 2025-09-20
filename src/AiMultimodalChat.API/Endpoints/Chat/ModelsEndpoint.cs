using AiMultimodalChat.Core.Entities;
using AiMultimodalChat.Infrastructure.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace AiMultimodalChat.API.Endpoints.Chat;

public class ModelsEndpoint : Endpoint<EmptyRequest, object>
{
    private readonly ApplicationDbContext _context;

    public ModelsEndpoint(ApplicationDbContext context)
    {
        _context = context;
    }

    public override void Configure()
    {
        Get("/chat/models");
        AllowAnonymous();
    }

    public override async Task HandleAsync(EmptyRequest req, CancellationToken ct)
    {
        var models = await _context.AiModels
            .Where(m => m.IsActive)
            .Select(m => new
            {
                m.Id,
                m.Name,
                m.ModelId,
                m.Provider,
                m.Description,
                m.MaxTokens,
                m.CostPerToken,
                m.Capabilities
            })
            .ToListAsync(ct);

        await SendAsync(models, 200, ct);
    }
}