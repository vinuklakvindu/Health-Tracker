using System.Security.Claims;
using HealthTrack.Web.Data;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Services;

public interface IAccountService
{
    Task<OperationResult> RegisterAsync(RegisterViewModel form);
    Task<(AppUser? User, string? Error)> CheckLoginAsync(string email, string password);
    ClaimsPrincipal CreatePrincipal(AppUser user);
    Task<bool> IsSessionValidAsync(ClaimsPrincipal principal);
    Task<OperationResult> ChangePasswordAsync(int userId, ChangePasswordViewModel form);
    Task<OperationResult> CreateStaffAsync(CreateStaffViewModel form, int adminId);
    Task<OperationResult> SetStatusAsync(int userId, AccountStatus status, int adminId);
    Task<OperationResult> AssignTrainerAsync(int clientId, int? trainerId, int adminId);
    Task<ProfileViewModel?> GetProfileAsync(int userId);
    Task<OperationResult> UpdateProfileAsync(int userId, ProfileViewModel form);
    Task<object?> ExportClientDataAsync(int clientId);
    Task<OperationResult> DeleteClientAccountAsync(int clientId, string password);
}

/// <summary>Registration, sign-in checks and account administration.</summary>
public class AccountService : IAccountService
{
    public const string StampClaim = "HealthTrack.SecurityStamp";
    private const int MaxFailedLogins = 5;
    private static readonly TimeSpan LockoutLength = TimeSpan.FromMinutes(15);
    private const string WrongLogin = "The email address or password is not correct.";

    // Checked when an email is unknown, so both cases take about the same time
    // and nobody can use the response time to find out which emails are registered.
    private static readonly string DummyHash =
        new PasswordHasher<AppUser>().HashPassword(new AppUser(), Guid.NewGuid().ToString());

    private readonly HealthTrackDbContext _db;
    private readonly IPasswordHasher<AppUser> _hasher;
    private readonly INotificationService _notifications;
    private readonly IAuditService _audit;

    public AccountService(HealthTrackDbContext db, IPasswordHasher<AppUser> hasher,
        INotificationService notifications, IAuditService audit)
    {
        _db = db;
        _hasher = hasher;
        _notifications = notifications;
        _audit = audit;
    }

    public async Task<OperationResult> RegisterAsync(RegisterViewModel form)
    {
        var email = NormaliseEmail(form.Email);
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return OperationResult.Failure("An account with this email address already exists.");

        // The view model blocks this too. It is repeated here because this rule must never be missed.
        if (form.Role == UserRole.Administrator)
            return OperationResult.Failure("Administrator accounts can't be created here.");

        var user = new AppUser
        {
            FullName = form.FullName.Trim(),
            Email = email,
            Role = form.Role,
            PrivacyAcceptedAt = DateTime.Now
        };
        user.PasswordHash = _hasher.HashPassword(user, form.Password);

        if (form.Role == UserRole.Client)
        {
            user.ClientProfile = new ClientProfile
            {
                DateOfBirth = form.DateOfBirth!.Value,
                Gender = form.Gender,
                HeightCm = form.HeightCm!.Value,
                Goal = form.Goal,
                HealthMetrics = { new HealthMetric { Date = DateTime.Today, WeightKg = form.WeightKg!.Value } }
            };
        }
        else
        {
            user.Status = AccountStatus.PendingApproval;
            user.TrainerProfile = new TrainerProfile
            {
                ProfessionalType = form.ProfessionalType,
                Specialisation = form.Specialisation!.Trim(),
                YearsOfExperience = form.YearsOfExperience ?? 0
            };
        }

        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two people can pass the check above at the same moment. The unique index decides.
            return OperationResult.Failure("An account with this email address already exists.");
        }

        await _audit.RecordAsync(user.Id, "Registered", $"{user.Email} registered as {user.Role}.");

        if (form.Role == UserRole.Client)
            return OperationResult.Success("Your account is ready. Sign in to start tracking.");

