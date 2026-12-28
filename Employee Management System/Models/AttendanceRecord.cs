namespace Employee_Management_System.Models;

public class AttendanceRecord
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee Employee { get; set; } = null!;

    public DateOnly Date { get; set; }

    public string Department { get; set; } = string.Empty;

    public TimeOnly? CheckIn { get; set; }

    public TimeOnly? CheckOut { get; set; }

    public int BreakMinutes { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Shift { get; set; } = string.Empty;

    public string? Notes { get; set; }
}
