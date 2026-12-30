using System.ComponentModel.DataAnnotations;
using HealthTrack.Web.Models.Entities;

namespace HealthTrack.Web.Models.ViewModels;

public class BookAppointmentForm
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose who you want to see."), Display(Name = "Who do you want to see?")]
    public int ProfessionalId { get; set; }

    [DataType(DataType.Date)]
    public DateTime Date { get; set; } = DateTime.Today.AddDays(1);

    [DataType(DataType.Time)]
    public TimeSpan Time { get; set; } = new(9, 0, 0);

    [Display(Name = "Length")]
    public int DurationMinutes { get; set; } = 30;

    [Display(Name = "How")]
    public AppointmentMode Mode { get; set; }

    [Required(ErrorMessage = "Say briefly what you want to talk about."), StringLength(400), DataType(DataType.MultilineText)]
    [Display(Name = "What is it about?")]
    public string Reason { get; set; } = "";
}

public class RescheduleForm
{
    public int Id { get; set; }

    [DataType(DataType.Date)]
    public DateTime Date { get; set; }

    [DataType(DataType.Time)]
    public TimeSpan Time { get; set; }

    [Display(Name = "Length")]
    public int DurationMinutes { get; set; } = 30;

    [StringLength(300), Display(Name = "Note to the client")]
    public string? Note { get; set; }
}

public class AppointmentsPageViewModel
{
    public required UserRole Role { get; init; }
    public required IReadOnlyList<Appointment> Upcoming { get; init; }
    public required IReadOnlyList<Appointment> Past { get; init; }
    public BookAppointmentForm Form { get; init; } = new();
    public IReadOnlyList<TrainerProfile> Professionals { get; init; } = Array.Empty<TrainerProfile>();
}
