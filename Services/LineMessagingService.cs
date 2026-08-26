using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace LineBotLLM.Services;

public class LineMessagingOptions
{
    public string ChannelAccessToken { get; set; } = string.Empty;
    public string ChannelSecret { get; set; } = string.Empty;
}

public class LineMessagingService(HttpClient httpClient, IOptions<LineMessagingOptions> options, ILogger<LineMessagingService> logger)
{
    private const string BaseUrl = "https://api.line.me/v2/bot";
    private readonly LineMessagingOptions _options = options.Value;
    private static readonly JsonSerializerOptions JsonOptions = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public async Task DisplayLoadingAsync(string chatId, int loadingSeconds = 60)
    {
        try
        {
            var payload = new { chatId, loadingSeconds };
            await PostAsync("/chat/loading/start", payload);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to display loading for chatId {ChatId}", chatId);
        }
    }

    public async Task ReplyMessageAsync(string replyToken, string text)
    {
        var payload = new
        {
            replyToken,
            messages = new[] { new { type = "text", text } }
        };
        await PostAsync("/message/reply", payload);
    }

    private async Task PostAsync(string path, object payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        using var request = new HttpRequestMessage(HttpMethod.Post, BaseUrl + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ChannelAccessToken);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            logger.LogError("LINE API {Path} returned {StatusCode}: {Body}", path, response.StatusCode, body);
            response.EnsureSuccessStatusCode();
        }
    }
}
