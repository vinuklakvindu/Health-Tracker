using HealthTrack.Web.Data;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Services;

public interface IAnalyticsService
{
    Task<IReadOnlyList<DayActivity>> GetWeekAsync(int clientId, DateTime anyDay);
    Task<ProgressViewModel?> GetProgressAsync(int clientId, int weeks);
    Task<IReadOnlyList<ClientSummary>> GetClientSummariesAsync(int? trainerId, int weeks);
    Task<ReportViewModel> GetReportAsync(int? trainerId, int weeks);
    Task<AdminDashboardViewModel> GetAdminDashboardAsync();
}

/// <summary>Turns raw logs into the numbers shown on dashboards, charts and reports.</summary>
public class AnalyticsService : IAnalyticsService
{
    private readonly HealthTrackDbContext _db;

    public AnalyticsService(HealthTrackDbContext db) => _db = db;

    /// <summary>What was planned and logged on each day, Monday to Sunday.</summary>
    public async Task<IReadOnlyList<DayActivity>> GetWeekAsync(int clientId, DateTime anyDay)
    {
        var monday = anyDay.StartOfWeek();
        var nextMonday = monday.AddDays(7);

        var workouts = await _db.WorkoutLogs.Where(l => l.ClientId == clientId && l.Date >= monday && l.Date < nextMonday).Select(l => l.Date).Distinct().ToListAsync();
        var meals = await _db.MealLogs.Where(l => l.ClientId == clientId && l.Date >= monday && l.Date < nextMonday).Select(l => l.Date).Distinct().ToListAsync();
        var measured = await _db.HealthMetrics.Where(m => m.ClientId == clientId && m.Date >= monday && m.Date < nextMonday).Select(m => m.Date).ToListAsync();
        var plan = await GetPlanDaysAsync(clientId);

        return Enumerable.Range(0, 7).Select(i => monday.AddDays(i))
            .Select(day => new DayActivity(day,
                plan is not null && day >= plan.Start && day <= plan.End && plan.Days.Contains(day.DayOfWeek),
                workouts.Contains(day), meals.Contains(day), measured.Contains(day)))
            .ToList();
    }

    public async Task<ProgressViewModel?> GetProgressAsync(int clientId, int weeks)
    {
        var client = await _db.ClientProfiles.AsNoTracking().Include(c => c.User).Include(c => c.Trainer!.User)
            .SingleOrDefaultAsync(c => c.UserId == clientId);
        if (client is null) return null;

        var firstWeek = FirstWeek(weeks);
        var metrics = await _db.HealthMetrics.AsNoTracking().Where(m => m.ClientId == clientId && m.Date >= firstWeek).OrderBy(m => m.Date).ToListAsync();
        var workouts = await _db.WorkoutLogs.AsNoTracking().Where(l => l.ClientId == clientId && l.Date >= firstWeek).ToListAsync();
        var recentDates = await _db.WorkoutLogs.Where(l => l.ClientId == clientId && l.Date >= AdherenceStart).Select(l => l.Date).ToListAsync();
        var twoWeeksAgo = DateTime.Today.AddDays(-13);
        var meals = await _db.MealLogs.Where(l => l.ClientId == clientId && l.Date >= twoWeeksAgo)
            .GroupBy(l => l.Date).Select(g => new { Date = g.Key, Calories = g.Sum(l => l.Calories) }).ToDictionaryAsync(x => x.Date, x => x.Calories);
        var calorieTarget = await _db.DietPlans.Where(p => p.ClientId == clientId && p.IsActive).Select(p => (int?)p.DailyCalorieTarget).FirstOrDefaultAsync();

        return new ProgressViewModel
        {
            Client = client,
            Weeks = weeks,
            Metrics = metrics,
            Weight = metrics.Select(m => new ChartPoint(Label(m.Date), m.WeightKg)).ToList(),
            Bmi = metrics.Select(m => new ChartPoint(Label(m.Date), HealthMath.Bmi(m.WeightKg, client.HeightCm))).ToList(),
            HeartRate = metrics.Where(m => m.RestingHeartRate is not null).Select(m => new ChartPoint(Label(m.Date), m.RestingHeartRate!.Value)).ToList(),
            CaloriesBurnedPerWeek = Enumerable.Range(0, weeks).Select(i => firstWeek.AddDays(7 * i))
                .Select(week => new ChartPoint(Label(week), workouts.Where(l => l.Date.StartOfWeek() == week).Sum(l => l.CaloriesBurned))).ToList(),
            CaloriesEatenPerDay = Enumerable.Range(0, 14).Select(i => twoWeeksAgo.AddDays(i))
                .Select(day => new ChartPoint(Label(day), meals.GetValueOrDefault(day))).ToList(),
            WorkoutCount = workouts.Count,
            TotalMinutes = workouts.Sum(l => l.DurationMinutes),
            TotalCaloriesBurned = workouts.Sum(l => l.CaloriesBurned),
            PlanAdherencePercent = Adherence(await GetPlanDaysAsync(clientId), recentDates),
            CalorieTarget = calorieTarget
        };
    }

