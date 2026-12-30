using System.ComponentModel.DataAnnotations;

namespace HealthTrack.Web.Models.Entities;

/// <summary>The three kinds of account. The value is also used as the role name in the login cookie.</summary>
public enum UserRole { Client, Trainer, Administrator }

/// <summary>Only Active accounts can sign in. New trainers wait as PendingApproval until an administrator accepts them.</summary>
public enum AccountStatus
{
    Active,
    [Display(Name = "Pending approval")] PendingApproval,
    Suspended
}

/// <summary>Healthcare professionals use the Trainer role and are told apart by this value.</summary>
public enum ProfessionalType
{
    [Display(Name = "Personal trainer")] PersonalTrainer,
    Dietitian,
    Physiotherapist,
    Doctor
}

public enum Gender
{
    Female,
    Male,
    Other,
    [Display(Name = "Prefer not to say")] PreferNotToSay
}

public enum FitnessGoal
{
    [Display(Name = "Lose weight")] LoseWeight,
    [Display(Name = "Build muscle")] BuildMuscle,
    [Display(Name = "Improve endurance")] ImproveEndurance,
    [Display(Name = "Stay healthy")] StayHealthy
}

public enum WorkoutCategory
{
    Strength,
    Running,
    Cycling,
    Swimming,
    Walking,
    [Display(Name = "Interval training")] IntervalTraining,
    [Display(Name = "Yoga and stretching")] Yoga,
    Other
}

public enum Intensity { Light, Moderate, Hard }

public enum MealType { Breakfast, Lunch, Dinner, Snack }

public enum AppointmentStatus { Pending, Approved, Completed, Cancelled }

public enum AppointmentMode
{
    [Display(Name = "In person")] InPerson,
    [Display(Name = "Video call")] VideoCall,
    [Display(Name = "Phone call")] PhoneCall
}

public enum NotificationType { Workout, Meal, Appointment, Plan, Feedback, Account }
