using System.Text.Json;
using System.Text.Json.Serialization;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HealthTrack.Web.Controllers;

public class AccountController : BaseController
{
    private static readonly JsonSerializerOptions ExportOptions = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    private readonly IAccountService _accounts;

    public AccountController(IAccountService accounts) => _accounts = accounts;

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl) =>
        User.Identity?.IsAuthenticated == true ? RedirectToDashboard(CurrentRole) : View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, AllowAnonymous, EnableRateLimiting("sign-in")]
    public async Task<IActionResult> Login(LoginViewModel form)
    {
        if (!ModelState.IsValid) return View(form);

        var (user, error) = await _accounts.CheckLoginAsync(form.Email, form.Password);
        if (user is null)
        {
            ModelState.AddModelError("", error!);
            return View(form);
        }

        var properties = new AuthenticationProperties { IsPersistent = form.RememberMe };
        if (form.RememberMe) properties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7);
        await HttpContext.SignInAsync(_accounts.CreatePrincipal(user), properties);

        // Only follow links inside this site, so a login link can't send people somewhere else.
        return Url.IsLocalUrl(form.ReturnUrl) ? Redirect(form.ReturnUrl!) : RedirectToDashboard(user.Role);
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, AllowAnonymous, EnableRateLimiting("sign-in")]
    public async Task<IActionResult> Register(RegisterViewModel form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await _accounts.RegisterAsync(form);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(form.Email), result.Message);
            return View(form);
        }
        Announce(result);
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public async Task<IActionResult> Profile() => View(await _accounts.GetProfileAsync(CurrentUserId));

    [HttpPost]
    public async Task<IActionResult> Profile(ProfileViewModel form)
    {
        // These two are shown on the page but can't be changed by it.
        var saved = await _accounts.GetProfileAsync(CurrentUserId);
        form.Role = saved!.Role;
        form.Email = saved.Email;
        if (!ModelState.IsValid) return View(form);
        Announce(await _accounts.UpdateProfileAsync(CurrentUserId, form));
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, EnableRateLimiting("sign-in")]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await _accounts.ChangePasswordAsync(CurrentUserId, form);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(form.CurrentPassword), result.Message);
            return View(form);
        }
        await HttpContext.SignOutAsync();
        Announce(result);
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, Authorize(Roles = nameof(UserRole.Client))]
    public async Task<IActionResult> DownloadData()
    {
        var data = await _accounts.ExportClientDataAsync(CurrentUserId);
        return data is null ? NotFound() : File(JsonSerializer.SerializeToUtf8Bytes(data, ExportOptions), "application/json", "healthtrack-my-data.json");
    }

    [HttpPost, Authorize(Roles = nameof(UserRole.Client)), EnableRateLimiting("sign-in")]
    public async Task<IActionResult> DeleteAccount(string password)
    {
        var result = await _accounts.DeleteClientAccountAsync(CurrentUserId, password);
        Announce(result);
        if (!result.Succeeded) return RedirectToAction(nameof(Profile));
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("~/Views/Home/Status.cshtml", 403);
    }
}
