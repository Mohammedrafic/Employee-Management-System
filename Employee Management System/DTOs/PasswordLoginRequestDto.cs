using System.ComponentModel.DataAnnotations;

namespace Employee_Management_System.DTOs;

public class PasswordLoginRequestDto
{
    [Required]
    [MaxLength(256)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string Password { get; set; } = string.Empty;
}
