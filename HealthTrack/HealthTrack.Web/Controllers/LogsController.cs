using HealthTrack.Web.Data;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Controllers;

/// <summary>Where clients log workouts, meals and measurements. Each page has a form and a list of recent entries.</summary>
[Authorize(Roles = nameof(UserRole.Client))]
public class LogsController : BaseController
{
    private const int RecentEntries = 30;
    private readonly ITrackingService _tracking;
    private readonly HealthTrackDbContext _db;

    public LogsController(ITrackingService tracking, HealthTrackDbContext db)
    {
        _tracking = tracking;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Workouts(int? edit, string? activity, WorkoutCategory? category, int? minutes)
    {
        // The values can be filled in from a link on the dashboard, such as "Log this workout".
        var form = new WorkoutLogForm { Activity = activity ?? "", Category = category ?? WorkoutCategory.Strength, DurationMinutes = minutes ?? 30 };
        if (edit is not null)
        {
            var log = await _db.WorkoutLogs.AsNoTracking().SingleOrDefaultAsync(l => l.Id == edit && l.ClientId == CurrentUserId);
            if (log is null) return NotFound();
            form = new WorkoutLogForm
            {
                Id = log.Id, Date = log.Date, Activity = log.Activity, Category = log.Category, Intensity = log.Intensity,
                DurationMinutes = log.DurationMinutes, CaloriesBurned = log.CaloriesBurned, Notes = log.Notes
            };
        }
        return await WorkoutsPageAsync(form);
    }

    [HttpPost]
    public async Task<IActionResult> Workouts([Bind(Prefix = "Form")] WorkoutLogForm form)
    {
        if (!ModelState.IsValid) return await WorkoutsPageAsync(form);
        Announce(await _tracking.SaveWorkoutAsync(CurrentUserId, form));
        return RedirectToAction(nameof(Workouts));
    }

    [HttpGet]
    public async Task<IActionResult> Meals(int? edit)
    {
        var form = new MealLogForm { MealType = GuessMeal(DateTime.Now.Hour) };
        if (edit is not null)
        {
            var log = await _db.MealLogs.AsNoTracking().SingleOrDefaultAsync(l => l.Id == edit && l.ClientId == CurrentUserId);
            if (log is null) return NotFound();
            form = new MealLogForm
            {
                Id = log.Id, Date = log.Date, MealType = log.MealType, Description = log.Description, Calories = log.Calories,
                ProteinGrams = log.ProteinGrams, CarbsGrams = log.CarbsGrams, FatGrams = log.FatGrams
            };
        }
        return await MealsPageAsync(form);
    }

    [HttpPost]
    public async Task<IActionResult> Meals([Bind(Prefix = "Form")] MealLogForm form)
    {
        if (form.Calories is null) ModelState.AddModelError("Form.Calories", "Enter the calories.");
        if (!ModelState.IsValid) return await MealsPageAsync(form);
        Announce(await _tracking.SaveMealAsync(CurrentUserId, form));
        return RedirectToAction(nameof(Meals));
    }

    [HttpGet]
    public async Task<IActionResult> Measurements(DateTime? edit)
    {
        var form = new MeasurementForm();
        if (edit is not null)
        {
            var metric = await _db.HealthMetrics.AsNoTracking().SingleOrDefaultAsync(m => m.ClientId == CurrentUserId && m.Date == edit.Value.Date);
            if (metric is null) return NotFound();
            form = new MeasurementForm
            {
                Date = metric.Date, WeightKg = metric.WeightKg, RestingHeartRate = metric.RestingHeartRate, SystolicPressure = metric.SystolicPressure,
                DiastolicPressure = metric.DiastolicPressure, SleepHours = metric.SleepHours, Notes = metric.Notes
            };
        }
        return await MeasurementsPageAsync(form);
    }

    [HttpPost]
    public async Task<IActionResult> Measurements([Bind(Prefix = "Form")] MeasurementForm form)
    {
        if (!ModelState.IsValid) return await MeasurementsPageAsync(form);
        Announce(await _tracking.SaveMeasurementAsync(CurrentUserId, form));
        return RedirectToAction(nameof(Measurements));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteWorkout(int id)
    {
        Announce(await _tracking.DeleteWorkoutAsync(CurrentUserId, id));
        return RedirectToAction(nameof(Workouts));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteMeal(int id)
    {
        Announce(await _tracking.DeleteMealAsync(CurrentUserId, id));
        return RedirectToAction(nameof(Meals));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteMeasurement(int id)
    {
        Announce(await _tracking.DeleteMeasurementAsync(CurrentUserId, id));
        return RedirectToAction(nameof(Measurements));
    }

    private async Task<IActionResult> WorkoutsPageAsync(WorkoutLogForm form) => View(nameof(Workouts), new LogPageViewModel<WorkoutLogForm, WorkoutLog>
    {
        Form = form,
        Entries = await _tracking.GetWorkoutsAsync(CurrentUserId, RecentEntries),
        WeightKg = await _tracking.GetLatestWeightAsync(CurrentUserId)
    });

    private async Task<IActionResult> MealsPageAsync(MealLogForm form) => View(nameof(Meals), new LogPageViewModel<MealLogForm, MealLog>
    {
        Form = form,
        Entries = await _tracking.GetMealsAsync(CurrentUserId, RecentEntries),
        DailyCalorieTarget = await _db.DietPlans.Where(p => p.ClientId == CurrentUserId && p.IsActive).Select(p => (int?)p.DailyCalorieTarget).FirstOrDefaultAsync()
    });

    private async Task<IActionResult> MeasurementsPageAsync(MeasurementForm form) => View(nameof(Measurements), new LogPageViewModel<MeasurementForm, HealthMetric>
    {
        Form = form,
        Entries = await _tracking.GetMeasurementsAsync(CurrentUserId, RecentEntries),
        HeightCm = await _db.ClientProfiles.Where(c => c.UserId == CurrentUserId).Select(c => c.HeightCm).SingleAsync()
    });

    private static MealType GuessMeal(int hour) => hour switch
    {
        < 11 => MealType.Breakfast,
        < 15 => MealType.Lunch,
        < 18 => MealType.Snack,
        _ => MealType.Dinner
    };
}
