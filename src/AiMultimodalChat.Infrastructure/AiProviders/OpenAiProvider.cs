using AiMultimodalChat.Core.Entities;
using AiMultimodalChat.Core.Interfaces;
using AiMultimodalChat.Core.Models;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace AiMultimodalChat.Infrastructure.AiProviders;

public class OpenAiProvider : IAiProvider
{
    public string ProviderName => "OpenAI";
    
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly string _apiKey;

    public OpenAiProvider(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _apiKey = _configuration["OpenAI:ApiKey"] ?? throw new ArgumentException("OpenAI API key not configured");
        
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
        _httpClient.BaseAddress = new Uri("https://api.openai.com/v1/");
    }

    public async Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var startTime = DateTime.UtcNow;
            
            var openAiRequest = CreateOpenAiRequest(request);
            var json = JsonSerializer.Serialize(openAiRequest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("chat/completions", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var openAiResponse = JsonSerializer.Deserialize<OpenAiResponse>(responseContent);

            var processingTime = DateTime.UtcNow - startTime;

            return new AiResponse
            {
                Content = openAiResponse?.Choices?.FirstOrDefault()?.Message?.Content ?? "",
                Model = request.Model,
                TokensUsed = openAiResponse?.Usage?.TotalTokens,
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
        var openAiRequest = CreateOpenAiRequest(request);
        openAiRequest.Stream = true;
        
        var json = JsonSerializer.Serialize(openAiRequest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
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
            var modelsResponse = JsonSerializer.Deserialize<OpenAiModelsResponse>(content);
            
            return modelsResponse?.Data?.Any(m => m.Id == modelId) ?? false;
        }
        catch
        {
            return false;
        }
    }

    public async Task<decimal> EstimateCostAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        // Simplified cost estimation - in production, you'd use actual pricing
        var estimatedTokens = request.Prompt.Length / 4; // Rough estimation
        return estimatedTokens * 0.00003m; // $0.03 per 1K tokens
    }

    private OpenAiRequest CreateOpenAiRequest(AiRequest request)
    {
        var messages = new List<OpenAiMessage>();

        // Add conversation history if available
        if (request.ConversationHistory?.Any() == true)
        {
            foreach (var msg in request.ConversationHistory)
            {
                messages.Add(new OpenAiMessage
                {
                    Role = msg.Role.ToString().ToLower(),
                    Content = msg.Content
                });
            }
        }

        // Add current prompt
        messages.Add(new OpenAiMessage
        {
            Role = "user",
            Content = request.Prompt
        });

        return new OpenAiRequest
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

    private OpenAiStreamResponse? TryDeserializeStreamResponse(string data)
    {
        try
        {
            return JsonSerializer.Deserialize<OpenAiStreamResponse>(data);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // OpenAI API Models
    private class OpenAiRequest
    {
        public string Model { get; set; } = string.Empty;
        public List<OpenAiMessage> Messages { get; set; } = new();
        public int MaxTokens { get; set; }
        public double Temperature { get; set; }
        public bool Stream { get; set; }
    }

    private class OpenAiMessage
    {
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    private class OpenAiResponse
    {
        public List<OpenAiChoice>? Choices { get; set; }
        public OpenAiUsage? Usage { get; set; }
    }

    private class OpenAiChoice
    {
        public OpenAiMessage? Message { get; set; }
    }

    private class OpenAiUsage
    {
        public int? TotalTokens { get; set; }
    }

    private class OpenAiStreamResponse
    {
        public List<OpenAiStreamChoice>? Choices { get; set; }
    }

    private class OpenAiStreamChoice
    {
        public OpenAiDelta? Delta { get; set; }
    }

    private class OpenAiDelta
    {
        public string? Content { get; set; }
    }

    private class OpenAiModelsResponse
    {
        public List<OpenAiModel>? Data { get; set; }
    }

    private class OpenAiModel
    {
        public string Id { get; set; } = string.Empty;
    }
}