    /// <summary>One line per client. Pass a trainer id to see only that trainer's clients.</summary>
    public async Task<IReadOnlyList<ClientSummary>> GetClientSummariesAsync(int? trainerId, int weeks)
    {
        var firstWeek = FirstWeek(weeks);
        // Four weeks start on a Monday, which can be later than the first day the "plan followed" figure looks at.
        var firstWorkout = firstWeek < AdherenceStart ? firstWeek : AdherenceStart;
        var clients = await _db.ClientProfiles.AsNoTracking().AsSplitQuery()
            .Include(c => c.User).Include(c => c.Trainer!.User)
            .Include(c => c.HealthMetrics.Where(m => m.Date >= firstWeek))
            .Include(c => c.WorkoutLogs.Where(l => l.Date >= firstWorkout))
            .Include(c => c.WorkoutPlans.Where(p => p.IsActive)).ThenInclude(p => p.Exercises)
            .Include(c => c.DietPlans.Where(p => p.IsActive))
            .Where(c => trainerId == null || c.TrainerId == trainerId)
            .Where(c => c.User.Status == AccountStatus.Active)
            .OrderBy(c => c.User.FullName).ToListAsync();
        var lastMeals = await _db.MealLogs.GroupBy(l => l.ClientId).Select(g => new { g.Key, Last = g.Max(l => l.Date) }).ToDictionaryAsync(x => x.Key, x => x.Last);

        return clients.Select(c =>
        {
            var metrics = c.HealthMetrics.OrderBy(m => m.Date).ToList();
            var plan = c.WorkoutPlans.FirstOrDefault();
            var planDays = plan is null ? null : new PlanDays(plan.StartDate, plan.EndDate, plan.Exercises.Select(x => x.Day).ToHashSet());
            var activity = c.WorkoutLogs.Select(l => l.Date).Concat(metrics.Select(m => m.Date)).ToList();
            if (lastMeals.TryGetValue(c.UserId, out var meal)) activity.Add(meal);
            var weight = metrics.LastOrDefault()?.WeightKg;

            return new ClientSummary(
                c.UserId, c.User.FullName, c.Goal, c.Trainer?.User.FullName,
                weight,
                metrics.Count < 2 ? null : metrics[^1].WeightKg - metrics[0].WeightKg,
                weight is null ? null : HealthMath.Bmi(weight.Value, c.HeightCm),
                c.WorkoutLogs.Count(l => l.Date > DateTime.Today.AddDays(-7)),
                Adherence(planDays, c.WorkoutLogs.Select(l => l.Date)),
                activity.Count == 0 ? null : activity.Max(),
                plan is not null, c.DietPlans.Count > 0);
        }).ToList();
    }

    public async Task<ReportViewModel> GetReportAsync(int? trainerId, int weeks)
    {
        var firstWeek = FirstWeek(weeks);
        var workouts = await _db.WorkoutLogs.AsNoTracking()
            .Where(l => l.Date >= firstWeek && (trainerId == null || l.Client.TrainerId == trainerId)).ToListAsync();
        var meals = await _db.MealLogs.Where(l => l.Date >= firstWeek && (trainerId == null || l.Client.TrainerId == trainerId))
            .Select(l => new { l.ClientId, l.Date }).ToListAsync();
        var metrics = await _db.HealthMetrics.Where(l => l.Date >= firstWeek && (trainerId == null || l.Client.TrainerId == trainerId))
            .Select(l => new { l.ClientId, l.Date }).ToListAsync();

        var routines = workouts.GroupBy(l => new { Activity = l.Activity.ToLowerInvariant(), l.Category })
            .Select(g => new RoutineUsage(g.First().Activity, g.Key.Category, g.Count(),
                g.Select(l => l.ClientId).Distinct().Count(), (int)Math.Round(g.Average(l => l.DurationMinutes))))
            .OrderByDescending(r => r.TimesLogged).ThenBy(r => r.Activity).Take(10).ToList();

        var engagement = Enumerable.Range(0, weeks).Select(i => firstWeek.AddDays(7 * i)).Select(week =>
        {
            var weekWorkouts = workouts.Where(l => l.Date.StartOfWeek() == week).ToList();
            var weekMeals = meals.Where(l => l.Date.StartOfWeek() == week).ToList();
            var weekMetrics = metrics.Where(l => l.Date.StartOfWeek() == week).ToList();
            var active = weekWorkouts.Select(l => l.ClientId).Concat(weekMeals.Select(l => l.ClientId)).Concat(weekMetrics.Select(l => l.ClientId)).Distinct().Count();
            return new EngagementWeek(week, active, weekWorkouts.Count, weekMeals.Count, weekMetrics.Count);
        }).ToList();

        return new ReportViewModel
        {
            Weeks = weeks,
            Clients = await GetClientSummariesAsync(trainerId, weeks),
            Routines = routines,
            Engagement = engagement
        };
    }

