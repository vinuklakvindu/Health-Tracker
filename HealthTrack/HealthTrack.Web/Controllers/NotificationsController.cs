using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace HealthTrack.Web.Controllers;

public class NotificationsController : BaseController
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications) => _notifications = notifications;

    public async Task<IActionResult> Index() => View(await _notifications.GetRecentAsync(CurrentUserId, 60));

    /// <summary>Asked by the page every minute to keep the bell up to date.</summary>
    [HttpGet]
    public async Task<IActionResult> Unread()
    {
        var latest = (await _notifications.GetRecentAsync(CurrentUserId, 1)).FirstOrDefault(n => !n.IsRead);
        return Json(new
        {
            count = await _notifications.CountUnreadAsync(CurrentUserId),
            latest = latest is null ? null : new { latest.Id, latest.Title, latest.Message }
        });
    }

    [HttpPost]
    public async Task<IActionResult> Open(int id)
    {
        var link = await _notifications.OpenAsync(id, CurrentUserId);
        return Url.IsLocalUrl(link) ? Redirect(link!) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead()
    {
        await _notifications.MarkAllReadAsync(CurrentUserId);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ClearRead()
    {
        await _notifications.DeleteReadAsync(CurrentUserId);
        return RedirectToAction(nameof(Index));
    }
}
