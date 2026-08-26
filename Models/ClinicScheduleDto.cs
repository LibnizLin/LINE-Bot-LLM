namespace LineBotLLM.Models;

public class ClinicScheduleDto
{
    public string ScheduleId { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public string DayOfWeek { get; set; } = string.Empty;
    public string TimeSlot { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
}
