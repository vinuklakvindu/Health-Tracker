using System.ComponentModel.DataAnnotations;

namespace HealthTrack.Web.Models.Entities;

/// <summary>Sign-in account shared by clients, trainers and administrators.</summary>
public class AppUser
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string FullName { get; set; } = "";

    /// <summary>Stored in lower case so the unique index catches duplicates.</summary>
    [MaxLength(256)]
    public string Email { get; set; } = "";

    /// <summary>Salted PBKDF2 hash. The plain password is never stored.</summary>
    [MaxLength(256)]
    public string PasswordHash { get; set; } = "";

    public UserRole Role { get; set; }
    public AccountStatus Status { get; set; } = AccountStatus.Active;

    /// <summary>Copied into the login cookie. Changing it signs the user out everywhere.</summary>
    [MaxLength(64)]
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    public int FailedLoginCount { get; set; }
    public DateTime? LockedUntil { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? LastLoginAt { get; set; }

    /// <summary>When the user agreed to the privacy notice.</summary>
    public DateTime? PrivacyAcceptedAt { get; set; }

    public bool WorkoutReminders { get; set; } = true;
    public bool MealReminders { get; set; } = true;
    public bool AppointmentReminders { get; set; } = true;

    public ClientProfile? ClientProfile { get; set; }
    public TrainerProfile? TrainerProfile { get; set; }
    public List<Notification> Notifications { get; set; } = new();
}

/// <summary>Health details that only exist for client accounts.</summary>
public class ClientProfile
{
    [Key]
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public DateTime DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public decimal HeightCm { get; set; }
    public decimal? TargetWeightKg { get; set; }
    public FitnessGoal Goal { get; set; }

    /// <summary>Encrypted in the database (see HealthTrackDbContext).</summary>
    public string? MedicalNotes { get; set; }

    /// <summary>The trainer who looks after this client, set by an administrator.</summary>
    public int? TrainerId { get; set; }
    public TrainerProfile? Trainer { get; set; }

    public List<WorkoutPlan> WorkoutPlans { get; set; } = new();
    public List<DietPlan> DietPlans { get; set; } = new();
    public List<WorkoutLog> WorkoutLogs { get; set; } = new();
    public List<MealLog> MealLogs { get; set; } = new();
    public List<HealthMetric> HealthMetrics { get; set; } = new();
}

/// <summary>Professional details for trainers and healthcare professionals.</summary>
public class TrainerProfile
{
    [Key]
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public ProfessionalType ProfessionalType { get; set; }

    [MaxLength(120)]
    public string Specialisation { get; set; } = "";

    [MaxLength(600)]
    public string? Bio { get; set; }

    public int YearsOfExperience { get; set; }

    public List<ClientProfile> Clients { get; set; } = new();
}
