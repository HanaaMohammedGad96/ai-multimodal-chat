using AiMultimodalChat.Core.Interfaces;
using AiMultimodalChat.Core.Models;

namespace AiMultimodalChat.API.Services;

public class AiProviderService : IAiProviderService
{
    private readonly IEnumerable<IAiProvider> _providers;
    private readonly ILogger<AiProviderService> _logger;

    public AiProviderService(IEnumerable<IAiProvider> providers, ILogger<AiProviderService> logger)
    {
        _providers = providers;
        _logger = logger;
    }

    public async Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        var provider = GetProviderForModel(request.Model);
        if (provider == null)
        {
            return new AiResponse
            {
                Error = $"No provider found for model: {request.Model}",
                IsComplete = false
            };
        }

        try
        {
            return await provider.GenerateAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating response for model {Model}", request.Model);
            return new AiResponse
            {
                Error = ex.Message,
                IsComplete = false
            };
        }
    }

    public async Task<IAsyncEnumerable<AiResponse>> GenerateStreamAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        var provider = GetProviderForModel(request.Model);
        if (provider == null)
        {
            throw new ArgumentException($"No provider found for model: {request.Model}");
        }

        return await provider.GenerateStreamAsync(request, cancellationToken);
    }

    public async Task<bool> IsModelAvailableAsync(string modelId, CancellationToken cancellationToken = default)
    {
        var provider = GetProviderForModel(modelId);
        if (provider == null) return false;

        try
        {
            return await provider.IsModelAvailableAsync(modelId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking model availability for {ModelId}", modelId);
            return false;
        }
    }

    public async Task<decimal> EstimateCostAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        var provider = GetProviderForModel(request.Model);
        if (provider == null) return 0;

        try
        {
            return await provider.EstimateCostAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error estimating cost for model {Model}", request.Model);
            return 0;
        }
    }

    private IAiProvider? GetProviderForModel(string modelId)
    {
        // Simple model-to-provider mapping
        // In a production system, you'd want a more sophisticated mapping
        if (modelId.StartsWith("gpt-") || modelId.StartsWith("text-") || modelId.StartsWith("dall-e"))
        {
            return _providers.FirstOrDefault(p => p.ProviderName == "OpenAI");
        }
        
        if (modelId.StartsWith("claude-"))
        {
            return _providers.FirstOrDefault(p => p.ProviderName == "Anthropic");
        }
        
        if (modelId.StartsWith("gemini-"))
        {
            return _providers.FirstOrDefault(p => p.ProviderName == "Google");
        }

        // Default to OpenAI for unknown models
        return _providers.FirstOrDefault(p => p.ProviderName == "OpenAI");
    }
}
