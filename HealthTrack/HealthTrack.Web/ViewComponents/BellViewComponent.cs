using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace HealthTrack.Web.ViewComponents;

/// <summary>The bell at the top of each page, with the number of unread notifications.</summary>
public class BellViewComponent : ViewComponent
{
    private readonly INotificationService _notifications;

    public BellViewComponent(INotificationService notifications) => _notifications = notifications;

    public async Task<IViewComponentResult> InvokeAsync() =>
        View(await _notifications.CountUnreadAsync(UserClaimsPrincipal.GetUserId()));
}
