using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WMS_Warehouse_Management_System.Model;
using WMS_Warehouse_Management_System.Security;

namespace WMS_Warehouse_Management_System.Controllers;

public class AccountController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager) : Controller
{
    [AllowAnonymous]
    [HttpGet("/account/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [AllowAnonymous]
    [HttpPost("/account/login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, bool rememberMe = false, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View();
        }

        var result = await signInManager.PasswordSignInAsync(user, password, isPersistent: rememberMe, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.IsLockedOut
                ? "Account is locked. Try again later."
                : "Invalid login attempt.");
            return View();
        }

        if (user.MustChangePassword)
            return RedirectToAction(nameof(ChangePassword));

        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction("Index", "Home");
    }

    [Authorize(Roles = WmsRoles.Manager)]
    [HttpGet("/manager/change-password")]
    public async Task<IActionResult> ManagerChangePassword()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        ViewData["Email"] = user.Email;
        return View("~/Views/Manager/ChangePassword.cshtml");
    }

    [Authorize(Roles = WmsRoles.Manager)]
    [HttpPost("/manager/change-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManagerChangePassword(string email, string currentPassword, string newPassword, string confirmPassword)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        ViewData["Email"] = email;
        if (!string.Equals(user.Email, email?.Trim(), StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(email), "Enter the email address for your signed-in account.");
        if (newPassword != confirmPassword)
            ModelState.AddModelError(nameof(confirmPassword), "The new passwords do not match.");
        if (!ModelState.IsValid)
            return View("~/Views/Manager/ChangePassword.cshtml");

        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View("~/Views/Manager/ChangePassword.cshtml");
        }

        user.MustChangePassword = false;
        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            foreach (var error in updateResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View("~/Views/Manager/ChangePassword.cshtml");
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["PasswordChangeSuccess"] = "Your password was changed successfully.";
        return Redirect("/manager");
    }

    [AllowAnonymous]
    [HttpGet("/account/forgot-password")]
    public IActionResult ForgotPassword() => View();

    [Authorize]
    [HttpGet("/account/change-password")]
    public IActionResult ChangePassword() => View();

    [Authorize]
    [HttpPost("/account/change-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        if (newPassword != confirmPassword)
            ModelState.AddModelError(nameof(confirmPassword), "The new passwords do not match.");
        if (!ModelState.IsValid)
            return View();

        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View();
        }

        user.MustChangePassword = false;
        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            foreach (var error in updateResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View();
        }

        await signInManager.RefreshSignInAsync(user);
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    [HttpGet("/account/access-denied")]
    public IActionResult AccessDenied() => View();

    [Authorize]
    [HttpPost("/account/logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }
}
