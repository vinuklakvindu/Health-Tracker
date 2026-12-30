using HealthTrack.Web.Data;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Controllers;

/// <summary>System overview, accounts, trainer assignments and the audit log.</summary>
[Authorize(Roles = nameof(UserRole.Administrator))]
public class AdminController : BaseController
{
    private readonly HealthTrackDbContext _db;
    private readonly IAnalyticsService _analytics;
    private readonly IAccountService _accounts;

    public AdminController(HealthTrackDbContext db, IAnalyticsService analytics, IAccountService accounts)
    {
        _db = db;
        _analytics = analytics;
        _accounts = accounts;
    }

    public async Task<IActionResult> Dashboard() => View(await _analytics.GetAdminDashboardAsync());

    public async Task<IActionResult> Users(string? search, UserRole? role)
    {
        var query = _db.Users.AsNoTracking().Include(u => u.TrainerProfile).AsQueryable();
        if (role is not null) query = query.Where(u => u.Role == role);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(u => u.FullName.Contains(search) || u.Email.Contains(search));
        return View(new UsersViewModel { Users = await query.OrderBy(u => u.FullName).ToListAsync(), Search = search, Role = role });
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(int id, AccountStatus? status)
    {
        // Without this check a missing or unknown value would count as Active, the first value of the enum.
        if (!ModelState.IsValid || status is null) return BadRequest();
        Announce(await _accounts.SetStatusAsync(id, status.Value, CurrentUserId));
        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public IActionResult CreateStaff() => View(new CreateStaffViewModel());

    [HttpPost]
    public async Task<IActionResult> CreateStaff(CreateStaffViewModel form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await _accounts.CreateStaffAsync(form, CurrentUserId);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(form.Email), result.Message);
            return View(form);
        }
        Announce(result);
        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public async Task<IActionResult> Assignments() => View(new AssignmentsViewModel
    {
        Clients = await _db.ClientProfiles.AsNoTracking().Include(c => c.User).Include(c => c.Trainer!.User)
            .OrderBy(c => c.TrainerId != null).ThenBy(c => c.User.FullName).ToListAsync(),
        Trainers = await _db.TrainerProfiles.AsNoTracking().Include(t => t.User).Include(t => t.Clients)
            .Where(t => t.User.Status == AccountStatus.Active).OrderBy(t => t.User.FullName).ToListAsync()
    });

    [HttpPost]
    public async Task<IActionResult> Assign(int clientId, int? trainerId)
    {
        Announce(await _accounts.AssignTrainerAsync(clientId, trainerId, CurrentUserId));
        return RedirectToAction(nameof(Assignments));
    }

    public async Task<IActionResult> AuditLog() =>
        View(await _db.AuditEntries.AsNoTracking().OrderByDescending(a => a.CreatedAt).Take(200).ToListAsync());
}
