using HealthTrack.Web.Data;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Services;

public interface ITrackingService
{
    Task<IReadOnlyList<WorkoutLog>> GetWorkoutsAsync(int clientId, int count);
    Task<IReadOnlyList<MealLog>> GetMealsAsync(int clientId, int count);
    Task<IReadOnlyList<HealthMetric>> GetMeasurementsAsync(int clientId, int count);
    /// <summary>The newest logged weight, or 70 kg when there is none. Calorie estimates use it.</summary>
    Task<decimal> GetLatestWeightAsync(int clientId);
    Task<OperationResult> SaveWorkoutAsync(int clientId, WorkoutLogForm form);
    Task<OperationResult> SaveMealAsync(int clientId, MealLogForm form);
    Task<OperationResult> SaveMeasurementAsync(int clientId, MeasurementForm form);
    Task<OperationResult> DeleteWorkoutAsync(int clientId, int id);
    Task<OperationResult> DeleteMealAsync(int clientId, int id);
    Task<OperationResult> DeleteMeasurementAsync(int clientId, int id);
}

/// <summary>What clients record about themselves. Every query filters on the client id, so nobody can touch another client's log.</summary>
public class TrackingService : ITrackingService
{
    private const decimal FallbackWeightKg = 70m;
    private static readonly OperationResult NotFound = OperationResult.Failure("That entry no longer exists.");

    private readonly HealthTrackDbContext _db;

    public TrackingService(HealthTrackDbContext db) => _db = db;

    public async Task<IReadOnlyList<WorkoutLog>> GetWorkoutsAsync(int clientId, int count) =>
        await _db.WorkoutLogs.AsNoTracking().Where(l => l.ClientId == clientId)
            .OrderByDescending(l => l.Date).ThenByDescending(l => l.Id).Take(count).ToListAsync();

    public async Task<IReadOnlyList<MealLog>> GetMealsAsync(int clientId, int count) =>
        await _db.MealLogs.AsNoTracking().Where(l => l.ClientId == clientId)
            .OrderByDescending(l => l.Date).ThenByDescending(l => l.Id).Take(count).ToListAsync();

    public async Task<IReadOnlyList<HealthMetric>> GetMeasurementsAsync(int clientId, int count) =>
        await _db.HealthMetrics.AsNoTracking().Where(m => m.ClientId == clientId)
            .OrderByDescending(m => m.Date).Take(count).ToListAsync();

    public async Task<OperationResult> SaveWorkoutAsync(int clientId, WorkoutLogForm form)
    {
        var log = form.Id == 0
            ? new WorkoutLog { ClientId = clientId }
            : await _db.WorkoutLogs.SingleOrDefaultAsync(l => l.Id == form.Id && l.ClientId == clientId);
        if (log is null) return NotFound;

        // The form sends the old calories back. If they were left alone but the workout itself changed, they no longer fit.
        var calories = form.CaloriesBurned;
        var workoutChanged = log.Category != form.Category || log.Intensity != form.Intensity || log.DurationMinutes != form.DurationMinutes;
        if (form.Id != 0 && workoutChanged && calories == log.CaloriesBurned) calories = null;

        log.Date = form.Date.Date;
        log.Activity = form.Activity.Trim();
        log.Category = form.Category;
        log.Intensity = form.Intensity;
        log.DurationMinutes = form.DurationMinutes;
        log.Notes = form.Notes?.Trim();
        log.CaloriesBurned = calories
            ?? HealthMath.EstimateCalories(form.Category, form.Intensity, form.DurationMinutes, await GetLatestWeightAsync(clientId));

        if (form.Id == 0) _db.WorkoutLogs.Add(log);
        await _db.SaveChangesAsync();
        return OperationResult.Success($"Workout saved: {log.CaloriesBurned} calories burned.");
    }

    public async Task<OperationResult> SaveMealAsync(int clientId, MealLogForm form)
    {
        var log = form.Id == 0
            ? new MealLog { ClientId = clientId }
            : await _db.MealLogs.SingleOrDefaultAsync(l => l.Id == form.Id && l.ClientId == clientId);
        if (log is null) return NotFound;

        log.Date = form.Date.Date;
        log.MealType = form.MealType;
        log.Description = form.Description.Trim();
        log.Calories = form.Calories ?? 0;
        log.ProteinGrams = form.ProteinGrams;
        log.CarbsGrams = form.CarbsGrams;
        log.FatGrams = form.FatGrams;

        if (form.Id == 0) _db.MealLogs.Add(log);
        await _db.SaveChangesAsync();
        return OperationResult.Success("Meal saved.");
    }

    /// <summary>There is one set of measurements per day, so saving the same day again replaces it.</summary>
    public async Task<OperationResult> SaveMeasurementAsync(int clientId, MeasurementForm form)
    {
        var date = form.Date.Date;
        var metric = await _db.HealthMetrics.SingleOrDefaultAsync(m => m.ClientId == clientId && m.Date == date);
        var isNew = metric is null;
        metric ??= new HealthMetric { ClientId = clientId, Date = date };

        metric.WeightKg = form.WeightKg!.Value;
        metric.RestingHeartRate = form.RestingHeartRate;
        metric.SystolicPressure = form.SystolicPressure;
        metric.DiastolicPressure = form.DiastolicPressure;
        metric.SleepHours = form.SleepHours;
        metric.Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim();

        if (isNew) _db.HealthMetrics.Add(metric);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException) when (isNew)
        {
            // The same day was saved from another window at the same moment. The unique index allows one of them.
            return OperationResult.Failure($"Measurements for {date:d MMM} were just saved in another window. Check them and try again.");
        }
        return OperationResult.Success(isNew ? "Measurements saved." : $"Measurements for {date:d MMM} updated.");
    }

    public async Task<OperationResult> DeleteWorkoutAsync(int clientId, int id) =>
        await _db.WorkoutLogs.Where(l => l.Id == id && l.ClientId == clientId).ExecuteDeleteAsync() == 1
            ? OperationResult.Success("Workout deleted.") : NotFound;

    public async Task<OperationResult> DeleteMealAsync(int clientId, int id) =>
        await _db.MealLogs.Where(l => l.Id == id && l.ClientId == clientId).ExecuteDeleteAsync() == 1
            ? OperationResult.Success("Meal deleted.") : NotFound;

    public async Task<OperationResult> DeleteMeasurementAsync(int clientId, int id) =>
        await _db.HealthMetrics.Where(m => m.Id == id && m.ClientId == clientId).ExecuteDeleteAsync() == 1
            ? OperationResult.Success("Measurements deleted.") : NotFound;

    public async Task<decimal> GetLatestWeightAsync(int clientId) =>
        await _db.HealthMetrics.Where(m => m.ClientId == clientId).OrderByDescending(m => m.Date)
            .Select(m => (decimal?)m.WeightKg).FirstOrDefaultAsync() ?? FallbackWeightKg;
}
