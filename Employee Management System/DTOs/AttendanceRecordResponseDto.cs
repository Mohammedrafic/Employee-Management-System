namespace Employee_Management_System.DTOs;

public class AttendanceRecordResponseDto
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public string EmployeeName { get; set; } = string.Empty;

    public string JobTitle { get; set; } = string.Empty;

    public string Department { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    public TimeOnly? CheckIn { get; set; }

    public TimeOnly? CheckOut { get; set; }

    public int BreakMinutes { get; set; }

    public int WorkedMinutes { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Shift { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;
}
