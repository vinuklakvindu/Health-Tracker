using System.Security.Claims;
using HealthTrack.Web.Data;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Web.Services;

public interface IClientAccessService
{
    Task<bool> CanViewAsync(ClaimsPrincipal user, int clientId);
    Task<bool> CanEditPlansAsync(ClaimsPrincipal user, int clientId);
}

/// <summary>One place that decides whose health data a person may open.</summary>
public class ClientAccessService : IClientAccessService
{
    private readonly HealthTrackDbContext _db;

    public ClientAccessService(HealthTrackDbContext db) => _db = db;

    /// <summary>Clients see themselves, trainers see their own clients, administrators see everyone.</summary>
    public async Task<bool> CanViewAsync(ClaimsPrincipal user, int clientId)
    {
        if (user.IsInRole(nameof(UserRole.Administrator)))
            return await _db.ClientProfiles.AnyAsync(c => c.UserId == clientId);
        if (user.IsInRole(nameof(UserRole.Client)))
            return user.GetUserId() == clientId;
        return await CanEditPlansAsync(user, clientId);
    }

    /// <summary>Only the assigned trainer may write plans or feedback.</summary>
    public async Task<bool> CanEditPlansAsync(ClaimsPrincipal user, int clientId)
    {
        if (!user.IsInRole(nameof(UserRole.Trainer))) return false;
        var trainerId = user.GetUserId();
        return await _db.ClientProfiles.AnyAsync(c => c.UserId == clientId && c.TrainerId == trainerId);
    }
}
