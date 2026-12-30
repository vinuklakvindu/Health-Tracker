using HealthTrack.Web.Data;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Controllers;

/// <summary>Trainer dashboard, client pages and feedback.</summary>
[Authorize(Roles = nameof(UserRole.Trainer))]
public class TrainerController : BaseController
{
    private const int Weeks = 8;
    private readonly HealthTrackDbContext _db;
    private readonly IAnalyticsService _analytics;
    private readonly IPlanService _plans;
    private readonly ITrackingService _tracking;
    private readonly IAppointmentService _appointments;
    private readonly IClientAccessService _access;
    private readonly INotificationService _notifications;

    public TrainerController(HealthTrackDbContext db, IAnalyticsService analytics, IPlanService plans, ITrackingService tracking,
        IAppointmentService appointments, IClientAccessService access, INotificationService notifications)
    {
        _db = db;
        _analytics = analytics;
        _plans = plans;
        _tracking = tracking;
        _appointments = appointments;
        _access = access;
        _notifications = notifications;
    }

    public async Task<IActionResult> Dashboard()
    {
        var id = CurrentUserId;
        await _notifications.CreateDueRemindersAsync(DateTime.Now, id);
        var appointments = (await _appointments.GetForUserAsync(id, UserRole.Trainer)).Where(a => a.StartsAt >= DateTime.Now).ToList();
        return View(new TrainerDashboardViewModel
        {
            Trainer = await _db.TrainerProfiles.AsNoTracking().Include(t => t.User).SingleAsync(t => t.UserId == id),
            Clients = await _analytics.GetClientSummariesAsync(id, Weeks),
            PendingAppointments = appointments.Where(a => a.Status == AppointmentStatus.Pending).ToList(),
            UpcomingAppointments = appointments.Where(a => a.Status == AppointmentStatus.Approved).Take(5).ToList()
        });
    }

    /// <summary>Everything about one client: /Trainer/Client/5</summary>
    public async Task<IActionResult> Client(int id)
    {
        if (!await _access.CanViewAsync(User, id)) return Forbid();
        var progress = await _analytics.GetProgressAsync(id, Weeks);
        return progress is null ? NotFound() : View(new ClientDetailsViewModel
        {
            Progress = progress,
            Week = await _analytics.GetWeekAsync(id, DateTime.Today),
            WorkoutPlan = await _plans.GetActiveWorkoutPlanAsync(id),
            DietPlan = await _plans.GetActiveDietPlanAsync(id),
            RecentWorkouts = await _tracking.GetWorkoutsAsync(id, 6),
            RecentMeals = await _tracking.GetMealsAsync(id, 6),
            Feedback = await _db.Feedback.AsNoTracking().Include(f => f.Trainer.User).Where(f => f.ClientId == id)
                .OrderByDescending(f => f.CreatedAt).Take(5).ToListAsync(),
            CanEdit = true
        });
    }

    [HttpPost]
    public async Task<IActionResult> SendFeedback(int clientId, string? message)
    {
        if (!await _access.CanEditPlansAsync(User, clientId)) return Forbid();
        message = message?.Trim();
        if (string.IsNullOrEmpty(message) || message.Length > 800)
        {
            Announce(OperationResult.Failure("Write between 1 and 800 characters of feedback."));
            return RedirectToAction(nameof(Client), new { id = clientId });
        }

        _db.Feedback.Add(new TrainerFeedback { ClientId = clientId, TrainerId = CurrentUserId, Message = message });
        await _notifications.SendAsync(clientId, NotificationType.Feedback, "Feedback from your trainer",
            $"{User.Identity!.Name} left you a message.", "/Client/Dashboard#feedback");
        Announce(OperationResult.Success("Feedback sent."));
        return RedirectToAction(nameof(Client), new { id = clientId });
    }
}
