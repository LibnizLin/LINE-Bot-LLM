using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace LineBotLLM.Services;

public class LlmOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "gpt-4o-mini";
    public int MaxHistoryMessages { get; set; } = 20;
    public string SystemPrompt { get; set; } = "You are a helpful assistant.";
}

public record ChatMessage(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] string Content
);

public class LlmService(HttpClient httpClient, IOptions<LlmOptions> options, ILogger<LlmService> logger)
{
    private readonly LlmOptions _options = options.Value;

    public async Task<string> GetCompletionAsync(IEnumerable<ChatMessage> history, CancellationToken ct = default)
    {
        var messages = new List<ChatMessage>
        {
            new("system", _options.SystemPrompt)
        };
        messages.AddRange(history);

        var payload = new
        {
            model = _options.Model,
            messages
        };

        var json = JsonSerializer.Serialize(payload);
        logger.LogDebug("Calling LLM model {Model} with {Count} messages", _options.Model, messages.Count);
        using var request = new HttpRequestMessage(HttpMethod.Post, _options.BaseUrl.TrimEnd('/') + "/chat/completions");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(responseJson);
        var content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        return content ?? "(no response)";
    }
}
