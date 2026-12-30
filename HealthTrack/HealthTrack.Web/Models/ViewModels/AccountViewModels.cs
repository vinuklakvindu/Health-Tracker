using System.ComponentModel.DataAnnotations;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;

namespace HealthTrack.Web.Models.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Enter your email address."), EmailAddress]
    [Display(Name = "Email address")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Enter your password."), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Keep me signed in")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

/// <summary>Password rules live here so registration, password change and admin forms all share them.</summary>
public static class PasswordRules
{
    public const string Pattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,64}$";
    public const string Message = "Use 8 to 64 characters with an upper case letter, a lower case letter, a number and a symbol.";
}

/// <summary>Registration form for clients and trainers. The extra fields depend on the chosen role.</summary>
public class RegisterViewModel : IValidatableObject
{
    [Display(Name = "I am a")]
    public UserRole Role { get; set; } = UserRole.Client;

    [Required(ErrorMessage = "Enter your full name."), StringLength(100, MinimumLength = 3)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Enter your email address."), EmailAddress, StringLength(256)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Choose a password."), DataType(DataType.Password)]
    [RegularExpression(PasswordRules.Pattern, ErrorMessage = PasswordRules.Message)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Type the password again."), DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The two passwords don't match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";

    // Client fields
    [DataType(DataType.Date), AgeRange(16, 100)]
    [Display(Name = "Date of birth")]
    public DateTime? DateOfBirth { get; set; }

    public Gender Gender { get; set; } = Gender.PreferNotToSay;

    [Range(100, 250, ErrorMessage = "Height must be between 100 and 250 cm.")]
    [Display(Name = "Height (cm)")]
    public decimal? HeightCm { get; set; }

    [Range(30, 300, ErrorMessage = "Weight must be between 30 and 300 kg.")]
    [Display(Name = "Current weight (kg)")]
    public decimal? WeightKg { get; set; }

    [Display(Name = "Main goal")]
    public FitnessGoal Goal { get; set; } = FitnessGoal.StayHealthy;

    // Trainer fields
    [Display(Name = "Profession")]
    public ProfessionalType ProfessionalType { get; set; }

    [StringLength(120)]
    public string? Specialisation { get; set; }

    [Range(0, 60)]
    [Display(Name = "Years of experience")]
    public int? YearsOfExperience { get; set; }

    [MustBeTrue(ErrorMessage = "You need to accept the privacy notice to create an account.")]
    [Display(Name = "I have read the privacy notice and agree to HealthTrack storing my health data")]
    public bool AcceptPrivacy { get; set; }

    /// <summary>Rules that depend on more than one field.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Role == UserRole.Administrator)
            yield return new ValidationResult("Administrator accounts are created by another administrator.", new[] { nameof(Role) });

        if (Role == UserRole.Client)
        {
            if (DateOfBirth is null) yield return new ValidationResult("Enter your date of birth.", new[] { nameof(DateOfBirth) });
            if (HeightCm is null) yield return new ValidationResult("Enter your height.", new[] { nameof(HeightCm) });
            if (WeightKg is null) yield return new ValidationResult("Enter your weight.", new[] { nameof(WeightKg) });
        }

        if (Role == UserRole.Trainer && string.IsNullOrWhiteSpace(Specialisation))
            yield return new ValidationResult("Tell clients what you specialise in.", new[] { nameof(Specialisation) });
    }
}

public class ProfileViewModel
{
    public UserRole Role { get; set; }
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 3), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Range(100, 250), Display(Name = "Height (cm)")]
    public decimal? HeightCm { get; set; }

    [Range(30, 300), Display(Name = "Target weight (kg)")]
    public decimal? TargetWeightKg { get; set; }

    [Display(Name = "Main goal")]
    public FitnessGoal Goal { get; set; }

    [StringLength(1000), DataType(DataType.MultilineText)]
    [Display(Name = "Medical notes for your trainer")]
    public string? MedicalNotes { get; set; }

    [StringLength(120)]
    public string? Specialisation { get; set; }

    [StringLength(600), DataType(DataType.MultilineText), Display(Name = "About you")]
    public string? Bio { get; set; }

    [Range(0, 60), Display(Name = "Years of experience")]
    public int? YearsOfExperience { get; set; }

    [Display(Name = "Workout reminders")]
    public bool WorkoutReminders { get; set; }

    [Display(Name = "Meal reminders")]
    public bool MealReminders { get; set; }

    [Display(Name = "Appointment reminders")]
    public bool AppointmentReminders { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "New password")]
    [RegularExpression(PasswordRules.Pattern, ErrorMessage = PasswordRules.Message)]
    public string NewPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Confirm new password")]
    [Compare(nameof(NewPassword), ErrorMessage = "The two passwords don't match.")]
    public string ConfirmPassword { get; set; } = "";
}

/// <summary>Form an administrator uses to create any kind of staff account.</summary>
public class CreateStaffViewModel : IValidatableObject
{
    public UserRole Role { get; set; } = UserRole.Trainer;

    [Required, StringLength(100, MinimumLength = 3), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(256), Display(Name = "Email address")]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Temporary password")]
    [RegularExpression(PasswordRules.Pattern, ErrorMessage = PasswordRules.Message)]
    public string Password { get; set; } = "";

    [Display(Name = "Profession")]
    public ProfessionalType ProfessionalType { get; set; }

    [StringLength(120)]
    public string? Specialisation { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Role == UserRole.Client)
            yield return new ValidationResult("Clients register themselves so they can accept the privacy notice.", new[] { nameof(Role) });
        if (Role == UserRole.Trainer && string.IsNullOrWhiteSpace(Specialisation))
            yield return new ValidationResult("Enter a specialisation.", new[] { nameof(Specialisation) });
    }
}
