using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Data;

/// <summary>
/// Fills an empty database with made-up people and ten weeks of logs, so every page has something to show.
/// Turn it off with DemoData:Enabled in appsettings.json.
/// </summary>
public class DemoDataSeeder
{
    /// <summary>Shared by all demo accounts. Never use it for a real one.</summary>
    public const string DemoPassword = "HealthTrack#2026";
    private const int DaysOfHistory = 70;

    private readonly HealthTrackDbContext _db;
    private readonly IPasswordHasher<AppUser> _hasher;

    // A fixed seed gives the same demo data on every computer.
    private readonly Random _random = new(42);

    public DemoDataSeeder(HealthTrackDbContext db, IPasswordHasher<AppUser> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    /// <summary>One training day of the demo plan, and the name the client logs it under.</summary>
    private record Session(DayOfWeek Day, string LoggedAs, WorkoutCategory Category, (string Name, int? Sets, int? Reps, int Minutes)[] Exercises);

    private record DemoClient(string Name, string Email, DateTime Born, Gender Gender, decimal Height, decimal StartWeight, decimal EndWeight,
        decimal Target, FitnessGoal Goal, double Commitment, int QuietDays, Session[] Plan, string? MedicalNotes);

    private static readonly Session[] StrengthPlan =
    {
        new(DayOfWeek.Monday, "Lower body strength", WorkoutCategory.Strength, new[] { ("Back squat", (int?)4, (int?)8, 20), ("Romanian deadlift", 3, 10, 15), ("Calf raise", 3, 15, 10) }),
        new(DayOfWeek.Wednesday, "Upper body strength", WorkoutCategory.Strength, new[] { ("Bench press", (int?)4, (int?)8, 20), ("Bent over row", 3, 10, 15), ("Shoulder press", 3, 10, 10) }),
        new(DayOfWeek.Friday, "Full body strength", WorkoutCategory.Strength, new[] { ("Deadlift", (int?)3, (int?)5, 20), ("Pull up", 3, 6, 15), ("Plank", 3, null, 10) }),
        new(DayOfWeek.Sunday, "Easy walk", WorkoutCategory.Walking, new[] { ("Brisk walk", (int?)null, (int?)null, 40) })
    };

    private static readonly Session[] FatLossPlan =
    {
        new(DayOfWeek.Monday, "Interval circuit", WorkoutCategory.IntervalTraining, new[] { ("Kettlebell swing", (int?)5, (int?)15, 15), ("Step up", 4, 12, 15) }),
        new(DayOfWeek.Tuesday, "Morning walk", WorkoutCategory.Walking, new[] { ("Brisk walk", (int?)null, (int?)null, 45) }),
        new(DayOfWeek.Wednesday, "Full body strength", WorkoutCategory.Strength, new[] { ("Goblet squat", (int?)3, (int?)12, 15), ("Push up", 3, 10, 10), ("Seated row", 3, 12, 15) }),
        new(DayOfWeek.Friday, "Interval circuit", WorkoutCategory.IntervalTraining, new[] { ("Rowing intervals", (int?)6, (int?)null, 20), ("Mountain climber", 4, 20, 10) }),
        new(DayOfWeek.Saturday, "Swim", WorkoutCategory.Swimming, new[] { ("Easy lengths", (int?)null, (int?)null, 35) })
    };

    private static readonly Session[] EndurancePlan =
    {
        new(DayOfWeek.Tuesday, "Tempo run", WorkoutCategory.Running, new[] { ("Tempo run", (int?)null, (int?)null, 35) }),
        new(DayOfWeek.Thursday, "Easy run", WorkoutCategory.Running, new[] { ("Easy run", (int?)null, (int?)null, 40) }),
        new(DayOfWeek.Friday, "Yoga for runners", WorkoutCategory.Yoga, new[] { ("Hip and hamstring stretch", (int?)null, (int?)null, 30) }),
        new(DayOfWeek.Sunday, "Long run", WorkoutCategory.Running, new[] { ("Long run", (int?)null, (int?)null, 70) })
    };

    private static readonly DemoClient[] Clients =
    {
        new("Amaya Silva", "amaya@healthtrack.demo", new(1996, 4, 12), Gender.Female, 164, 74.8m, 69.6m, 64, FitnessGoal.LoseWeight, 0.88, 0, FatLossPlan, "Mild asthma. I keep an inhaler in my gym bag."),
        new("Dinesh Fernando", "dinesh@healthtrack.demo", new(1990, 9, 3), Gender.Male, 178, 72.4m, 75.9m, 79, FitnessGoal.BuildMuscle, 0.93, 0, StrengthPlan, null),
        new("Tharushi Jayasuriya", "tharushi@healthtrack.demo", new(2001, 1, 27), Gender.Female, 170, 61.2m, 60.1m, 60, FitnessGoal.ImproveEndurance, 0.80, 0, EndurancePlan, "Old ankle sprain on the left side."),
        new("Malik Rahman", "malik@healthtrack.demo", new(1984, 6, 18), Gender.Male, 175, 96.5m, 94.8m, 85, FitnessGoal.LoseWeight, 0.45, 10, FatLossPlan, "I take tablets for blood pressure."),
        new("Sofia Mendis", "sofia@healthtrack.demo", new(1978, 11, 9), Gender.Female, 160, 66.0m, 65.2m, 63, FitnessGoal.StayHealthy, 0.72, 1, StrengthPlan, null)
    };

    public async Task SeedAsync()
    {
        if (await _db.Users.AnyAsync()) return;

        var admin = CreateUser("Priyanka Gunawardena", "admin@healthtrack.demo", UserRole.Administrator, 120);
        var ruwan = CreateTrainer("Ruwan Bandara", "ruwan@healthtrack.demo", ProfessionalType.PersonalTrainer, "Strength and weight loss", 9, "Former rower. Likes simple plans that people can keep going with.");
        var elena = CreateTrainer("Elena Costa", "elena@healthtrack.demo", ProfessionalType.PersonalTrainer, "Running and endurance", 6, "Coaches first-time runners up to the marathon.");
        var kavya = CreateTrainer("Kavya Nair", "kavya@healthtrack.demo", ProfessionalType.Dietitian, "Sports nutrition", 11, "Helps people eat enough of the right things without counting every crumb.");
        var pending = CreateTrainer("Joel Peiris", "joel@healthtrack.demo", ProfessionalType.Physiotherapist, "Knee and back rehabilitation", 4, null);
        pending.Status = AccountStatus.PendingApproval;
        pending.LastLoginAt = null;
        pending.CreatedAt = DateTime.Now.AddDays(-1);

        var newcomer = CreateUser("Nuwan Dias", "nuwan@healthtrack.demo", UserRole.Client, 2);
        newcomer.ClientProfile = new ClientProfile
        {
            DateOfBirth = new(1999, 3, 5), Gender = Gender.Male, HeightCm = 181, Goal = FitnessGoal.BuildMuscle, TargetWeightKg = 82,
            HealthMetrics = { new HealthMetric { Date = DateTime.Today.AddDays(-2), WeightKg = 77.5m } }
        };

        _db.Users.AddRange(admin, ruwan, elena, kavya, pending, newcomer);
        await _db.SaveChangesAsync();

        var people = new List<AppUser>();
        foreach (var demo in Clients)
        {
            var trainer = demo.Goal == FitnessGoal.ImproveEndurance ? elena : ruwan;
            var user = CreateUser(demo.Name, demo.Email, UserRole.Client, DaysOfHistory + 5);
            user.LastLoginAt = DateTime.Now.AddDays(-demo.QuietDays).AddHours(-3);
            user.ClientProfile = CreateClientProfile(demo, trainer.Id);
            _db.Users.Add(user);
            people.Add(user);
        }
        await _db.SaveChangesAsync();

        AddAppointments(people, ruwan, elena, kavya);
        AddFeedback(people, ruwan, elena);
        AddNotifications(admin, people);
        AddSignInHistory(people.Concat(new[] { ruwan, elena, admin }).ToList());
        await _db.SaveChangesAsync();
    }

    private AppUser CreateUser(string name, string email, UserRole role, int createdDaysAgo)
    {
        var user = new AppUser
        {
            FullName = name, Email = email, Role = role,
            CreatedAt = DateTime.Now.AddDays(-createdDaysAgo),
            PrivacyAcceptedAt = DateTime.Now.AddDays(-createdDaysAgo),
            LastLoginAt = DateTime.Now.AddDays(-1)
        };
        user.PasswordHash = _hasher.HashPassword(user, DemoPassword);
        return user;
    }

    private AppUser CreateTrainer(string name, string email, ProfessionalType type, string specialisation, int years, string? bio)
    {
        var user = CreateUser(name, email, UserRole.Trainer, 100);
        user.TrainerProfile = new TrainerProfile { ProfessionalType = type, Specialisation = specialisation, YearsOfExperience = years, Bio = bio };
        return user;
    }

    private ClientProfile CreateClientProfile(DemoClient demo, int trainerId)
    {
        var profile = new ClientProfile
        {
            DateOfBirth = demo.Born, Gender = demo.Gender, HeightCm = demo.Height, TargetWeightKg = demo.Target,
            Goal = demo.Goal, MedicalNotes = demo.MedicalNotes, TrainerId = trainerId
        };
        var calorieTarget = demo.Goal switch { FitnessGoal.LoseWeight => 1700, FitnessGoal.BuildMuscle => 2800, _ => 2100 };

        profile.WorkoutPlans.Add(new WorkoutPlan
        {
            TrainerId = trainerId,
            Name = demo.Goal switch
            {
                FitnessGoal.LoseWeight => "Steady weight loss",
                FitnessGoal.BuildMuscle => "Four day strength",
                FitnessGoal.ImproveEndurance => "Ten kilometre build",
                _ => "Strong and steady"
            },
            Notes = "Stop if anything hurts and tell me. Rest 90 seconds between heavy sets.",
            StartDate = DateTime.Today.AddDays(-DaysOfHistory), EndDate = DateTime.Today.AddDays(28), CreatedAt = DateTime.Now.AddDays(-DaysOfHistory),
            Exercises = demo.Plan.SelectMany(s => s.Exercises.Select(x => new PlanExercise
            {
                Day = s.Day, Category = s.Category, Name = x.Name, Sets = x.Sets, Reps = x.Reps, DurationMinutes = x.Minutes
            })).ToList()
        });
        profile.DietPlans.Add(new DietPlan
        {
            TrainerId = trainerId, Name = "Everyday meals", DailyCalorieTarget = calorieTarget,
            Notes = "Drink two litres of water. Swap meals between days if you like.",
            StartDate = DateTime.Today.AddDays(-DaysOfHistory), EndDate = DateTime.Today.AddDays(28), CreatedAt = DateTime.Now.AddDays(-DaysOfHistory),
            Meals =
            {
                new PlanMeal { MealType = MealType.Breakfast, TimeOfDay = new(7, 30, 0), Description = "Oats with banana and yoghurt", Calories = calorieTarget * 25 / 100 },
                new PlanMeal { MealType = MealType.Lunch, TimeOfDay = new(12, 45, 0), Description = "Rice, chicken curry and greens", Calories = calorieTarget * 35 / 100 },
                new PlanMeal { MealType = MealType.Snack, TimeOfDay = new(16, 0, 0), Description = "Fruit and a handful of nuts", Calories = calorieTarget * 10 / 100 },
                new PlanMeal { MealType = MealType.Dinner, TimeOfDay = new(19, 15, 0), Description = "Grilled fish, lentils and salad", Calories = calorieTarget * 30 / 100 }
            }
        });

        AddLogs(profile, demo, calorieTarget);
        return profile;
    }

    private static readonly Dictionary<MealType, (string Text, double Share)[]> MealIdeas = new()
    {
        [MealType.Breakfast] = new[] { ("Oats with banana", 0.24), ("String hoppers and dhal", 0.27), ("Eggs on wholemeal toast", 0.25) },
        [MealType.Lunch] = new[] { ("Rice and chicken curry", 0.38), ("Tuna salad wrap", 0.31), ("Vegetable fried rice", 0.36) },
        [MealType.Dinner] = new[] { ("Grilled fish and salad", 0.30), ("Lentil soup and bread", 0.28), ("Chicken stir fry", 0.33) }
    };

    private void AddLogs(ClientProfile profile, DemoClient demo, int calorieTarget)
    {
        // Today is left empty, so there is something to log during a demonstration.
        for (var daysAgo = DaysOfHistory; daysAgo > demo.QuietDays; daysAgo--)
        {
            var date = DateTime.Today.AddDays(-daysAgo);
            var progress = (decimal)(DaysOfHistory - daysAgo) / DaysOfHistory;
            var weight = demo.StartWeight + (demo.EndWeight - demo.StartWeight) * progress;

            var session = demo.Plan.FirstOrDefault(s => s.Day == date.DayOfWeek);
            if (session is not null && _random.NextDouble() < demo.Commitment)
            {
                var minutes = session.Exercises.Sum(x => x.Minutes) + _random.Next(-5, 8);
                var intensity = _random.Next(3) == 0 ? Intensity.Hard : Intensity.Moderate;
                profile.WorkoutLogs.Add(new WorkoutLog
                {
                    Date = date, Activity = session.LoggedAs, Category = session.Category, Intensity = intensity, DurationMinutes = minutes,
                    CaloriesBurned = HealthMath.EstimateCalories(session.Category, intensity, minutes, weight)
                });
            }

            foreach (var (meal, ideas) in MealIdeas)
            {
                if (_random.NextDouble() > demo.Commitment) continue;
                var (text, share) = ideas[_random.Next(ideas.Length)];
                var calories = (int)(calorieTarget * share * (0.95 + _random.NextDouble() * 0.3));
                profile.MealLogs.Add(new MealLog
                {
                    Date = date, MealType = meal, Description = text, Calories = calories,
                    ProteinGrams = calories * 25 / 100 / 4, CarbsGrams = calories * 45 / 100 / 4, FatGrams = calories * 30 / 100 / 9
                });
            }

            if (daysAgo % 4 == 1 || daysAgo == DaysOfHistory)
                profile.HealthMetrics.Add(new HealthMetric
                {
                    Date = date,
                    WeightKg = Math.Round(weight + (decimal)(_random.NextDouble() - 0.5) * 0.7m, 1),
                    RestingHeartRate = 72 - (int)(6 * progress) + _random.Next(-2, 3),
                    SystolicPressure = 122 + _random.Next(-5, 6),
                    DiastolicPressure = 78 + _random.Next(-4, 5),
                    SleepHours = Math.Round(6.5m + (decimal)_random.NextDouble() * 1.5m, 1)
                });
        }
    }

    private void AddAppointments(List<AppUser> people, AppUser ruwan, AppUser elena, AppUser kavya)
    {
        Add(people[0], ruwan, 1, 9, AppointmentStatus.Approved, AppointmentMode.InPerson, "Check my squat form and plan next month");
        Add(people[0], kavya, 4, 16, AppointmentStatus.Pending, AppointmentMode.VideoCall, "Ideas for breakfast before early sessions");
        Add(people[1], ruwan, 2, 10, AppointmentStatus.Pending, AppointmentMode.InPerson, "Stuck on bench press for two weeks");
        Add(people[4], ruwan, 3, 11, AppointmentStatus.Pending, AppointmentMode.PhoneCall, "Want to move training to the mornings");
        Add(people[2], elena, 2, 17, AppointmentStatus.Approved, AppointmentMode.VideoCall, "Race day plan");
        Add(people[0], ruwan, -14, 9, AppointmentStatus.Completed, AppointmentMode.InPerson, "Monthly review");
        Add(people[3], ruwan, -9, 15, AppointmentStatus.Cancelled, AppointmentMode.InPerson, "Blood pressure and training");

        void Add(AppUser client, AppUser professional, int days, int hour, AppointmentStatus status, AppointmentMode mode, string reason)
        {
            var start = DateTime.Today.AddDays(days).AddHours(hour);
            _db.Appointments.Add(new Appointment
            {
                ClientId = client.Id, ProfessionalId = professional.Id, StartsAt = start, EndsAt = start.AddMinutes(45), DurationMinutes = 45,
                Mode = mode, Status = status, Reason = reason, CreatedAt = DateTime.Now.AddDays(Math.Min(days, 0) - 3)
            });
        }
    }

    private void AddFeedback(List<AppUser> people, AppUser ruwan, AppUser elena)
    {
        Add(people[0], ruwan, 2, "Five kilos down in ten weeks and you've hardly missed a session. Next week we'll add a little weight to the goblet squat.");
        Add(people[0], ruwan, 16, "Good week. Try to get the Saturday swim in, even if it's only twenty minutes.");
        Add(people[1], ruwan, 5, "Your squat depth looks much better. Eat a bit more on training days.");
        Add(people[2], elena, 3, "Lovely even pace on the long run. Keep the easy runs easy.");

        void Add(AppUser client, AppUser trainer, int daysAgo, string message) => _db.Feedback.Add(new TrainerFeedback
        {
            ClientId = client.Id, TrainerId = trainer.Id, Message = message, CreatedAt = DateTime.Now.AddDays(-daysAgo)
        });
    }

    private void AddNotifications(AppUser admin, List<AppUser> people)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = admin.Id, Type = NotificationType.Account, Title = "Trainer waiting for approval",
            Message = "Joel Peiris registered as a physiotherapist.", Link = "/Admin/Users?role=Trainer", CreatedAt = DateTime.Now.AddDays(-1)
        });
        _db.Notifications.Add(new Notification
        {
            UserId = people[0].Id, Type = NotificationType.Feedback, Title = "Feedback from your trainer",
            Message = "Ruwan Bandara left you a message.", Link = "/Client/Dashboard#feedback", CreatedAt = DateTime.Now.AddDays(-2)
        });
    }

    private void AddSignInHistory(List<AppUser> people)
    {
        for (var daysAgo = 13; daysAgo >= 1; daysAgo--)
            foreach (var person in people.Where(_ => _random.NextDouble() < 0.6))
                _db.AuditEntries.Add(new AuditEntry
                {
                    UserId = person.Id, Action = "Signed in", Detail = $"{person.Email} signed in.", IpAddress = "127.0.0.1",
                    CreatedAt = DateTime.Today.AddDays(-daysAgo).AddHours(7 + _random.Next(12))
                });
    }
}