        await _notifications.NotifyAdministratorsAsync("Trainer waiting for approval",
            $"{user.FullName} registered as a {form.ProfessionalType.ToLabel().ToLower()}.", "/Admin/Users?role=Trainer");
        return OperationResult.Success("Thanks for registering. An administrator has to approve your account before you can sign in.");
    }

    public async Task<(AppUser? User, string? Error)> CheckLoginAsync(string email, string password)
    {
        email = NormaliseEmail(email);
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Email == email);
        if (user is null)
        {
            _hasher.VerifyHashedPassword(new AppUser(), DummyHash, password);
            await _audit.RecordAsync(null, "Failed sign-in", $"Unknown email {email}.");
            return (null, WrongLogin);
        }

        if (user.LockedUntil > DateTime.Now)
            return (null, "Too many wrong attempts. Try again in 15 minutes.");

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedLogins)
            {
                user.LockedUntil = DateTime.Now.Add(LockoutLength);
                user.FailedLoginCount = 0;
            }
            await _audit.RecordAsync(user.Id, "Failed sign-in", $"Wrong password for {email}.");
            return (null, WrongLogin);
        }

        // The status is only revealed to someone who knows the password.
        if (user.Status == AccountStatus.PendingApproval)
            return (null, "An administrator still has to approve this account.");
        if (user.Status == AccountStatus.Suspended)
            return (null, "This account is suspended. Contact an administrator.");

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = _hasher.HashPassword(user, password);

        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        user.LastLoginAt = DateTime.Now;
        await _audit.RecordAsync(user.Id, "Signed in", $"{user.Email} signed in.");
        return (user, null);
    }

    public ClaimsPrincipal CreatePrincipal(AppUser user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(StampClaim, user.SecurityStamp)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    /// <summary>Runs on every request, so a suspended user loses access straight away.</summary>
    public async Task<bool> IsSessionValidAsync(ClaimsPrincipal principal)
    {
        if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return false;
        var stamp = principal.FindFirstValue(StampClaim);
        return await _db.Users.AnyAsync(u => u.Id == id && u.Status == AccountStatus.Active && u.SecurityStamp == stamp);
    }

    public async Task<OperationResult> ChangePasswordAsync(int userId, ChangePasswordViewModel form)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user is null) return OperationResult.Failure("Account not found.");
        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, form.CurrentPassword) == PasswordVerificationResult.Failed)
            return OperationResult.Failure("The current password is not correct.");

        user.PasswordHash = _hasher.HashPassword(user, form.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        await _audit.RecordAsync(userId, "Password changed", $"{user.Email} changed their password.");
        return OperationResult.Success("Password changed. Sign in with the new one.");
    }

    public async Task<OperationResult> CreateStaffAsync(CreateStaffViewModel form, int adminId)
    {
        if (form.Role == UserRole.Client) return OperationResult.Failure("Clients register themselves.");
        var email = NormaliseEmail(form.Email);
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return OperationResult.Failure("An account with this email address already exists.");

        var user = new AppUser { FullName = form.FullName.Trim(), Email = email, Role = form.Role };
        user.PasswordHash = _hasher.HashPassword(user, form.Password);
        if (form.Role == UserRole.Trainer)
            user.TrainerProfile = new TrainerProfile
            {
                ProfessionalType = form.ProfessionalType,
                Specialisation = form.Specialisation!.Trim()
            };

        _db.Users.Add(user);
        try
        {
            await _audit.RecordAsync(adminId, "Account created", $"Created {form.Role} account {email}.");
        }
        catch (DbUpdateException)
        {
            return OperationResult.Failure("An account with this email address already exists.");
        }
        return OperationResult.Success($"Account created for {user.FullName}.");
    }

    public async Task<OperationResult> SetStatusAsync(int userId, AccountStatus status, int adminId)
    {
        if (userId == adminId) return OperationResult.Failure("You can't change the status of your own account.");
        var user = await _db.Users.FindAsync(userId);
        if (user is null) return OperationResult.Failure("Account not found.");

        user.Status = status;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        await _audit.RecordAsync(adminId, "Account status", $"{user.Email} is now {status.ToLabel().ToLower()}.");
        if (status == AccountStatus.Active)
            await _notifications.SendAsync(userId, NotificationType.Account, "Your account is active", "An administrator activated your account.", null);
        return OperationResult.Success($"{user.FullName} is now {status.ToLabel().ToLower()}.");
    }

    public async Task<OperationResult> AssignTrainerAsync(int clientId, int? trainerId, int adminId)
    {
        var client = await _db.ClientProfiles.Include(c => c.User).SingleOrDefaultAsync(c => c.UserId == clientId);
        if (client is null) return OperationResult.Failure("Client not found.");

        TrainerProfile? trainer = null;
        if (trainerId is not null)
        {
            trainer = await _db.TrainerProfiles.Include(t => t.User)
                .SingleOrDefaultAsync(t => t.UserId == trainerId && t.User.Status == AccountStatus.Active);
            if (trainer is null) return OperationResult.Failure("Choose an active trainer.");
        }
        if (client.TrainerId == trainerId) return OperationResult.Success("Nothing changed.");

        client.TrainerId = trainerId;
        await _audit.RecordAsync(adminId, "Trainer assigned", $"{client.User.Email} assigned to {trainer?.User.Email ?? "nobody"}.");

        if (trainer is null) return OperationResult.Success($"{client.User.FullName} has no trainer now.");
        await _notifications.SendAsync(clientId, NotificationType.Account, "You have a trainer", $"{trainer.User.FullName} is now your trainer.", "/Client/Dashboard");
        await _notifications.SendAsync(trainer.UserId, NotificationType.Account, "New client", $"{client.User.FullName} was assigned to you.", $"/Trainer/Client/{clientId}");
        return OperationResult.Success($"{client.User.FullName} is now with {trainer.User.FullName}.");
    }

    public async Task<ProfileViewModel?> GetProfileAsync(int userId)
    {
        var user = await _db.Users.AsNoTracking().Include(u => u.ClientProfile).Include(u => u.TrainerProfile)
            .SingleOrDefaultAsync(u => u.Id == userId);
        return user is null ? null : new ProfileViewModel
        {
            Role = user.Role,
            Email = user.Email,
            FullName = user.FullName,
            HeightCm = user.ClientProfile?.HeightCm,
            TargetWeightKg = user.ClientProfile?.TargetWeightKg,
            Goal = user.ClientProfile?.Goal ?? FitnessGoal.StayHealthy,
            MedicalNotes = user.ClientProfile?.MedicalNotes,
            Specialisation = user.TrainerProfile?.Specialisation,
            Bio = user.TrainerProfile?.Bio,
            YearsOfExperience = user.TrainerProfile?.YearsOfExperience,
            WorkoutReminders = user.WorkoutReminders,
            MealReminders = user.MealReminders,
            AppointmentReminders = user.AppointmentReminders
        };
    }

    public async Task<OperationResult> UpdateProfileAsync(int userId, ProfileViewModel form)
    {
        var user = await _db.Users.Include(u => u.ClientProfile).Include(u => u.TrainerProfile)
            .SingleOrDefaultAsync(u => u.Id == userId);
        if (user is null) return OperationResult.Failure("Account not found.");

        user.FullName = form.FullName.Trim();
        user.WorkoutReminders = form.WorkoutReminders;
        user.MealReminders = form.MealReminders;
        user.AppointmentReminders = form.AppointmentReminders;

        if (user.ClientProfile is { } client)
        {
            client.HeightCm = form.HeightCm ?? client.HeightCm;
            client.TargetWeightKg = form.TargetWeightKg;
            client.Goal = form.Goal;
            client.MedicalNotes = string.IsNullOrWhiteSpace(form.MedicalNotes) ? null : form.MedicalNotes.Trim();
        }
        if (user.TrainerProfile is { } trainer)
        {
            trainer.Specialisation = form.Specialisation?.Trim() ?? trainer.Specialisation;
            trainer.Bio = form.Bio?.Trim();
            trainer.YearsOfExperience = form.YearsOfExperience ?? trainer.YearsOfExperience;
        }

        await _db.SaveChangesAsync();
        return OperationResult.Success("Changes saved.");
    }

    /// <summary>A client's details, logs, plans, appointments and feedback, for the "Download my data" button.</summary>
    public async Task<object?> ExportClientDataAsync(int clientId)
    {
        var client = await _db.ClientProfiles.AsNoTracking().Include(c => c.User).SingleOrDefaultAsync(c => c.UserId == clientId);
        if (client is null) return null;

        await _audit.RecordAsync(clientId, "Data export", $"{client.User.Email} downloaded their data.");
        return new
        {
            Account = new { client.User.FullName, client.User.Email, client.User.CreatedAt, client.User.PrivacyAcceptedAt },
            Profile = new { client.DateOfBirth, client.Gender, client.HeightCm, client.TargetWeightKg, client.Goal, client.MedicalNotes },
            Measurements = await _db.HealthMetrics.Where(m => m.ClientId == clientId).OrderBy(m => m.Date)
                .Select(m => new { m.Date, m.WeightKg, m.RestingHeartRate, m.SystolicPressure, m.DiastolicPressure, m.SleepHours, m.Notes }).ToListAsync(),
            Workouts = await _db.WorkoutLogs.Where(l => l.ClientId == clientId).OrderBy(l => l.Date)
                .Select(l => new { l.Date, l.Activity, l.Category, l.Intensity, l.DurationMinutes, l.CaloriesBurned, l.Notes }).ToListAsync(),
            Meals = await _db.MealLogs.Where(l => l.ClientId == clientId).OrderBy(l => l.Date)
                .Select(l => new { l.Date, l.MealType, l.Description, l.Calories, l.ProteinGrams, l.CarbsGrams, l.FatGrams }).ToListAsync(),
            WorkoutPlans = await _db.WorkoutPlans.Where(p => p.ClientId == clientId)
                .Select(p => new { p.Name, p.StartDate, p.EndDate, Exercises = p.Exercises.Select(x => new { x.Day, x.Name, x.Sets, x.Reps, x.DurationMinutes }) }).ToListAsync(),
            DietPlans = await _db.DietPlans.Where(p => p.ClientId == clientId)
                .Select(p => new { p.Name, p.DailyCalorieTarget, Meals = p.Meals.Select(x => new { x.MealType, x.Description, x.Calories }) }).ToListAsync(),
            Appointments = await _db.Appointments.Where(a => a.ClientId == clientId)
                .Select(a => new { a.StartsAt, a.DurationMinutes, a.Mode, a.Status, a.Reason, a.ResponseNote }).ToListAsync(),
            Feedback = await _db.Feedback.Where(f => f.ClientId == clientId).Select(f => new { f.CreatedAt, f.Message }).ToListAsync()
        };
    }

    public async Task<OperationResult> DeleteClientAccountAsync(int clientId, string password)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == clientId && u.Role == UserRole.Client);
        if (user is null) return OperationResult.Failure("Account not found.");
        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, password ?? "") == PasswordVerificationResult.Failed)
            return OperationResult.Failure("The password is not correct, so nothing was deleted.");

        // Cascade rules in the database remove the profile, logs, plans, appointments and notifications.
        _db.Users.Remove(user);
        await _audit.RecordAsync(null, "Account deleted", $"Client account {clientId} was deleted by its owner.");
        return OperationResult.Success("Your account and health data were deleted.");
    }

    private static string NormaliseEmail(string email) => email.Trim().ToLowerInvariant();
}
