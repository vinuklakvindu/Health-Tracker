using System.ComponentModel.DataAnnotations;

namespace HealthTrack.Web.Infrastructure;

/// <summary>The date must be today or earlier, and not unreasonably old.</summary>
public class PastDateAttribute : ValidationAttribute
{
    public int MaxYearsBack { get; set; } = 1;

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is not DateTime date) return ValidationResult.Success;
        if (date.Date > DateTime.Today) return new ValidationResult("The date can't be in the future.");
        if (date.Date < DateTime.Today.AddYears(-MaxYearsBack))
            return new ValidationResult($"The date can't be more than {MaxYearsBack} year(s) ago.");
        return ValidationResult.Success;
    }
}

/// <summary>Checks that a date of birth gives an age inside the allowed range.</summary>
public class AgeRangeAttribute : ValidationAttribute
{
    private readonly int _minimum;
    private readonly int _maximum;

    public AgeRangeAttribute(int minimum, int maximum)
    {
        _minimum = minimum;
        _maximum = maximum;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is not DateTime birth) return ValidationResult.Success;
        var age = DateTime.Today.Year - birth.Year;
        if (birth.Date > DateTime.Today.AddYears(-age)) age--;
        return age >= _minimum && age <= _maximum
            ? ValidationResult.Success
            : new ValidationResult($"Age must be between {_minimum} and {_maximum}.");
    }
}

/// <summary>A tick box that has to be ticked.</summary>
public class MustBeTrueAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is true;
}
