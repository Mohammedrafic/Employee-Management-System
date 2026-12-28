namespace Employee_Management_System.DTOs;

public class AttendanceSummaryResponseDto
{
    public DateOnly Date { get; set; }

    public int PresentCount { get; set; }

    public int LateCount { get; set; }

    public int AbsentCount { get; set; }

    public int OnLeaveCount { get; set; }

    public int? AverageWorkedMinutes { get; set; }
}
