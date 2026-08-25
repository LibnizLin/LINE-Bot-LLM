using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LineBotLLM.Data;
using LineBotLLM.Models;
using LineBotLLM.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LineBotLLM.Controllers;

[ApiController]
[Route("webhook")]
public class WebhookController(
    AppDbContext db,
    IOptions<LineMessagingOptions> lineOptions,
    ILogger<WebhookController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post()
    {
        // Read raw body for signature verification
        Request.EnableBuffering();
        using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
        var rawBody = await reader.ReadToEndAsync();
        Request.Body.Position = 0;

        // Verify LINE signature
        if (!VerifySignature(rawBody, Request.Headers["X-Line-Signature"].ToString()))
        {
            logger.LogWarning("Invalid LINE signature.");
            return Unauthorized();
        }

        LineWebhookPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<LineWebhookPayload>(rawBody);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to deserialize webhook payload.");
            return Ok(); // Return 200 to avoid LINE retrying on parse error
        }

        if (payload?.Events is null)
            return Ok();

        foreach (var evt in payload.Events)
        {
            if (evt.Type != "message" || evt.Message?.Type != "text")
                continue;

            var userId = evt.Source?.UserId;
            var text = evt.Message.Text;
            var replyToken = evt.ReplyToken;

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(text) || string.IsNullOrEmpty(replyToken))
                continue;

            db.MessageLogs.Add(new MessageLog
            {
                UserId = userId,
                ReplyToken = replyToken,
                MessageText = text,
                Timestamp = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
        return Ok();
    }

    private bool VerifySignature(string body, string signature)
    {
        if (string.IsNullOrEmpty(signature)) return false;

        var secret = lineOptions.Value.ChannelSecret;
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(body));
        var expected = Convert.ToBase64String(hash);
        return string.Equals(expected, signature, StringComparison.Ordinal);
    }
}
