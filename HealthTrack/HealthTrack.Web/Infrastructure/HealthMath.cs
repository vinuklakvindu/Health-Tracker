using HealthTrack.Web.Models.Entities;

namespace HealthTrack.Web.Infrastructure;

/// <summary>Health formulas, kept free of database code so they are easy to check by hand.</summary>
public static class HealthMath
{
    /// <summary>BMI = weight in kilograms divided by height in metres squared.</summary>
    public static decimal Bmi(decimal weightKg, decimal heightCm)
    {
        if (heightCm <= 0) throw new ArgumentOutOfRangeException(nameof(heightCm));
        var metres = heightCm / 100m;
        return Math.Round(weightKg / (metres * metres), 1);
    }

    /// <summary>World Health Organization adult BMI groups.</summary>
    public static string BmiGroup(decimal bmi) => bmi switch
    {
        < 18.5m => "Underweight",
        < 25m => "Healthy range",
        < 30m => "Overweight",
        _ => "Obese"
    };

    /// <summary>
    /// Estimates energy used: MET x 3.5 x weight / 200 gives calories per minute.
    /// MET compares an activity with sitting still. The values are rounded averages.
    /// </summary>
    public static int EstimateCalories(WorkoutCategory category, Intensity intensity, int minutes, decimal weightKg)
    {
        var met = category switch
        {
            WorkoutCategory.Running => 9.0m,
            WorkoutCategory.IntervalTraining => 8.0m,
            WorkoutCategory.Cycling => 7.0m,
            WorkoutCategory.Swimming => 6.0m,
            WorkoutCategory.Strength => 5.0m,
            WorkoutCategory.Walking => 3.5m,
            WorkoutCategory.Yoga => 2.5m,
            _ => 4.0m
        };
        var effort = intensity switch { Intensity.Light => 0.8m, Intensity.Hard => 1.25m, _ => 1.0m };
        return (int)Math.Round(met * effort * 3.5m * weightKg / 200m * minutes);
    }
}
