using System.ComponentModel.DataAnnotations;

namespace Employee_Management_System.DTOs;

public class AttendanceCheckRequestDto
{
    [Range(1, int.MaxValue)]
    public int EmployeeId { get; set; }
}
