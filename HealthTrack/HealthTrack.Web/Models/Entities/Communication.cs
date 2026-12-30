using System.ComponentModel.DataAnnotations;

namespace HealthTrack.Web.Models.Entities;

/// <summary>A consultation between a client and a trainer or healthcare professional.</summary>
public class Appointment
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public ClientProfile Client { get; set; } = null!;
    public int ProfessionalId { get; set; }
    public TrainerProfile Professional { get; set; } = null!;

    public DateTime StartsAt { get; set; }

    /// <summary>Stored as well as the duration so overlaps can be checked in one simple query.</summary>
    public DateTime EndsAt { get; set; }
    public int DurationMinutes { get; set; }
    public AppointmentMode Mode { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    /// <summary>Encrypted in the database.</summary>
    public string Reason { get; set; } = "";

    /// <summary>Encrypted in the database.</summary>
    public string? ResponseNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>A message from a trainer to a client about their progress.</summary>
public class TrainerFeedback
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public ClientProfile Client { get; set; } = null!;
    public int TrainerId { get; set; }
    public TrainerProfile Trainer { get; set; } = null!;

    /// <summary>Encrypted in the database.</summary>
    public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>An in-app message shown in the notification centre.</summary>
public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public NotificationType Type { get; set; }

    [MaxLength(120)]
    public string Title { get; set; } = "";

    [MaxLength(400)]
    public string Message { get; set; } = "";

    [MaxLength(200)]
    public string? Link { get; set; }

    /// <summary>Set for automatic reminders. A unique index on it stops the same reminder being sent twice.</summary>
    [MaxLength(80)]
    public string? ReminderKey { get; set; }

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>A record of a security related action, shown to administrators.</summary>
public class AuditEntry
{
    public int Id { get; set; }

    /// <summary>Not a foreign key, so the history survives when an account is deleted.</summary>
    public int? UserId { get; set; }

    [MaxLength(60)]
    public string Action { get; set; } = "";

    [MaxLength(300)]
    public string Detail { get; set; } = "";

    [MaxLength(64)]
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
