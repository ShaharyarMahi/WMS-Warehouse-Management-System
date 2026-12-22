using System.ComponentModel.DataAnnotations;

namespace WMS_Warehouse_Management_System.DTOs;

public sealed class UserDto
{
    public string Id { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public IList<string> Roles { get; set; } = [];
}

public sealed class CreateUserDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    public string FullName { get; set; } = string.Empty;
    [Required]
    public string EmployeeCode { get; set; } = string.Empty;
    [Required]
    public string Role { get; set; } = string.Empty;
    [Required, MinLength(8)]
    public string TemporaryPassword { get; set; } = string.Empty;
}

public sealed class CreatedUserDto
{
    public string Id { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool MustChangePassword { get; set; }
}
