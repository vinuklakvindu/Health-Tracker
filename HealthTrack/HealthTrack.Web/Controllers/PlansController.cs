using HealthTrack.Web.Data;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Controllers;

/// <summary>Trainers write, change and archive plans here. Each action first checks that the client is theirs.</summary>
[Authorize(Roles = nameof(UserRole.Trainer))]
public class PlansController : BaseController
{
    private readonly HealthTrackDbContext _db;
    private readonly IPlanService _plans;
    private readonly IClientAccessService _access;

    public PlansController(HealthTrackDbContext db, IPlanService plans, IClientAccessService access)
    {
        _db = db;
        _plans = plans;
        _access = access;
    }

    /// <summary>Opens an empty form for a client, or an existing plan when an id is given.</summary>
    [HttpGet]
    public async Task<IActionResult> Workout(int? id, int clientId)
    {
        var form = new WorkoutPlanForm { ClientId = clientId, Exercises = { new PlanExerciseForm() } };
        if (id is not null)
        {
            var plan = await _plans.FindWorkoutPlanAsync(id.Value);
            if (plan is null) return NotFound();
            form = new WorkoutPlanForm
            {
                Id = plan.Id, ClientId = plan.ClientId, Name = plan.Name, Notes = plan.Notes, StartDate = plan.StartDate, EndDate = plan.EndDate,
                Exercises = plan.Exercises.OrderBy(x => x.Day.MondayIndex()).ThenBy(x => x.Id).Select(x => new PlanExerciseForm
                {
                    Day = x.Day, Name = x.Name, Category = x.Category, Sets = x.Sets, Reps = x.Reps, DurationMinutes = x.DurationMinutes
                }).ToList()
            };
        }
        if (!await _access.CanEditPlansAsync(User, form.ClientId)) return Forbid();
        form.ClientName = await GetNameAsync(form.ClientId);
        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Workout(WorkoutPlanForm form)
    {
        if (!await _access.CanEditPlansAsync(User, form.ClientId)) return Forbid();
        if (!ModelState.IsValid)
        {
            form.ClientName = await GetNameAsync(form.ClientId);
            return View(form);
        }
        Announce(await _plans.SaveWorkoutPlanAsync(CurrentUserId, form));
        return RedirectToAction("Client", "Trainer", new { id = form.ClientId });
    }

    [HttpGet]
    public async Task<IActionResult> Diet(int? id, int clientId)
    {
        var form = new DietPlanForm { ClientId = clientId, Meals = { new PlanMealForm() } };
        if (id is not null)
        {
            var plan = await _plans.FindDietPlanAsync(id.Value);
            if (plan is null) return NotFound();
            form = new DietPlanForm
            {
                Id = plan.Id, ClientId = plan.ClientId, Name = plan.Name, Notes = plan.Notes, DailyCalorieTarget = plan.DailyCalorieTarget,
                StartDate = plan.StartDate, EndDate = plan.EndDate,
                Meals = plan.Meals.OrderBy(m => m.TimeOfDay).Select(m => new PlanMealForm
                {
                    MealType = m.MealType, TimeOfDay = m.TimeOfDay, Description = m.Description, Calories = m.Calories
                }).ToList()
            };
        }
        if (!await _access.CanEditPlansAsync(User, form.ClientId)) return Forbid();
        form.ClientName = await GetNameAsync(form.ClientId);
        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Diet(DietPlanForm form)
    {
        if (!await _access.CanEditPlansAsync(User, form.ClientId)) return Forbid();
        if (!ModelState.IsValid)
        {
            form.ClientName = await GetNameAsync(form.ClientId);
            return View(form);
        }
        Announce(await _plans.SaveDietPlanAsync(CurrentUserId, form));
        return RedirectToAction("Client", "Trainer", new { id = form.ClientId });
    }

    [HttpPost]
    public async Task<IActionResult> ArchiveWorkout(int id)
    {
        var plan = await _plans.FindWorkoutPlanAsync(id);
        if (plan is null) return NotFound();
        if (!await _access.CanEditPlansAsync(User, plan.ClientId)) return Forbid();
        Announce(await _plans.ArchiveWorkoutPlanAsync(id));
        return RedirectToAction("Client", "Trainer", new { id = plan.ClientId });
    }

    [HttpPost]
    public async Task<IActionResult> ArchiveDiet(int id)
    {
        var plan = await _plans.FindDietPlanAsync(id);
        if (plan is null) return NotFound();
        if (!await _access.CanEditPlansAsync(User, plan.ClientId)) return Forbid();
        Announce(await _plans.ArchiveDietPlanAsync(id));
        return RedirectToAction("Client", "Trainer", new { id = plan.ClientId });
    }

    private Task<string> GetNameAsync(int userId) => _db.Users.Where(u => u.Id == userId).Select(u => u.FullName).SingleAsync();
}
