using System.Data;
using HealthTrack.Web.Data;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Services;

public interface IAppointmentService
{
    Task<IReadOnlyList<Appointment>> GetForUserAsync(int userId, UserRole role);
    Task<IReadOnlyList<TrainerProfile>> GetProfessionalsAsync();
    Task<OperationResult> BookAsync(int clientId, BookAppointmentForm form);
    Task<OperationResult> ApproveAsync(int id, int professionalId);
    Task<OperationResult> RescheduleAsync(int professionalId, RescheduleForm form);
    Task<OperationResult> CompleteAsync(int id, int professionalId);
    Task<OperationResult> CancelAsync(int id, int userId, string? note);
}

/// <summary>
/// Appointment rules. Status moves from Pending to Approved to Completed,
/// and can move to Cancelled from Pending or Approved.
/// </summary>
public class AppointmentService : IAppointmentService
{
    private static readonly TimeSpan OpensAt = TimeSpan.FromHours(7);
    private static readonly TimeSpan ClosesAt = TimeSpan.FromHours(20);
    private const int MaxDaysAhead = 90;
    private const int SqlDeadlockNumber = 1205;
    private const string SlotTaken = "That time is already taken. Choose another one.";
    private static readonly int[] AllowedLengths = { 30, 45, 60 };
    private static readonly OperationResult NotFound = OperationResult.Failure("Appointment not found.");

    private readonly HealthTrackDbContext _db;
    private readonly INotificationService _notifications;

