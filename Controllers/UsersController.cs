using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.Model;
using WMS_Warehouse_Management_System.Security;

namespace WMS_Warehouse_Management_System.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = WmsRoles.Admin)]
public class UsersController(UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var users = await userManager.Users.AsNoTracking().OrderBy(user => user.Email).ToListAsync(cancellationToken);
        var result = new List<object>();
        foreach (var user in users)
        {
            result.Add(new
            {
                user.Id,
                user.Email,
                user.FullName,
                user.EmployeeCode,
                user.IsActive,
                Roles = await userManager.GetRolesAsync(user)
            });
        }
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserRequest request)
    {
        if (!WmsRoles.All.Contains(request.Role, StringComparer.Ordinal))
            return BadRequest("Choose a valid system role.");

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            FullName = request.FullName.Trim(),
            EmployeeCode = request.EmployeeCode.Trim(),
            IsActive = true,
            MustChangePassword = true
        };

        var createResult = await userManager.CreateAsync(user, request.TemporaryPassword);
        if (!createResult.Succeeded)
            return BadRequest(new { errors = createResult.Errors.Select(error => error.Description) });

        var roleResult = await userManager.AddToRoleAsync(user, request.Role);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return Problem("The account could not be assigned its role.", statusCode: StatusCodes.Status500InternalServerError);
        }

        return Created("/api/users", new
        {
            user.Id,
            user.Email,
            user.FullName,
            user.EmployeeCode,
            Role = request.Role,
            user.MustChangePassword
        });
    }

    [HttpPut("{id}/active")]
    public async Task<IActionResult> SetActive(string id, [FromBody] bool isActive)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
            return NotFound();
        if (user.Id == userManager.GetUserId(User) && !isActive)
            return BadRequest("You cannot deactivate your own account.");

        user.IsActive = isActive;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(error => error.Description) });
        return NoContent();
    }
}

public sealed class CreateUserRequest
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
