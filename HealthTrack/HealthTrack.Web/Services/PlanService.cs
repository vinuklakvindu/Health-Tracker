using HealthTrack.Web.Data;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Services;

public interface IPlanService
{
    Task<WorkoutPlan?> GetActiveWorkoutPlanAsync(int clientId);
    Task<DietPlan?> GetActiveDietPlanAsync(int clientId);
    Task<MyPlansViewModel> GetAllPlansAsync(int clientId);
    Task<WorkoutPlan?> FindWorkoutPlanAsync(int id);
    Task<DietPlan?> FindDietPlanAsync(int id);
    Task<OperationResult> SaveWorkoutPlanAsync(int trainerId, WorkoutPlanForm form);
    Task<OperationResult> SaveDietPlanAsync(int trainerId, DietPlanForm form);
    Task<OperationResult> ArchiveWorkoutPlanAsync(int id);
    Task<OperationResult> ArchiveDietPlanAsync(int id);
}

/// <summary>Workout and diet plans. Controllers check that the trainer looks after the client before calling this.</summary>
public class PlanService : IPlanService
{
    private readonly HealthTrackDbContext _db;
    private readonly INotificationService _notifications;

    public PlanService(HealthTrackDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public Task<WorkoutPlan?> GetActiveWorkoutPlanAsync(int clientId) =>
        _db.WorkoutPlans.AsNoTracking().Include(p => p.Exercises).Include(p => p.Trainer.User)
            .Where(p => p.ClientId == clientId && p.IsActive).OrderByDescending(p => p.CreatedAt).FirstOrDefaultAsync();

    public Task<DietPlan?> GetActiveDietPlanAsync(int clientId) =>
        _db.DietPlans.AsNoTracking().Include(p => p.Meals).Include(p => p.Trainer.User)
            .Where(p => p.ClientId == clientId && p.IsActive).OrderByDescending(p => p.CreatedAt).FirstOrDefaultAsync();

    public async Task<MyPlansViewModel> GetAllPlansAsync(int clientId) => new(
        await GetActiveWorkoutPlanAsync(clientId),
        await GetActiveDietPlanAsync(clientId),
        await _db.WorkoutPlans.AsNoTracking().Include(p => p.Trainer.User).Where(p => p.ClientId == clientId && !p.IsActive)
            .OrderByDescending(p => p.StartDate).ToListAsync(),
        await _db.DietPlans.AsNoTracking().Include(p => p.Trainer.User).Where(p => p.ClientId == clientId && !p.IsActive)
            .OrderByDescending(p => p.StartDate).ToListAsync());

    public Task<WorkoutPlan?> FindWorkoutPlanAsync(int id) =>
        _db.WorkoutPlans.Include(p => p.Exercises).Include(p => p.Client.User).SingleOrDefaultAsync(p => p.Id == id);

    public Task<DietPlan?> FindDietPlanAsync(int id) =>
        _db.DietPlans.Include(p => p.Meals).Include(p => p.Client.User).SingleOrDefaultAsync(p => p.Id == id);

    public async Task<OperationResult> SaveWorkoutPlanAsync(int trainerId, WorkoutPlanForm form)
    {
        var isNew = form.Id == 0;
        var plan = isNew ? new WorkoutPlan { ClientId = form.ClientId, TrainerId = trainerId } : await FindWorkoutPlanAsync(form.Id);
        if (plan is null || plan.ClientId != form.ClientId) return OperationResult.Failure("That plan no longer exists.");

        plan.Name = form.Name.Trim();
        plan.Notes = form.Notes?.Trim();
        plan.StartDate = form.StartDate.Date;
        plan.EndDate = form.EndDate.Date;

        // Replacing every line is simpler than matching old lines to new ones, and nothing else points at them.
        plan.Exercises.Clear();
        plan.Exercises.AddRange(form.Exercises.Select(x => new PlanExercise
        {
            Day = x.Day,
            Name = x.Name.Trim(),
            Category = x.Category,
            Sets = x.Sets,
            Reps = x.Reps,
            DurationMinutes = x.DurationMinutes
        }));

        if (isNew)
        {
            // The new plan takes over, and the old one becomes history.
            foreach (var old in await _db.WorkoutPlans.Where(p => p.ClientId == form.ClientId && p.IsActive).ToListAsync())
                old.IsActive = false;
            _db.WorkoutPlans.Add(plan);
        }

        await _db.SaveChangesAsync();
        await _notifications.SendAsync(form.ClientId, NotificationType.Plan,
            isNew ? "New workout plan" : "Workout plan changed", $"Your trainer {(isNew ? "wrote" : "updated")} \"{plan.Name}\".", "/Client/Plans");
        return OperationResult.Success(isNew ? "Workout plan assigned." : "Workout plan updated.");
    }

    public async Task<OperationResult> SaveDietPlanAsync(int trainerId, DietPlanForm form)
    {
        var isNew = form.Id == 0;
        var plan = isNew ? new DietPlan { ClientId = form.ClientId, TrainerId = trainerId } : await FindDietPlanAsync(form.Id);
        if (plan is null || plan.ClientId != form.ClientId) return OperationResult.Failure("That plan no longer exists.");

        plan.Name = form.Name.Trim();
        plan.Notes = form.Notes?.Trim();
        plan.DailyCalorieTarget = form.DailyCalorieTarget;
        plan.StartDate = form.StartDate.Date;
        plan.EndDate = form.EndDate.Date;
        plan.Meals.Clear();
        plan.Meals.AddRange(form.Meals.Select(m => new PlanMeal
        {
            MealType = m.MealType,
            TimeOfDay = m.TimeOfDay,
            Description = m.Description.Trim(),
            Calories = m.Calories
        }));

        if (isNew)
        {
            foreach (var old in await _db.DietPlans.Where(p => p.ClientId == form.ClientId && p.IsActive).ToListAsync())
                old.IsActive = false;
            _db.DietPlans.Add(plan);
        }

        await _db.SaveChangesAsync();
        await _notifications.SendAsync(form.ClientId, NotificationType.Plan,
            isNew ? "New diet plan" : "Diet plan changed", $"Your trainer {(isNew ? "wrote" : "updated")} \"{plan.Name}\".", "/Client/Plans");
        return OperationResult.Success(isNew ? "Diet plan assigned." : "Diet plan updated.");
    }

    public async Task<OperationResult> ArchiveWorkoutPlanAsync(int id)
    {
        await _db.WorkoutPlans.Where(p => p.Id == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.IsActive, false));
        return OperationResult.Success("Workout plan archived.");
    }

    public async Task<OperationResult> ArchiveDietPlanAsync(int id)
    {
        await _db.DietPlans.Where(p => p.Id == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.IsActive, false));
        return OperationResult.Success("Diet plan archived.");
    }
}
