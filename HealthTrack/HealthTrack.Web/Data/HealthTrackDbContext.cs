using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HealthTrack.Web.Data;

/// <summary>Entity Framework Core session for the HealthTrack database.</summary>
public class HealthTrackDbContext : DbContext
{
    private readonly IDataProtector _protector;

    public HealthTrackDbContext(DbContextOptions<HealthTrackDbContext> options, IDataProtectionProvider protection)
        : base(options)
    {
        _protector = protection.CreateProtector("HealthTrack.SensitiveText.v1");
    }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<ClientProfile> ClientProfiles => Set<ClientProfile>();
    public DbSet<TrainerProfile> TrainerProfiles => Set<TrainerProfile>();
    public DbSet<WorkoutPlan> WorkoutPlans => Set<WorkoutPlan>();
    public DbSet<PlanExercise> PlanExercises => Set<PlanExercise>();
    public DbSet<DietPlan> DietPlans => Set<DietPlan>();
    public DbSet<PlanMeal> PlanMeals => Set<PlanMeal>();
    public DbSet<WorkoutLog> WorkoutLogs => Set<WorkoutLog>();
    public DbSet<MealLog> MealLogs => Set<MealLog>();
    public DbSet<HealthMetric> HealthMetrics => Set<HealthMetric>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<TrainerFeedback> Feedback => Set<TrainerFeedback>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Enums are saved as words, so the tables can be read without a lookup list.
        builder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<decimal>().HavePrecision(6, 2);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<AppUser>().HasIndex(u => u.Email).IsUnique();

        model.Entity<ClientProfile>(e =>
        {
            e.HasOne(c => c.User).WithOne(u => u.ClientProfile)
                .HasForeignKey<ClientProfile>(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Trainer).WithMany(t => t.Clients)
                .HasForeignKey(c => c.TrainerId).OnDelete(DeleteBehavior.Restrict);
            e.Property(c => c.UserId).ValueGeneratedNever();
        });

        model.Entity<TrainerProfile>(e =>
        {
            e.HasOne(t => t.User).WithOne(u => u.TrainerProfile)
                .HasForeignKey<TrainerProfile>(t => t.UserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(t => t.UserId).ValueGeneratedNever();
        });

        // A client's own records go when the client goes. Links to trainers are restricted,
        // which also avoids SQL Server's "multiple cascade paths" error.
        model.Entity<WorkoutPlan>().HasOne(p => p.Trainer).WithMany().HasForeignKey(p => p.TrainerId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<DietPlan>().HasOne(p => p.Trainer).WithMany().HasForeignKey(p => p.TrainerId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<TrainerFeedback>().HasOne(f => f.Trainer).WithMany().HasForeignKey(f => f.TrainerId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Appointment>().HasOne(a => a.Professional).WithMany().HasForeignKey(a => a.ProfessionalId).OnDelete(DeleteBehavior.Restrict);

        model.Entity<WorkoutLog>().HasIndex(l => new { l.ClientId, l.Date });
        model.Entity<MealLog>().HasIndex(l => new { l.ClientId, l.Date });
        model.Entity<HealthMetric>().HasIndex(m => new { m.ClientId, m.Date }).IsUnique();
        model.Entity<Appointment>().HasIndex(a => new { a.ProfessionalId, a.StartsAt });
        model.Entity<Notification>().HasIndex(n => new { n.UserId, n.ReminderKey })
            .IsUnique().HasFilter("[ReminderKey] IS NOT NULL");
        model.Entity<AuditEntry>().HasIndex(a => a.CreatedAt);

        // Free text about someone's health is encrypted before it reaches the database.
        ValueConverter encrypted = new EncryptedTextConverter(_protector);
        model.Entity<ClientProfile>().Property(c => c.MedicalNotes).HasConversion(encrypted);
        model.Entity<HealthMetric>().Property(m => m.Notes).HasConversion(encrypted);
        model.Entity<Appointment>().Property(a => a.Reason).HasConversion(encrypted);
        model.Entity<Appointment>().Property(a => a.ResponseNote).HasConversion(encrypted);
        model.Entity<TrainerFeedback>().Property(f => f.Message).HasConversion(encrypted);
    }
}
