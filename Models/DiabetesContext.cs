namespace LineBotLLM.Models;

public class DiabetesContext
{
    public LabReportDto? LatestLabReport { get; set; }
    public List<EducationRecordDto> EducationRecords { get; set; } = [];
    public List<ClinicScheduleDto> ClinicSchedules { get; set; } = [];

    public bool HasAnyData =>
        LatestLabReport is not null ||
        EducationRecords.Count > 0 ||
        ClinicSchedules.Count > 0;
}
