namespace LineBotLLM.Models;

public class MessageLog
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string ReplyToken { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public bool IsProcessed { get; set; } = false;
    public int RetryCount { get; set; } = 0;
    public string? ErrorMessage { get; set; }
}
