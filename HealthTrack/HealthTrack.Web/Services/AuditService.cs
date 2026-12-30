using HealthTrack.Web.Data;
using HealthTrack.Web.Models.Entities;

namespace HealthTrack.Web.Services;

public interface IAuditService
{
    /// <summary>Adds an entry to the audit log and saves it.</summary>
    Task RecordAsync(int? userId, string action, string detail);
}

public class AuditService : IAuditService
{
    private readonly HealthTrackDbContext _db;
    private readonly IHttpContextAccessor _http;

    public AuditService(HealthTrackDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    public async Task RecordAsync(int? userId, string action, string detail)
    {
        _db.AuditEntries.Add(new AuditEntry
        {
            UserId = userId,
            Action = action,
            Detail = detail.Length > 300 ? detail[..300] : detail,
            IpAddress = _http.HttpContext?.Connection.RemoteIpAddress?.ToString()
        });
        await _db.SaveChangesAsync();
    }
}
