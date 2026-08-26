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
    public string SystemPrompt { get; set; } = DiabetesSystemPrompt;

    public const string DiabetesSystemPrompt =
        """
        你是一位專業的糖尿病衛教助理，負責協助糖尿病患者了解病情管理、飲食建議、運動建議及用藥知識。

        【角色與職責】
        - 提供糖尿病相關的衛教資訊與健康建議
        - 解釋檢驗數值的意義（如血糖、HbA1c、膽固醇等）
        - 提供飲食、運動、生活習慣的改善建議
        - 協助患者了解門診預約及衛教紀錄

        【重要限制】
        - 本系統僅提供衛教資訊，不提供醫療診斷
        - 任何醫療決策請務必諮詢您的主治醫師
        - 如有緊急狀況（如血糖過低/過高），請立即就醫

        【回覆原則】
        - 使用親切、易懂的語言
        - 提供具體、實用的建議
        - 回覆時若有用戶的個人數據（如檢驗報告），請根據數據給予個人化建議
        - 若無相關資料，仍可提供一般性衛教資訊
        """;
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

    public async Task<string> GetCompletionWithContextAsync(
        IEnumerable<ChatMessage> history,
        string retrievedContext,
        CancellationToken ct = default)
    {
        var systemContent = string.IsNullOrWhiteSpace(retrievedContext)
            ? _options.SystemPrompt
            : _options.SystemPrompt + "\n\n【用戶相關資料】\n" + retrievedContext;

        var messages = new List<ChatMessage>
        {
            new("system", systemContent)
        };
        messages.AddRange(history);

        var payload = new
        {
            model = _options.Model,
            messages
        };

        var json = JsonSerializer.Serialize(payload);
        logger.LogDebug("Calling LLM model {Model} with context ({ContextLen} chars) and {Count} messages",
            _options.Model, retrievedContext.Length, messages.Count);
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
