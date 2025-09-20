using AiMultimodalChat.Core.Models;

namespace AiMultimodalChat.API.Services;

public interface IAiProviderService
{
    Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default);
    Task<IAsyncEnumerable<AiResponse>> GenerateStreamAsync(AiRequest request, CancellationToken cancellationToken = default);
    Task<bool> IsModelAvailableAsync(string modelId, CancellationToken cancellationToken = default);
    Task<decimal> EstimateCostAsync(AiRequest request, CancellationToken cancellationToken = default);
}