    public async Task<AdminDashboardViewModel> GetAdminDashboardAsync()
    {
        var weekAgo = DateTime.Now.AddDays(-7);
        var monday = DateTime.Today.StartOfWeek();
        var nextMonday = monday.AddDays(7);
        var firstLoginDay = DateTime.Today.AddDays(-13);

        var logins = await _db.AuditEntries.Where(a => a.Action == "Signed in" && a.CreatedAt >= firstLoginDay).Select(a => a.CreatedAt).ToListAsync();
        var trainers = await _db.TrainerProfiles.Where(t => t.User.Status == AccountStatus.Active)
            .Select(t => new TrainerLoad(t.UserId, t.User.FullName, t.ProfessionalType, t.Clients.Count)).ToListAsync();
        var report = await GetReportAsync(null, 8);

        return new AdminDashboardViewModel
        {
            ClientCount = await _db.Users.CountAsync(u => u.Role == UserRole.Client),
            TrainerCount = trainers.Count,
            ActiveLast7Days = await _db.Users.CountAsync(u => u.LastLoginAt >= weekAgo),
            AppointmentsThisWeek = await _db.Appointments.CountAsync(a => a.StartsAt >= monday && a.StartsAt < nextMonday && a.Status != AppointmentStatus.Cancelled),
            PendingTrainers = await _db.Users.AsNoTracking().Include(u => u.TrainerProfile).Where(u => u.Status == AccountStatus.PendingApproval).OrderBy(u => u.CreatedAt).ToListAsync(),
            UnassignedClients = await _db.ClientProfiles.CountAsync(c => c.TrainerId == null),
            TrainerLoads = trainers.OrderByDescending(t => t.ClientCount).ToList(),
            LogsPerWeek = report.Engagement.Select(e => new ChartPoint(Label(e.WeekStart), e.Workouts + e.Meals + e.Measurements)).ToList(),
            LoginsPerDay = Enumerable.Range(0, 14).Select(i => firstLoginDay.AddDays(i))
                .Select(day => new ChartPoint(Label(day), logins.Count(l => l.Date == day))).ToList(),
            RecentActivity = await _db.AuditEntries.AsNoTracking().OrderByDescending(a => a.CreatedAt).Take(8).ToListAsync()
        };
    }

    /// <summary>Training days of the active plan.</summary>
    private sealed record PlanDays(DateTime Start, DateTime End, HashSet<DayOfWeek> Days);

    private async Task<PlanDays?> GetPlanDaysAsync(int clientId)
    {
        var plan = await _db.WorkoutPlans.AsNoTracking().Include(p => p.Exercises)
            .Where(p => p.ClientId == clientId && p.IsActive).OrderByDescending(p => p.CreatedAt).FirstOrDefaultAsync();
        return plan is null ? null : new PlanDays(plan.StartDate, plan.EndDate, plan.Exercises.Select(x => x.Day).ToHashSet());
    }

    /// <summary>
    /// Share of planned training days in the last four weeks that have a workout logged.
    /// Today only counts once it is done, so the figure doesn't drop every morning.
    /// </summary>
    private static int? Adherence(PlanDays? plan, IEnumerable<DateTime> workoutDates)
    {
        if (plan is null) return null;
        var done = workoutDates.ToHashSet();
        var from = plan.Start > AdherenceStart ? plan.Start : AdherenceStart;
        var planned = new List<DateTime>();
        for (var day = from; day <= DateTime.Today && day <= plan.End; day = day.AddDays(1))
            if (plan.Days.Contains(day.DayOfWeek) && (day < DateTime.Today || done.Contains(day))) planned.Add(day);
        return planned.Count == 0 ? null : (int)Math.Round(100.0 * planned.Count(done.Contains) / planned.Count);
    }

    private static DateTime AdherenceStart => DateTime.Today.AddDays(-28);
    private static DateTime FirstWeek(int weeks) => DateTime.Today.StartOfWeek().AddDays(-7 * (weeks - 1));
    private static string Label(DateTime date) => date.ToString("d MMM");
}
