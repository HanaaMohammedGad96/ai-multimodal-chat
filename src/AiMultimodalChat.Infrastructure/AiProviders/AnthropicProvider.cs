using AiMultimodalChat.Core.Entities;
using AiMultimodalChat.Core.Interfaces;
using AiMultimodalChat.Core.Models;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace AiMultimodalChat.Infrastructure.AiProviders;

public class AnthropicProvider : IAiProvider
{
    public string ProviderName => "Anthropic";
    
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly string _apiKey;

    public AnthropicProvider(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _apiKey = _configuration["Anthropic:ApiKey"] ?? throw new ArgumentException("Anthropic API key not configured");
        
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        _httpClient.BaseAddress = new Uri("https://api.anthropic.com/v1/");
    }

    public async Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var startTime = DateTime.UtcNow;
            
            var anthropicRequest = CreateAnthropicRequest(request);
            var json = JsonSerializer.Serialize(anthropicRequest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("messages", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var anthropicResponse = JsonSerializer.Deserialize<AnthropicResponse>(responseContent);

            var processingTime = DateTime.UtcNow - startTime;

            return new AiResponse
            {
                Content = anthropicResponse?.Content?.FirstOrDefault()?.Text ?? "",
                Model = request.Model,
                TokensUsed = anthropicResponse?.Usage?.OutputTokens + anthropicResponse?.Usage?.InputTokens,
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
        var anthropicRequest = CreateAnthropicRequest(request);
        anthropicRequest.Stream = true;
        
        var json = JsonSerializer.Serialize(anthropicRequest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("messages", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var reader = new StreamReader(stream);

        return StreamResponse(reader, request.Model, startTime, cancellationToken);
    }

    public async Task<bool> IsModelAvailableAsync(string modelId, CancellationToken cancellationToken = default)
    {
        // Anthropic doesn't provide a models endpoint, so we'll assume common models are available
        var availableModels = new[] { "claude-3-sonnet-20240229", "claude-3-haiku-20240307", "claude-3-opus-20240229" };
        return availableModels.Contains(modelId);
    }

    public async Task<decimal> EstimateCostAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        // Simplified cost estimation
        var estimatedInputTokens = request.Prompt.Length / 4;
        var estimatedOutputTokens = 1000; // Assume 1000 tokens response
        
        return estimatedInputTokens * 0.000003m + estimatedOutputTokens * 0.000015m;
    }

    private AnthropicRequest CreateAnthropicRequest(AiRequest request)
    {
        var messages = new List<AnthropicMessage>();

        // Add conversation history if available
        if (request.ConversationHistory?.Any() == true)
        {
            foreach (var msg in request.ConversationHistory)
            {
                if (msg.Role == MessageRole.User)
                {
                    messages.Add(new AnthropicMessage
                    {
                        Role = "user",
                        Content = msg.Content
                    });
                }
                else if (msg.Role == MessageRole.Assistant)
                {
                    messages.Add(new AnthropicMessage
                    {
                        Role = "assistant",
                        Content = msg.Content
                    });
                }
            }
        }

        // Add current prompt
        messages.Add(new AnthropicMessage
        {
            Role = "user",
            Content = request.Prompt
        });

        return new AnthropicRequest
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
                var content = streamResponse?.Delta?.Text;
                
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

    private AnthropicStreamResponse? TryDeserializeStreamResponse(string data)
    {
        try
        {
            return JsonSerializer.Deserialize<AnthropicStreamResponse>(data);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Anthropic API Models
    private class AnthropicRequest
    {
        public string Model { get; set; } = string.Empty;
        public List<AnthropicMessage> Messages { get; set; } = new();
        public int MaxTokens { get; set; }
        public double Temperature { get; set; }
        public bool Stream { get; set; }
    }

    private class AnthropicMessage
    {
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    private class AnthropicResponse
    {
        public List<AnthropicContent>? Content { get; set; }
        public AnthropicUsage? Usage { get; set; }
    }

    private class AnthropicContent
    {
        public string? Text { get; set; }
    }

    private class AnthropicUsage
    {
        public int? InputTokens { get; set; }
        public int? OutputTokens { get; set; }
    }

    private class AnthropicStreamResponse
    {
        public AnthropicDelta? Delta { get; set; }
    }

    private class AnthropicDelta
    {
        public string? Text { get; set; }
    }
}
