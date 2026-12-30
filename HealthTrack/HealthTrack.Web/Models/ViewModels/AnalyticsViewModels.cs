using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;

namespace HealthTrack.Web.Models.ViewModels;

/// <summary>One day in the week strip.</summary>
public record DayActivity(DateTime Date, bool WorkoutPlanned, bool WorkoutLogged, bool MealsLogged, bool Measured);

/// <summary>One named value on a chart.</summary>
public record ChartPoint(string Label, decimal Value);

/// <summary>Everything the progress page and the client report need.</summary>
public class ProgressViewModel
{
    public required ClientProfile Client { get; init; }
    public required int Weeks { get; init; }
    public required IReadOnlyList<HealthMetric> Metrics { get; init; }
    public required IReadOnlyList<ChartPoint> Weight { get; init; }
    public required IReadOnlyList<ChartPoint> Bmi { get; init; }
    public required IReadOnlyList<ChartPoint> CaloriesBurnedPerWeek { get; init; }
    public required IReadOnlyList<ChartPoint> CaloriesEatenPerDay { get; init; }
    public required IReadOnlyList<ChartPoint> HeartRate { get; init; }
    public required int WorkoutCount { get; init; }
    public required int TotalMinutes { get; init; }
    public required int TotalCaloriesBurned { get; init; }
    public required int? PlanAdherencePercent { get; init; }
    public int? CalorieTarget { get; init; }

    public decimal? CurrentWeight => Metrics.LastOrDefault()?.WeightKg;
    public decimal? WeightChange => Metrics.Count < 2 ? null : Metrics[^1].WeightKg - Metrics[0].WeightKg;
    public decimal? CurrentBmi => CurrentWeight is { } weight ? HealthMath.Bmi(weight, Client.HeightCm) : null;
}

public class ClientDashboardViewModel
{
    public required ClientProfile Client { get; init; }
    public required IReadOnlyList<DayActivity> Week { get; init; }
    public required ProgressViewModel Progress { get; init; }
    public WorkoutPlan? WorkoutPlan { get; init; }
    public DietPlan? DietPlan { get; init; }
    public required IReadOnlyList<PlanExercise> TodaysExercises { get; init; }
    public required IReadOnlyList<MealLog> MealsToday { get; init; }
    public int CaloriesEatenToday => MealsToday.Sum(m => m.Calories);
    public required IReadOnlyList<Appointment> Appointments { get; init; }
    public required IReadOnlyList<TrainerFeedback> Feedback { get; init; }
}

/// <summary>One line in the trainer's client list.</summary>
public record ClientSummary(
    int ClientId, string Name, FitnessGoal Goal, string? TrainerName, decimal? CurrentWeight, decimal? WeightChange, decimal? Bmi,
    int WorkoutsLast7Days, int? AdherencePercent, DateTime? LastActivity, bool HasWorkoutPlan, bool HasDietPlan)
{
    /// <summary>True when the client has gone quiet for a week and may need a message.</summary>
    public bool NeedsAttention => LastActivity is null || LastActivity < DateTime.Today.AddDays(-7);
}

public class TrainerDashboardViewModel
{
    public required TrainerProfile Trainer { get; init; }
    public required IReadOnlyList<ClientSummary> Clients { get; init; }
    public required IReadOnlyList<Appointment> PendingAppointments { get; init; }
    public required IReadOnlyList<Appointment> UpcomingAppointments { get; init; }
}

public class ClientDetailsViewModel
{
    public required ProgressViewModel Progress { get; init; }
    public required IReadOnlyList<DayActivity> Week { get; init; }
    public WorkoutPlan? WorkoutPlan { get; init; }
    public DietPlan? DietPlan { get; init; }
    public required IReadOnlyList<WorkoutLog> RecentWorkouts { get; init; }
    public required IReadOnlyList<MealLog> RecentMeals { get; init; }
    public required IReadOnlyList<TrainerFeedback> Feedback { get; init; }
    public bool CanEdit { get; init; }
}

public record TrainerLoad(int TrainerId, string Name, ProfessionalType Type, int ClientCount);

public class AdminDashboardViewModel
{
    public required int ClientCount { get; init; }
    public required int TrainerCount { get; init; }
    public required int ActiveLast7Days { get; init; }
    public required int AppointmentsThisWeek { get; init; }
    public required IReadOnlyList<AppUser> PendingTrainers { get; init; }
    public required int UnassignedClients { get; init; }
    public required IReadOnlyList<TrainerLoad> TrainerLoads { get; init; }
    public required IReadOnlyList<ChartPoint> LogsPerWeek { get; init; }
    public required IReadOnlyList<ChartPoint> LoginsPerDay { get; init; }
    public required IReadOnlyList<AuditEntry> RecentActivity { get; init; }
}

public record RoutineUsage(string Activity, WorkoutCategory Category, int TimesLogged, int Clients, int AverageMinutes);

public record EngagementWeek(DateTime WeekStart, int ActiveClients, int Workouts, int Meals, int Measurements);

public class ReportViewModel
{
    public required int Weeks { get; init; }
    public required IReadOnlyList<ClientSummary> Clients { get; init; }
    public required IReadOnlyList<RoutineUsage> Routines { get; init; }
    public required IReadOnlyList<EngagementWeek> Engagement { get; init; }
}

public class AssignmentsViewModel
{
    public required IReadOnlyList<ClientProfile> Clients { get; init; }
    public required IReadOnlyList<TrainerProfile> Trainers { get; init; }
}

public class UsersViewModel
{
    public required IReadOnlyList<AppUser> Users { get; init; }
    public string? Search { get; init; }
    public UserRole? Role { get; init; }
}
