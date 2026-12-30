using System.ComponentModel.DataAnnotations;
using HealthTrack.Web.Models.Entities;

namespace HealthTrack.Web.Models.ViewModels;

public class WorkoutPlanForm : IValidatableObject
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = "";

    [Required(ErrorMessage = "Give the plan a name."), StringLength(100), Display(Name = "Plan name")]
    public string Name { get; set; } = "";

    [StringLength(500), DataType(DataType.MultilineText), Display(Name = "Notes for the client")]
    public string? Notes { get; set; }

    [DataType(DataType.Date), Display(Name = "Starts")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [DataType(DataType.Date), Display(Name = "Ends")]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(28);

    public List<PlanExerciseForm> Exercises { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (EndDate <= StartDate) yield return new ValidationResult("The end date must be after the start date.", new[] { nameof(EndDate) });
        if (Exercises.Count is 0 or > 60) yield return new ValidationResult("Add between 1 and 60 exercises.", new[] { nameof(Exercises) });
    }
}

public class PlanExerciseForm
{
    public DayOfWeek Day { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Name the exercise."), StringLength(100)]
    public string Name { get; set; } = "";

    public WorkoutCategory Category { get; set; }

    [Range(1, 20)] public int? Sets { get; set; }
    [Range(1, 200)] public int? Reps { get; set; }
    [Range(1, 300, ErrorMessage = "1 to 300 minutes.")] public int DurationMinutes { get; set; } = 15;
}

public class DietPlanForm : IValidatableObject
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = "";

    [Required(ErrorMessage = "Give the plan a name."), StringLength(100), Display(Name = "Plan name")]
    public string Name { get; set; } = "";

    [StringLength(500), DataType(DataType.MultilineText), Display(Name = "Notes for the client")]
    public string? Notes { get; set; }

    [Range(1000, 6000, ErrorMessage = "Set a target between 1000 and 6000 calories."), Display(Name = "Daily calorie target")]
    public int DailyCalorieTarget { get; set; } = 2000;

    [DataType(DataType.Date), Display(Name = "Starts")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [DataType(DataType.Date), Display(Name = "Ends")]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(28);

    public List<PlanMealForm> Meals { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (EndDate <= StartDate) yield return new ValidationResult("The end date must be after the start date.", new[] { nameof(EndDate) });
        if (Meals.Count is 0 or > 20) yield return new ValidationResult("Add between 1 and 20 meals.", new[] { nameof(Meals) });
    }
}

public class PlanMealForm
{
    public MealType MealType { get; set; }

    [DataType(DataType.Time)]
    public TimeSpan TimeOfDay { get; set; } = new(8, 0, 0);

    [Required(ErrorMessage = "Describe the meal."), StringLength(200)]
    public string Description { get; set; } = "";

    [Range(1, 3000, ErrorMessage = "1 to 3000 calories.")]
    public int Calories { get; set; } = 400;
}

public record MyPlansViewModel(WorkoutPlan? Workout, DietPlan? Diet, IReadOnlyList<WorkoutPlan> OldWorkouts, IReadOnlyList<DietPlan> OldDiets);
