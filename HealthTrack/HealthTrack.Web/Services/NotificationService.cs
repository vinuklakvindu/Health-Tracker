using HealthTrack.Web.Data;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Services;

public interface INotificationService
{
    Task SendAsync(int userId, NotificationType type, string title, string message, string? link);
    Task NotifyAdministratorsAsync(string title, string message, string? link);
    Task<int> CountUnreadAsync(int userId);
    Task<IReadOnlyList<Notification>> GetRecentAsync(int userId, int count);
    Task<string?> OpenAsync(int id, int userId);
    Task MarkAllReadAsync(int userId);
    Task DeleteReadAsync(int userId);
    Task<int> CreateDueRemindersAsync(DateTime now, int? onlyUserId = null);
}

/// <summary>Stores in-app notifications and works out which reminders are due.</summary>
public class NotificationService : INotificationService
{
    /// <summary>Workout reminders start in the morning, not at midnight.</summary>
    private const int WorkoutReminderHour = 7;
    private static readonly TimeSpan MealLeadTime = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan MealCutOff = TimeSpan.FromHours(2);

    private readonly HealthTrackDbContext _db;

    public NotificationService(HealthTrackDbContext db) => _db = db;

    public async Task SendAsync(int userId, NotificationType type, string title, string message, string? link)
    {
        _db.Notifications.Add(new Notification { UserId = userId, Type = type, Title = title, Message = message, Link = link });
        await _db.SaveChangesAsync();
    }

    public async Task NotifyAdministratorsAsync(string title, string message, string? link)
    {
        var adminIds = await _db.Users.Where(u => u.Role == UserRole.Administrator && u.Status == AccountStatus.Active)
            .Select(u => u.Id).ToListAsync();
        foreach (var id in adminIds)
            _db.Notifications.Add(new Notification { UserId = id, Type = NotificationType.Account, Title = title, Message = message, Link = link });
        await _db.SaveChangesAsync();
    }

    public Task<int> CountUnreadAsync(int userId) =>
        _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

