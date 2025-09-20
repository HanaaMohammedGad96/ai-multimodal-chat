using AiMultimodalChat.Core.Entities;
using AiMultimodalChat.Core.Interfaces;
using AiMultimodalChat.Core.Models;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace AiMultimodalChat.Infrastructure.AiProviders;

public class GoogleProvider : IAiProvider
{
    public string ProviderName => "Google";
    
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly string _apiKey;

    public GoogleProvider(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _apiKey = _configuration["Google:ApiKey"] ?? throw new ArgumentException("Google API key not configured");
        
        _httpClient.BaseAddress = new Uri($"https://generativelanguage.googleapis.com/v1beta/models/");
    }

    public async Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var startTime = DateTime.UtcNow;
            
            var googleRequest = CreateGoogleRequest(request);
            var json = JsonSerializer.Serialize(googleRequest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync($"{request.Model}:generateContent?key={_apiKey}", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var googleResponse = JsonSerializer.Deserialize<GoogleResponse>(responseContent);

            var processingTime = DateTime.UtcNow - startTime;

            return new AiResponse
            {
                Content = googleResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text ?? "",
                Model = request.Model,
                TokensUsed = googleResponse?.UsageMetadata?.TotalTokenCount,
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
        var googleRequest = CreateGoogleRequest(request);
        
        var json = JsonSerializer.Serialize(googleRequest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync($"{request.Model}:streamGenerateContent?key={_apiKey}", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var reader = new StreamReader(stream);

        return StreamResponse(reader, request.Model, startTime, cancellationToken);
    }

    public async Task<bool> IsModelAvailableAsync(string modelId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync($"{modelId}?key={_apiKey}", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<decimal> EstimateCostAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        // Simplified cost estimation for Gemini
        var estimatedInputTokens = request.Prompt.Length / 4;
        var estimatedOutputTokens = 1000;
        
        return estimatedInputTokens * 0.000001m + estimatedOutputTokens * 0.000001m;
    }

    private GoogleRequest CreateGoogleRequest(AiRequest request)
    {
        var parts = new List<GooglePart>
        {
            new GooglePart { Text = request.Prompt }
        };

        var contents = new List<GoogleContent>
        {
            new GoogleContent { Parts = parts }
        };

        return new GoogleRequest
        {
            Contents = contents,
            GenerationConfig = new GoogleGenerationConfig
            {
                Temperature = 0.7,
                MaxOutputTokens = 4000
            }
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
                var content = streamResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;
                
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

    private GoogleStreamResponse? TryDeserializeStreamResponse(string data)
    {
        try
        {
            return JsonSerializer.Deserialize<GoogleStreamResponse>(data);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Google API Models
    private class GoogleRequest
    {
        public List<GoogleContent> Contents { get; set; } = new();
        public GoogleGenerationConfig? GenerationConfig { get; set; }
    }

    private class GoogleContent
    {
        public List<GooglePart> Parts { get; set; } = new();
    }

    private class GooglePart
    {
        public string? Text { get; set; }
    }

    private class GoogleGenerationConfig
    {
        public double Temperature { get; set; }
        public int MaxOutputTokens { get; set; }
    }

    private class GoogleResponse
    {
        public List<GoogleCandidate>? Candidates { get; set; }
        public GoogleUsageMetadata? UsageMetadata { get; set; }
    }

    private class GoogleCandidate
    {
        public GoogleContent? Content { get; set; }
    }

    private class GoogleUsageMetadata
    {
        public int? TotalTokenCount { get; set; }
    }

    private class GoogleStreamResponse
    {
        public List<GoogleCandidate>? Candidates { get; set; }
    }
}
