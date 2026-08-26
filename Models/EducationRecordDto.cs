namespace LineBotLLM.Models;

public class EducationRecordDto
{
    public string RecordId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTime RecordDate { get; set; }
    public string Topic { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? Educator { get; set; }
}
