using System.ComponentModel.DataAnnotations;

namespace Employee_Management_System.DTOs;

public class LeaveRequestStatusDto
{
    [Required]
    [RegularExpression("^(Approved|Rejected)$")]
    public string Status { get; set; } = string.Empty;
}
