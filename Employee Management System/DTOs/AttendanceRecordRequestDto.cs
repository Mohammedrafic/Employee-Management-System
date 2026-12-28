using System.ComponentModel.DataAnnotations;

namespace Employee_Management_System.DTOs;

public class AttendanceRecordRequestDto
{
    [Range(1, int.MaxValue)]
    public int EmployeeId { get; set; }

    public DateOnly Date { get; set; }

    public TimeOnly? CheckIn { get; set; }

    public TimeOnly? CheckOut { get; set; }

    [Range(0, 480)]
    public int BreakMinutes { get; set; }

    [Required]
    [RegularExpression("^(Present|Late|Absent|On leave)$")]
    public string Status { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Shift { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Notes { get; set; }
}
