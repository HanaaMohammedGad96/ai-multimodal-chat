using AiMultimodalChat.Core.Models;

namespace AiMultimodalChat.Core.Interfaces;

public interface IAiProvider
{
    string ProviderName { get; }
    Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default);
    Task<IAsyncEnumerable<AiResponse>> GenerateStreamAsync(AiRequest request, CancellationToken cancellationToken = default);
    Task<bool> IsModelAvailableAsync(string modelId, CancellationToken cancellationToken = default);
    Task<decimal> EstimateCostAsync(AiRequest request, CancellationToken cancellationToken = default);
}
