namespace Employee_Management_System.Models;

public class ApplicationUser
{
    public int Id { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string NormalizedUserName { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? PasswordHash { get; set; }

    public string? GoogleSubject { get; set; }

    public bool IsActive { get; set; } = true;
}
