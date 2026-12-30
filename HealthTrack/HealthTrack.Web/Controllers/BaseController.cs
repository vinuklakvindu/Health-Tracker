using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using Microsoft.AspNetCore.Mvc;

namespace HealthTrack.Web.Controllers;

/// <summary>Small helpers shared by all controllers.</summary>
public abstract class BaseController : Controller
{
    protected int CurrentUserId => User.GetUserId();

    protected UserRole CurrentRole =>
        User.IsInRole(nameof(UserRole.Administrator)) ? UserRole.Administrator
        : User.IsInRole(nameof(UserRole.Trainer)) ? UserRole.Trainer
        : UserRole.Client;

    /// <summary>Shows the result as a message on the next page.</summary>
    protected void Announce(OperationResult result) =>
        TempData[result.Succeeded ? "Success" : "Error"] = result.Message;

    /// <summary>Each role starts on its own dashboard.</summary>
    protected IActionResult RedirectToDashboard(UserRole role) => role switch
    {
        UserRole.Administrator => RedirectToAction("Dashboard", "Admin"),
        UserRole.Trainer => RedirectToAction("Dashboard", "Trainer"),
        _ => RedirectToAction("Dashboard", "Client")
    };
}
