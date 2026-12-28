using System.ComponentModel.DataAnnotations;

namespace Employee_Management_System.DTOs;

public class GoogleCredentialRequestDto
{
    [Required]
    public string Credential { get; set; } = string.Empty;
}
