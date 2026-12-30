using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Models.ViewModels;
using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthTrack.Web.Controllers;

/// <summary>One page for both sides: clients book, professionals answer.</summary>
[Authorize(Roles = "Client,Trainer")]
public class AppointmentsController : BaseController
{
    private readonly IAppointmentService _appointments;

    public AppointmentsController(IAppointmentService appointments) => _appointments = appointments;

    [HttpGet]
    public Task<IActionResult> Index() => PageAsync(new BookAppointmentForm());

    [HttpPost, Authorize(Roles = nameof(UserRole.Client))]
    public async Task<IActionResult> Book([Bind(Prefix = "Form")] BookAppointmentForm form)
    {
        if (!ModelState.IsValid) return await PageAsync(form);
        var result = await _appointments.BookAsync(CurrentUserId, form);
        if (!result.Succeeded)
        {
            // Stay on the form, so the client only has to change the time.
            ModelState.AddModelError("Form.Time", result.Message);
            return await PageAsync(form);
        }
        Announce(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = nameof(UserRole.Trainer))]
    public async Task<IActionResult> Approve(int id)
    {
        Announce(await _appointments.ApproveAsync(id, CurrentUserId));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = nameof(UserRole.Trainer))]
    public async Task<IActionResult> Reschedule(RescheduleForm form)
    {
        if (!ModelState.IsValid) TempData["Error"] = "Check the new date and time.";
        else Announce(await _appointments.RescheduleAsync(CurrentUserId, form));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = nameof(UserRole.Trainer))]
    public async Task<IActionResult> Complete(int id)
    {
        Announce(await _appointments.CompleteAsync(id, CurrentUserId));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? note)
    {
        Announce(await _appointments.CancelAsync(id, CurrentUserId, note));
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> PageAsync(BookAppointmentForm form)
    {
        var all = await _appointments.GetForUserAsync(CurrentUserId, CurrentRole);

        // An approved appointment stays in the first list until the professional marks it as completed.
        bool IsOpen(Appointment a) => a.Status == AppointmentStatus.Approved || (a.Status == AppointmentStatus.Pending && a.EndsAt >= DateTime.Now);

        return View(nameof(Index), new AppointmentsPageViewModel
        {
            Role = CurrentRole,
            Upcoming = all.Where(IsOpen).ToList(),
            Past = all.Where(a => !IsOpen(a)).Reverse().Take(20).ToList(),
            Form = form,
            Professionals = CurrentRole == UserRole.Client ? await _appointments.GetProfessionalsAsync() : Array.Empty<TrainerProfile>()
        });
    }
}
