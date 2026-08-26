using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using LineBotLLM.Models;
using Microsoft.Extensions.Options;

namespace LineBotLLM.Services;

public class ExternalApiOptions
{
    public ApiEndpointOptions LabReportApi { get; set; } = new();
    public ApiEndpointOptions EducationRecordApi { get; set; } = new();
    public ApiEndpointOptions ClinicScheduleApi { get; set; } = new();
}

public class ApiEndpointOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 10;
}

public interface IDataRetrievalService
{
    Task<LabReportDto?> GetLatestLabReportAsync(string userId, CancellationToken ct = default);
    Task<List<EducationRecordDto>> GetEducationRecordsAsync(string userId, int limit = 5, CancellationToken ct = default);
    Task<List<ClinicScheduleDto>> GetClinicSchedulesAsync(CancellationToken ct = default);
    Task<string> FormatContextForPromptAsync(string userId, string userMessage, CancellationToken ct = default);
}

public class DataRetrievalService(
    IHttpClientFactory httpClientFactory,
    IOptions<ExternalApiOptions> apiOptions,
    IKeywordDetectionService keywordService,
    ILogger<DataRetrievalService> logger) : IDataRetrievalService
{
    private readonly ExternalApiOptions _apiOptions = apiOptions.Value;

    private HttpClient CreateClient(ApiEndpointOptions opts)
    {
        var client = httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds > 0 ? opts.TimeoutSeconds : 10);
        return client;
    }

    public async Task<LabReportDto?> GetLatestLabReportAsync(string userId, CancellationToken ct = default)
    {
        var opts = _apiOptions.LabReportApi;
        if (string.IsNullOrEmpty(opts.BaseUrl))
        {
            logger.LogDebug("LabReportApi BaseUrl not configured, skipping.");
            return null;
        }

        try
        {
            using var client = CreateClient(opts);
            var url = opts.BaseUrl.TrimEnd('/') + opts.Endpoint + $"?userId={Uri.EscapeDataString(userId)}";
            var response = await client.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);
            return JsonSerializer.Deserialize<LabReportDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to retrieve lab report for user {UserId}", userId);
            return null;
        }
    }

    public async Task<List<EducationRecordDto>> GetEducationRecordsAsync(string userId, int limit = 5, CancellationToken ct = default)
    {
        var opts = _apiOptions.EducationRecordApi;
        if (string.IsNullOrEmpty(opts.BaseUrl))
        {
            logger.LogDebug("EducationRecordApi BaseUrl not configured, skipping.");
            return [];
        }

        try
        {
            using var client = CreateClient(opts);
            var url = opts.BaseUrl.TrimEnd('/') + opts.Endpoint + $"?userId={Uri.EscapeDataString(userId)}&limit={limit}";
            var response = await client.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);
            return JsonSerializer.Deserialize<List<EducationRecordDto>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to retrieve education records for user {UserId}", userId);
            return [];
        }
    }

    public async Task<List<ClinicScheduleDto>> GetClinicSchedulesAsync(CancellationToken ct = default)
    {
        var opts = _apiOptions.ClinicScheduleApi;
        if (string.IsNullOrEmpty(opts.BaseUrl))
        {
            logger.LogDebug("ClinicScheduleApi BaseUrl not configured, skipping.");
            return [];
        }

        try
        {
            using var client = CreateClient(opts);
            var url = opts.BaseUrl.TrimEnd('/') + opts.Endpoint;
            var response = await client.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);
            return JsonSerializer.Deserialize<List<ClinicScheduleDto>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to retrieve clinic schedules");
            return [];
        }
    }

    public async Task<string> FormatContextForPromptAsync(string userId, string userMessage, CancellationToken ct = default)
    {
        var keywords = keywordService.DetectKeywords(userMessage);
        if (keywords.Count == 0)
            return string.Empty;

        var context = new StringBuilder();

        if (keywords.Contains("lab_report"))
        {
            var report = await GetLatestLabReportAsync(userId, ct);
            if (report is not null)
                context.AppendLine($"用戶最新檢驗報告（{report.ReportDate:yyyy-MM-dd}）：\n{FormatLabReport(report)}");
        }

        if (keywords.Contains("education_record"))
        {
            var records = await GetEducationRecordsAsync(userId, 3, ct);
            if (records.Count > 0)
                context.AppendLine($"衛教紀錄（最近 {records.Count} 筆）：\n{FormatEducationRecords(records)}");
        }

        if (keywords.Contains("clinic_schedule"))
        {
            var schedules = await GetClinicSchedulesAsync(ct);
            if (schedules.Count > 0)
                context.AppendLine($"門診時刻表：\n{FormatClinicSchedules(schedules)}");
        }

        return context.ToString().TrimEnd();
    }

    private static string FormatLabReport(LabReportDto report)
    {
        var sb = new StringBuilder();
        if (report.BloodGlucose.HasValue) sb.AppendLine($"  - 血糖：{report.BloodGlucose} mg/dL");
        if (report.HbA1c.HasValue) sb.AppendLine($"  - 糖化血色素 (HbA1c)：{report.HbA1c}%");
        if (report.TotalCholesterol.HasValue) sb.AppendLine($"  - 總膽固醇：{report.TotalCholesterol} mg/dL");
        if (report.Triglycerides.HasValue) sb.AppendLine($"  - 三酸甘油脂：{report.Triglycerides} mg/dL");
        if (report.LdlCholesterol.HasValue) sb.AppendLine($"  - LDL 膽固醇：{report.LdlCholesterol} mg/dL");
        if (report.HdlCholesterol.HasValue) sb.AppendLine($"  - HDL 膽固醇：{report.HdlCholesterol} mg/dL");
        if (report.Creatinine.HasValue) sb.AppendLine($"  - 肌酸酐：{report.Creatinine} mg/dL");
        if (!string.IsNullOrEmpty(report.Notes)) sb.AppendLine($"  - 備註：{report.Notes}");
        return sb.ToString().TrimEnd();
    }

    private static string FormatEducationRecords(List<EducationRecordDto> records)
    {
        var sb = new StringBuilder();
        foreach (var r in records)
        {
            sb.AppendLine($"  [{r.RecordDate:yyyy-MM-dd}] {r.Topic}：{r.Summary}");
        }
        return sb.ToString().TrimEnd();
    }

    private static string FormatClinicSchedules(List<ClinicScheduleDto> schedules)
    {
        var sb = new StringBuilder();
        foreach (var s in schedules.Where(s => s.IsAvailable))
        {
            sb.AppendLine($"  - {s.DayOfWeek} {s.TimeSlot}（{s.DoctorName}，{s.Department}）");
        }
        return sb.ToString().TrimEnd();
    }
}
