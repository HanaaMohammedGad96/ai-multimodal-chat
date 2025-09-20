using AiMultimodalChat.Core.Entities;
using AiMultimodalChat.Core.Interfaces;
using AiMultimodalChat.Core.Models;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace AiMultimodalChat.Infrastructure.AiProviders;

public class DeepSeekProvider : IAiProvider
{
    public string ProviderName => "DeepSeek";
    
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly string _apiKey;

    public DeepSeekProvider(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _apiKey = _configuration["DeepSeek:ApiKey"] ?? throw new ArgumentException("DeepSeek API key not configured");
        
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
        _httpClient.BaseAddress = new Uri("https://api.deepseek.com/v1/");
    }

    public async Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var startTime = DateTime.UtcNow;
            
            var deepSeekRequest = CreateDeepSeekRequest(request);
            var json = JsonSerializer.Serialize(deepSeekRequest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("chat/completions", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var deepSeekResponse = JsonSerializer.Deserialize<DeepSeekResponse>(responseContent);

            var processingTime = DateTime.UtcNow - startTime;

            return new AiResponse
            {
                Content = deepSeekResponse?.Choices?.FirstOrDefault()?.Message?.Content ?? "",
                Model = request.Model,
                TokensUsed = deepSeekResponse?.Usage?.TotalTokens,
                ProcessingTime = processingTime,
                IsComplete = true
            };
        }
        catch (Exception ex)
        {
            return new AiResponse
            {
                Error = ex.Message,
                IsComplete = false
            };
        }
    }

    public async Task<IAsyncEnumerable<AiResponse>> GenerateStreamAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        var deepSeekRequest = CreateDeepSeekRequest(request);
        deepSeekRequest.Stream = true;
        
        var json = JsonSerializer.Serialize(deepSeekRequest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("chat/completions", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var reader = new StreamReader(stream);

        return StreamResponse(reader, request.Model, startTime, cancellationToken);
    }

    public async Task<bool> IsModelAvailableAsync(string modelId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("models", cancellationToken);
            if (!response.IsSuccessStatusCode) return false;

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var modelsResponse = JsonSerializer.Deserialize<DeepSeekModelsResponse>(content);
            
            return modelsResponse?.Data?.Any(m => m.Id == modelId) ?? false;
        }
        catch
        {
            return false;
        }
    }

    public async Task<decimal> EstimateCostAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        // DeepSeek is very cost-effective
        var estimatedTokens = request.Prompt.Length / 4;
        return estimatedTokens * 0.0000014m;
    }

    private DeepSeekRequest CreateDeepSeekRequest(AiRequest request)
    {
        var messages = new List<DeepSeekMessage>();

        // Add conversation history if available
        if (request.ConversationHistory?.Any() == true)
        {
            foreach (var msg in request.ConversationHistory)
            {
                messages.Add(new DeepSeekMessage
                {
                    Role = msg.Role.ToString().ToLower(),
                    Content = msg.Content
                });
            }
        }

        // Add current prompt
        messages.Add(new DeepSeekMessage
        {
            Role = "user",
            Content = request.Prompt
        });

        return new DeepSeekRequest
        {
            Model = request.Model,
            Messages = messages,
            MaxTokens = 4000,
            Temperature = 0.7
        };
    }

    private async IAsyncEnumerable<AiResponse> StreamResponse(StreamReader reader, string model, DateTime startTime, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string? line;
        while ((line = await reader.ReadLineAsync()) != null && !cancellationToken.IsCancellationRequested)
        {
            if (line.StartsWith("data: "))
            {
                var data = line[6..];
                if (data == "[DONE]")
                {
                    yield return new AiResponse { IsComplete = true, Model = model, ProcessingTime = DateTime.UtcNow - startTime };
                    yield break;
                }

                var streamResponse = TryDeserializeStreamResponse(data);
                var content = streamResponse?.Choices?.FirstOrDefault()?.Delta?.Content;
                
                if (!string.IsNullOrEmpty(content))
                {
                    yield return new AiResponse
                    {
                        Content = content,
                        Model = model,
                        IsStreaming = true,
                        IsComplete = false
                    };
                }
            }
        }
    }

    private DeepSeekStreamResponse? TryDeserializeStreamResponse(string data)
    {
        try
        {
            return JsonSerializer.Deserialize<DeepSeekStreamResponse>(data);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // DeepSeek API Models
    private class DeepSeekRequest
    {
        public string Model { get; set; } = string.Empty;
        public List<DeepSeekMessage> Messages { get; set; } = new();
        public int MaxTokens { get; set; }
        public double Temperature { get; set; }
        public bool Stream { get; set; }
    }

    private class DeepSeekMessage
    {
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    private class DeepSeekResponse
    {
        public List<DeepSeekChoice>? Choices { get; set; }
        public DeepSeekUsage? Usage { get; set; }
    }

    private class DeepSeekChoice
    {
        public DeepSeekMessage? Message { get; set; }
    }

    private class DeepSeekUsage
    {
        public int? TotalTokens { get; set; }
    }

    private class DeepSeekStreamResponse
    {
        public List<DeepSeekStreamChoice>? Choices { get; set; }
    }

    private class DeepSeekStreamChoice
    {
        public DeepSeekDelta? Delta { get; set; }
    }

    private class DeepSeekDelta
    {
        public string? Content { get; set; }
    }

    private class DeepSeekModelsResponse
    {
        public List<DeepSeekModel>? Data { get; set; }
    }

    private class DeepSeekModel
    {
        public string Id { get; set; } = string.Empty;
    }
}
