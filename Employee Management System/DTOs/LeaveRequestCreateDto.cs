using System.ComponentModel.DataAnnotations;

namespace Employee_Management_System.DTOs;

public class LeaveRequestCreateDto
{
    [Range(1, int.MaxValue)]
    public int EmployeeId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Type { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }
}
