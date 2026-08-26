namespace LineBotLLM.Models;

public class LabReportDto
{
    public string UserId { get; set; } = string.Empty;
    public DateTime ReportDate { get; set; }
    public double? BloodGlucose { get; set; }
    public double? HbA1c { get; set; }
    public double? TotalCholesterol { get; set; }
    public double? Triglycerides { get; set; }
    public double? LdlCholesterol { get; set; }
    public double? HdlCholesterol { get; set; }
    public double? Creatinine { get; set; }
    public string? Notes { get; set; }
}
