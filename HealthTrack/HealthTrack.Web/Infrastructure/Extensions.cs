using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Security.Claims;

namespace HealthTrack.Web.Infrastructure;

public static class Extensions
{
    /// <summary>Id of the signed-in user, read from the login cookie.</summary>
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The user is not signed in."));

    /// <summary>Text from the [Display] attribute, or the enum name when there is none.</summary>
    public static string ToLabel(this Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();

    /// <summary>Monday of the week that contains the date.</summary>
    public static DateTime StartOfWeek(this DateTime date) =>
        date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    /// <summary>Position in a week that starts on Monday, for sorting.</summary>
    public static int MondayIndex(this DayOfWeek day) => ((int)day + 6) % 7;
}
