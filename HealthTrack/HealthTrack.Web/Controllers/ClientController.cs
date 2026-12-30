using HealthTrack.Web.Data;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Controllers;

/// <summary>The client's own pages: dashboard, plans and progress.</summary>
[Authorize(Roles = nameof(UserRole.Client))]
public class ClientController : BaseController
{
    private const int DashboardWeeks = 8;
    private readonly HealthTrackDbContext _db;
    private readonly IAnalyticsService _analytics;
    private readonly IPlanService _plans;
    private readonly IAppointmentService _appointments;
    private readonly INotificationService _notifications;

    public ClientController(HealthTrackDbContext db, IAnalyticsService analytics, IPlanService plans,
        IAppointmentService appointments, INotificationService notifications)
    {
        _db = db;
        _analytics = analytics;
        _plans = plans;
        _appointments = appointments;
        _notifications = notifications;
    }

    public async Task<IActionResult> Dashboard()
    {
        var id = CurrentUserId;
        // The background job does this too. Doing it here means reminders are there on the first page after signing in.
        await _notifications.CreateDueRemindersAsync(DateTime.Now, id);

        var progress = await _analytics.GetProgressAsync(id, DashboardWeeks);
        if (progress is null) return NotFound();
        var workoutPlan = await _plans.GetActiveWorkoutPlanAsync(id);
        var appointments = await _appointments.GetForUserAsync(id, UserRole.Client);

        return View(new ClientDashboardViewModel
        {
            Client = progress.Client,
            Progress = progress,
            Week = await _analytics.GetWeekAsync(id, DateTime.Today),
            WorkoutPlan = workoutPlan,
            DietPlan = await _plans.GetActiveDietPlanAsync(id),
            TodaysExercises = workoutPlan is null || DateTime.Today < workoutPlan.StartDate || DateTime.Today > workoutPlan.EndDate
                ? Array.Empty<PlanExercise>()
                : workoutPlan.Exercises.Where(x => x.Day == DateTime.Today.DayOfWeek).ToList(),
            MealsToday = await _db.MealLogs.AsNoTracking().Where(l => l.ClientId == id && l.Date == DateTime.Today).ToListAsync(),
            Appointments = appointments.Where(a => a.StartsAt >= DateTime.Now)
                .Where(a => a.Status is AppointmentStatus.Pending or AppointmentStatus.Approved).Take(3).ToList(),
            Feedback = await _db.Feedback.AsNoTracking().Include(f => f.Trainer.User).Where(f => f.ClientId == id)
                .OrderByDescending(f => f.CreatedAt).Take(3).ToListAsync()
        });
    }

    public async Task<IActionResult> Plans() => View(await _plans.GetAllPlansAsync(CurrentUserId));

    public async Task<IActionResult> Progress(int weeks = 12)
    {
        var progress = await _analytics.GetProgressAsync(CurrentUserId, Math.Clamp(weeks, 4, 52));
        return progress is null ? NotFound() : View(progress);
    }
}
