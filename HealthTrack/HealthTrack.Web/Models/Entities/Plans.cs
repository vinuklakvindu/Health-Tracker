using System.ComponentModel.DataAnnotations;

namespace HealthTrack.Web.Models.Entities;

/// <summary>A weekly workout routine written by a trainer for one client.</summary>
public class WorkoutPlan
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public ClientProfile Client { get; set; } = null!;
    public int TrainerId { get; set; }
    public TrainerProfile Trainer { get; set; } = null!;

    [MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    /// <summary>A client has at most one active workout plan. Older plans are kept as history.</summary>
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<PlanExercise> Exercises { get; set; } = new();
}

/// <summary>One line of a workout plan, for example "Monday, squat, 3 sets of 8".</summary>
public class PlanExercise
{
    public int Id { get; set; }
    public int WorkoutPlanId { get; set; }
    public WorkoutPlan WorkoutPlan { get; set; } = null!;

    public DayOfWeek Day { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = "";

    public WorkoutCategory Category { get; set; }
    public int? Sets { get; set; }
    public int? Reps { get; set; }
    public int DurationMinutes { get; set; }
}

/// <summary>A daily eating plan written by a trainer for one client.</summary>
public class DietPlan
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public ClientProfile Client { get; set; } = null!;
    public int TrainerId { get; set; }
    public TrainerProfile Trainer { get; set; } = null!;

    [MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(500)]
    public string? Notes { get; set; }

    public int DailyCalorieTarget { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<PlanMeal> Meals { get; set; } = new();
}

/// <summary>One meal of a diet plan. The time is used for meal reminders.</summary>
public class PlanMeal
{
    public int Id { get; set; }
    public int DietPlanId { get; set; }
    public DietPlan DietPlan { get; set; } = null!;

    public MealType MealType { get; set; }
    public TimeSpan TimeOfDay { get; set; }

    [MaxLength(200)]
    public string Description { get; set; } = "";

    public int Calories { get; set; }
}