    public AppointmentService(HealthTrackDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<IReadOnlyList<Appointment>> GetForUserAsync(int userId, UserRole role)
    {
        var query = _db.Appointments.AsNoTracking().Include(a => a.Client.User).Include(a => a.Professional.User).AsQueryable();
        query = role switch
        {
            UserRole.Client => query.Where(a => a.ClientId == userId),
            UserRole.Trainer => query.Where(a => a.ProfessionalId == userId),
            _ => query
        };
        return await query.OrderBy(a => a.StartsAt).ToListAsync();
    }

    public async Task<IReadOnlyList<TrainerProfile>> GetProfessionalsAsync() =>
        await _db.TrainerProfiles.AsNoTracking().Include(t => t.User).Where(t => t.User.Status == AccountStatus.Active)
            .OrderBy(t => t.User.FullName).ToListAsync();

    public async Task<OperationResult> BookAsync(int clientId, BookAppointmentForm form)
    {
        var start = form.Date.Date + form.Time;
        if (CheckTime(start, form.DurationMinutes) is { } problem) return OperationResult.Failure(problem);
        if (!await _db.TrainerProfiles.AnyAsync(t => t.UserId == form.ProfessionalId && t.User.Status == AccountStatus.Active))
            return OperationResult.Failure("Choose who you want to see.");

        var clash = await SaveIfFreeAsync(clientId, form.ProfessionalId, start, form.DurationMinutes, null,
            () => _db.Appointments.Add(new Appointment
            {
                ClientId = clientId,
                ProfessionalId = form.ProfessionalId,
                StartsAt = start,
                EndsAt = start.AddMinutes(form.DurationMinutes),
                DurationMinutes = form.DurationMinutes,
                Mode = form.Mode,
                Reason = form.Reason.Trim()
            }));
        if (clash is not null) return OperationResult.Failure(clash);

        var clientName = await _db.Users.Where(u => u.Id == clientId).Select(u => u.FullName).SingleAsync();
        await _notifications.SendAsync(form.ProfessionalId, NotificationType.Appointment, "Appointment request",
            $"{clientName} asked for {start:ddd d MMM} at {start:HH:mm}.", "/Appointments");
        return OperationResult.Success("Request sent. You'll get a notification when it's answered.");
    }

    public async Task<OperationResult> ApproveAsync(int id, int professionalId)
    {
        var appointment = await FindForProfessionalAsync(id, professionalId);
        if (appointment is null) return NotFound;
        if (appointment.Status != AppointmentStatus.Pending) return OperationResult.Failure("Only a pending request can be approved.");
        if (appointment.StartsAt <= DateTime.Now) return OperationResult.Failure("This time has passed. Move the appointment instead.");

        appointment.Status = AppointmentStatus.Approved;
        await _db.SaveChangesAsync();
        await _notifications.SendAsync(appointment.ClientId, NotificationType.Appointment, "Appointment approved",
            $"{appointment.Professional.User.FullName} will see you on {appointment.StartsAt:ddd d MMM} at {appointment.StartsAt:HH:mm}.", "/Appointments");
        return OperationResult.Success("Appointment approved.");
    }

    public async Task<OperationResult> RescheduleAsync(int professionalId, RescheduleForm form)
    {
        var appointment = await FindForProfessionalAsync(form.Id, professionalId);
        if (appointment is null) return NotFound;
        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
            return OperationResult.Failure("A finished appointment can't be moved.");

        var start = form.Date.Date + form.Time;
        if (CheckTime(start, form.DurationMinutes) is { } problem) return OperationResult.Failure(problem);

        var clash = await SaveIfFreeAsync(appointment.ClientId, professionalId, start, form.DurationMinutes, appointment.Id, () =>
        {
            appointment.StartsAt = start;
            appointment.EndsAt = start.AddMinutes(form.DurationMinutes);
            appointment.DurationMinutes = form.DurationMinutes;
            appointment.Status = AppointmentStatus.Approved;
            appointment.ResponseNote = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim();
        });
        if (clash is not null) return OperationResult.Failure(clash);

        await _notifications.SendAsync(appointment.ClientId, NotificationType.Appointment, "Appointment moved",
            $"{appointment.Professional.User.FullName} moved it to {start:ddd d MMM} at {start:HH:mm}.", "/Appointments");
        return OperationResult.Success("Appointment updated and approved.");
    }

    public async Task<OperationResult> CompleteAsync(int id, int professionalId)
    {
        var appointment = await FindForProfessionalAsync(id, professionalId);
        if (appointment is null) return NotFound;
        if (appointment.Status != AppointmentStatus.Approved || appointment.StartsAt > DateTime.Now)
            return OperationResult.Failure("Only an approved appointment that has started can be completed.");
        appointment.Status = AppointmentStatus.Completed;
        await _db.SaveChangesAsync();
        return OperationResult.Success("Appointment marked as completed.");
    }

    /// <summary>Either side can cancel, and the other side is told.</summary>
    public async Task<OperationResult> CancelAsync(int id, int userId, string? note)
    {
        var appointment = await _db.Appointments.Include(a => a.Client.User).Include(a => a.Professional.User)
            .SingleOrDefaultAsync(a => a.Id == id && (a.ClientId == userId || a.ProfessionalId == userId));
        if (appointment is null) return NotFound;
        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
            return OperationResult.Failure("This appointment is already finished.");

        appointment.Status = AppointmentStatus.Cancelled;
        if (!string.IsNullOrWhiteSpace(note)) appointment.ResponseNote = note.Trim()[..Math.Min(note.Trim().Length, 300)];
        await _db.SaveChangesAsync();

        var cancelledByClient = appointment.ClientId == userId;
        var (receiver, sender) = cancelledByClient
            ? (appointment.ProfessionalId, appointment.Client.User.FullName)
            : (appointment.ClientId, appointment.Professional.User.FullName);
        await _notifications.SendAsync(receiver, NotificationType.Appointment, "Appointment cancelled",
            $"{sender} cancelled {appointment.StartsAt:ddd d MMM} at {appointment.StartsAt:HH:mm}.", "/Appointments");
        return OperationResult.Success("Appointment cancelled.");
    }

    private Task<Appointment?> FindForProfessionalAsync(int id, int professionalId) =>
        _db.Appointments.Include(a => a.Professional.User).SingleOrDefaultAsync(a => a.Id == id && a.ProfessionalId == professionalId);

    /// <summary>Returns a message when the time breaks a rule, otherwise null.</summary>
    private static string? CheckTime(DateTime start, int minutes)
    {
        if (!AllowedLengths.Contains(minutes)) return "Choose a length of 30, 45 or 60 minutes.";
        if (start <= DateTime.Now) return "Choose a time in the future.";
        if (start.Date > DateTime.Today.AddDays(MaxDaysAhead)) return $"Appointments can be made up to {MaxDaysAhead} days ahead.";
        if (start.TimeOfDay < OpensAt || start.TimeOfDay.Add(TimeSpan.FromMinutes(minutes)) > ClosesAt)
            return "Appointments run between 07:00 and 20:00.";
        return null;
    }

    /// <summary>
    /// Checks the slot and saves the change in one serializable transaction, so two people can't take the same slot
    /// between the check and the save. Returns a message when the slot is taken, otherwise null.
    /// </summary>
    private async Task<string?> SaveIfFreeAsync(int clientId, int professionalId, DateTime start, int minutes, int? ignoreId, Action change)
    {
        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            if (await FindClashAsync(clientId, professionalId, start, minutes, ignoreId) is { } clash) return clash;
            change();
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            return null;
        }
        catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: SqlDeadlockNumber })
        {
            // Two requests for the same slot met, and SQL Server let the other one through.
            return SlotTaken;
        }
    }

    /// <summary>Two appointments overlap when each one starts before the other ends.</summary>
    private async Task<string?> FindClashAsync(int clientId, int professionalId, DateTime start, int minutes, int? ignoreId)
    {
        var end = start.AddMinutes(minutes);
        var clash = await _db.Appointments
            .Where(a => a.Id != ignoreId
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                && a.StartsAt < end && a.EndsAt > start
                && (a.ProfessionalId == professionalId || a.ClientId == clientId))
            .Select(a => new { a.ProfessionalId }).FirstOrDefaultAsync();
        if (clash is null) return null;
        return clash.ProfessionalId == professionalId
            ? SlotTaken
            : "The client already has another appointment at that time.";
    }
}
