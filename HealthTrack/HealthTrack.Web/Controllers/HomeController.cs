using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthTrack.Web.Controllers;

[AllowAnonymous]
public class HomeController : BaseController
{
    public IActionResult Index() =>
        User.Identity?.IsAuthenticated == true ? RedirectToDashboard(CurrentRole) : View();

    public IActionResult Privacy() => View();

    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error() => View("Status", 500);

    public IActionResult Status(int id) => View(id);
}