    public async Task<IReadOnlyList<Notification>> GetRecentAsync(int userId, int count) =>
        await _db.Notifications.AsNoTracking().Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).Take(count).ToListAsync();

    /// <summary>Marks one notification as read and returns the page it points to.</summary>
    public async Task<string?> OpenAsync(int id, int userId)
    {
        var item = await _db.Notifications.SingleOrDefaultAsync(n => n.Id == id && n.UserId == userId);
        if (item is null) return null;
        item.IsRead = true;
        await _db.SaveChangesAsync();
        return item.Link;
    }

    public Task MarkAllReadAsync(int userId) =>
        _db.Notifications.Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));

    /// <summary>Clears read messages. Today's reminders stay, because their key stops them being sent again.</summary>
    public Task DeleteReadAsync(int userId) =>
        _db.Notifications.Where(n => n.UserId == userId && n.IsRead && (n.ReminderKey == null || n.CreatedAt < DateTime.Today.AddDays(-2)))
            .ExecuteDeleteAsync();

    /// <summary>
    /// Creates reminders for today's workouts, meals that are about due and appointments in the next day.
    /// It can run as often as we like: each reminder has a key, and a key is only used once per user.
    /// </summary>
    public async Task<int> CreateDueRemindersAsync(DateTime now, int? onlyUserId = null)
    {
        var due = new List<Notification>();
        await AddWorkoutRemindersAsync(due, now, onlyUserId);
        await AddMealRemindersAsync(due, now, onlyUserId);
        await AddAppointmentRemindersAsync(due, now, onlyUserId);
        if (due.Count == 0) return 0;

        var keys = due.Select(n => n.ReminderKey).Distinct().ToList();
        var alreadySent = (await _db.Notifications.Where(n => keys.Contains(n.ReminderKey))
            .Select(n => new { n.UserId, n.ReminderKey }).ToListAsync()).ToHashSet();
        var fresh = due.Where(n => !alreadySent.Contains(new { n.UserId, n.ReminderKey })).ToList();
        if (fresh.Count == 0) return 0;

        _db.Notifications.AddRange(fresh);
        try
        {
            await _db.SaveChangesAsync();
            return fresh.Count;
        }
        catch (DbUpdateException)
        {
            // The background job and a page load ran together. The unique index kept one copy; the next run adds any others.
            _db.ChangeTracker.Clear();
            return 0;
        }
    }

    private async Task AddWorkoutRemindersAsync(List<Notification> due, DateTime now, int? onlyUserId)
    {
        if (now.Hour < WorkoutReminderHour) return;
        var today = now.Date;
        var exercises = await _db.PlanExercises
            .Where(x => x.WorkoutPlan.IsActive && x.WorkoutPlan.StartDate <= today && x.WorkoutPlan.EndDate >= today
                && x.Day == today.DayOfWeek
                && x.WorkoutPlan.Client.User.WorkoutReminders
                && x.WorkoutPlan.Client.User.Status == AccountStatus.Active
                && (onlyUserId == null || x.WorkoutPlan.ClientId == onlyUserId)
                && !x.WorkoutPlan.Client.WorkoutLogs.Any(l => l.Date == today))
            .Select(x => new { x.WorkoutPlan.ClientId, x.Name })
            .ToListAsync();

        foreach (var client in exercises.GroupBy(x => x.ClientId))
            due.Add(new Notification
            {
                UserId = client.Key,
                Type = NotificationType.Workout,
                Title = "Workout planned for today",
                Message = Shorten("On your plan: " + string.Join(", ", client.Select(x => x.Name)) + "."),
                Link = "/Logs/Workouts",
                ReminderKey = $"workout:{today:yyyyMMdd}"
            });
    }

    private async Task AddMealRemindersAsync(List<Notification> due, DateTime now, int? onlyUserId)
    {
        var today = now.Date;
        var meals = await _db.PlanMeals
            .Where(m => m.DietPlan.IsActive && m.DietPlan.StartDate <= today && m.DietPlan.EndDate >= today
                && m.DietPlan.Client.User.MealReminders
                && m.DietPlan.Client.User.Status == AccountStatus.Active
                && (onlyUserId == null || m.DietPlan.ClientId == onlyUserId)
                && !m.DietPlan.Client.MealLogs.Any(l => l.Date == today && l.MealType == m.MealType))
            .Select(m => new { m.Id, m.DietPlan.ClientId, m.MealType, m.TimeOfDay, m.Description, m.Calories })
            .ToListAsync();

        foreach (var meal in meals)
        {
            var time = today + meal.TimeOfDay;
            if (now < time - MealLeadTime || now > time + MealCutOff) continue;
            due.Add(new Notification
            {
                UserId = meal.ClientId,
                Type = NotificationType.Meal,
                Title = $"{meal.MealType} at {time:HH:mm}",
                Message = Shorten($"{meal.Description}, about {meal.Calories} calories."),
                Link = "/Logs/Meals",
                ReminderKey = $"meal:{meal.Id}:{today:yyyyMMdd}"
            });
        }
    }

    private async Task AddAppointmentRemindersAsync(List<Notification> due, DateTime now, int? onlyUserId)
    {
        var tomorrow = now.AddDays(1);
        var appointments = await _db.Appointments
            .Where(a => a.Status == AppointmentStatus.Approved && a.StartsAt > now && a.StartsAt <= tomorrow)
            .Select(a => new
            {
                a.Id, a.StartsAt,
                Client = a.Client.User,
                Professional = a.Professional.User
            }).AsNoTracking().ToListAsync();

        foreach (var a in appointments)
        {
            AddFor(a.Client, a.Professional.FullName);
            AddFor(a.Professional, a.Client.FullName);

            void AddFor(AppUser user, string otherPerson)
            {
                if (!user.AppointmentReminders || (onlyUserId is not null && user.Id != onlyUserId)) return;
                due.Add(new Notification
                {
                    UserId = user.Id,
                    Type = NotificationType.Appointment,
                    Title = "Appointment coming up",
                    Message = $"With {otherPerson} on {a.StartsAt:dddd d MMMM} at {a.StartsAt:HH:mm}.",
                    Link = "/Appointments",
                    // The time is part of the key, so moving an appointment sends a new reminder.
                    ReminderKey = $"appointment:{a.Id}:{a.StartsAt:yyyyMMddHHmm}"
                });
            }
        }
    }

    private static string Shorten(string text) => text.Length <= 400 ? text : text[..397] + "...";
}
