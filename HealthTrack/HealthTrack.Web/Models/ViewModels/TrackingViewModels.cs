using System.ComponentModel.DataAnnotations;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;

namespace HealthTrack.Web.Models.ViewModels;

public class WorkoutLogForm
{
    public int Id { get; set; }

    [DataType(DataType.Date), PastDate]
    public DateTime Date { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Say what you did, for example Morning run."), StringLength(100)]
    public string Activity { get; set; } = "";

    [Display(Name = "Type")]
    public WorkoutCategory Category { get; set; }

    [Display(Name = "Effort")]
    public Intensity Intensity { get; set; } = Intensity.Moderate;

    [Range(1, 600, ErrorMessage = "Enter between 1 and 600 minutes."), Display(Name = "Minutes")]
    public int DurationMinutes { get; set; } = 30;

    [Range(0, 5000), Display(Name = "Calories burned (leave empty to estimate)")]
    public int? CaloriesBurned { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }
}

public class MealLogForm
{
    public int Id { get; set; }

    [DataType(DataType.Date), PastDate]
    public DateTime Date { get; set; } = DateTime.Today;

    [Display(Name = "Meal")]
    public MealType MealType { get; set; }

    [Required(ErrorMessage = "Say what you ate."), StringLength(200), Display(Name = "What you ate")]
    public string Description { get; set; } = "";

    [Range(1, 5000, ErrorMessage = "Enter between 1 and 5000 calories.")]
    public int? Calories { get; set; }

    [Range(0, 500), Display(Name = "Protein (g)")]
    public int? ProteinGrams { get; set; }

    [Range(0, 500), Display(Name = "Carbs (g)")]
    public int? CarbsGrams { get; set; }

    [Range(0, 500), Display(Name = "Fat (g)")]
    public int? FatGrams { get; set; }
}

public class MeasurementForm : IValidatableObject
{
    [DataType(DataType.Date), PastDate]
    public DateTime Date { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Enter your weight."), Range(30, 300, ErrorMessage = "Weight must be between 30 and 300 kg.")]
    [Display(Name = "Weight (kg)")]
    public decimal? WeightKg { get; set; }

    [Range(30, 220), Display(Name = "Resting heart rate")]
    public int? RestingHeartRate { get; set; }

    [Range(70, 250), Display(Name = "Systolic pressure")]
    public int? SystolicPressure { get; set; }

    [Range(40, 150), Display(Name = "Diastolic pressure")]
    public int? DiastolicPressure { get; set; }

    [Range(0, 24), Display(Name = "Hours of sleep")]
    public decimal? SleepHours { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (SystolicPressure.HasValue != DiastolicPressure.HasValue)
            yield return new ValidationResult("Enter both blood pressure numbers.", new[] { nameof(DiastolicPressure) });
        else if (SystolicPressure <= DiastolicPressure)
            yield return new ValidationResult("The first blood pressure number must be higher than the second.", new[] { nameof(SystolicPressure) });
    }
}

/// <summary>A log page shows a form on one side and recent entries on the other.</summary>
public class LogPageViewModel<TForm, TEntry>
{
    public required TForm Form { get; init; }
    public required IReadOnlyList<TEntry> Entries { get; init; }
    public decimal HeightCm { get; init; }
    public decimal WeightKg { get; init; }
    public int? DailyCalorieTarget { get; init; }
}
