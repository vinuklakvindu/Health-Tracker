using System.ComponentModel.DataAnnotations;

namespace HealthTrack.Web.Models.Entities;

/// <summary>A workout the client has actually done.</summary>
public class WorkoutLog
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public ClientProfile Client { get; set; } = null!;

    public DateTime Date { get; set; }

    [MaxLength(100)]
    public string Activity { get; set; } = "";

    public WorkoutCategory Category { get; set; }
    public Intensity Intensity { get; set; }
    public int DurationMinutes { get; set; }
    public int CaloriesBurned { get; set; }

    [MaxLength(300)]
    public string? Notes { get; set; }
}

/// <summary>A meal the client has eaten.</summary>
public class MealLog
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public ClientProfile Client { get; set; } = null!;

    public DateTime Date { get; set; }
    public MealType MealType { get; set; }

    [MaxLength(200)]
    public string Description { get; set; } = "";

    public int Calories { get; set; }
    public int? ProteinGrams { get; set; }
    public int? CarbsGrams { get; set; }
    public int? FatGrams { get; set; }
}

/// <summary>A set of body measurements taken on one day. BMI is calculated, not stored.</summary>
public class HealthMetric
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public ClientProfile Client { get; set; } = null!;

    public DateTime Date { get; set; }
    public decimal WeightKg { get; set; }
    public int? RestingHeartRate { get; set; }
    public int? SystolicPressure { get; set; }
    public int? DiastolicPressure { get; set; }
    public decimal? SleepHours { get; set; }

    /// <summary>Encrypted in the database.</summary>
    public string? Notes { get; set; }
}
