using System.Text;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthTrack.Web.Controllers;

/// <summary>Reports on client performance, popular routines and engagement. Trainers see their own clients, administrators see all.</summary>
[Authorize(Roles = "Trainer,Administrator")]
public class ReportsController : BaseController
{
    private readonly IAnalyticsService _analytics;
    private readonly IClientAccessService _access;
    private readonly IAuditService _audit;

    public ReportsController(IAnalyticsService analytics, IClientAccessService access, IAuditService audit)
    {
        _analytics = analytics;
        _access = access;
        _audit = audit;
    }

    private int? TrainerFilter => CurrentRole == UserRole.Trainer ? CurrentUserId : null;

    public async Task<IActionResult> Index(int weeks = 8) =>
        View(await _analytics.GetReportAsync(TrainerFilter, Math.Clamp(weeks, 4, 26)));

    /// <summary>Report for one client, laid out so it prints on paper or as a PDF.</summary>
    public async Task<IActionResult> Client(int id, int weeks = 12)
    {
        if (!await _access.CanViewAsync(User, id)) return Forbid();
        var progress = await _analytics.GetProgressAsync(id, Math.Clamp(weeks, 4, 26));
        if (progress is null) return NotFound();
        await _audit.RecordAsync(CurrentUserId, "Client report", $"Opened the report of client {id}.");
        return View(progress);
    }

    public async Task<IActionResult> Export(int weeks = 8)
    {
        var report = await _analytics.GetReportAsync(TrainerFilter, Math.Clamp(weeks, 4, 26));
        var csv = new StringBuilder("Client,Goal,Trainer,Weight kg,Weight change kg,BMI,Workouts last 7 days,Plan followed %,Last activity\r\n");
        foreach (var c in report.Clients)
            csv.AppendJoin(',', Csv(c.Name), Csv(c.Goal.ToLabel()), Csv(c.TrainerName), c.CurrentWeight, c.WeightChange, c.Bmi,
                c.WorkoutsLast7Days, c.AdherencePercent, c.LastActivity?.ToString("yyyy-MM-dd")).Append("\r\n");

        await _audit.RecordAsync(CurrentUserId, "Report export", $"Exported {report.Clients.Count} clients to CSV.");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return File(bytes, "text/csv", $"healthtrack-clients-{DateTime.Today:yyyy-MM-dd}.csv");
    }

    /// <summary>Quotes text, and stops Excel from running a name that starts like a formula.</summary>
    private static string Csv(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        if ("=+-@\t\r".Contains(text[0])) text = "'" + text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
}
