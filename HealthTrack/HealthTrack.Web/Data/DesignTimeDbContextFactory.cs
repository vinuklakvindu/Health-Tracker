using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HealthTrack.Web.Data;

/// <summary>Lets the "Add-Migration" command build the context without starting the website.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<HealthTrackDbContext>
{
    public HealthTrackDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json")
            .Build();

        var options = new DbContextOptionsBuilder<HealthTrackDbContext>()
            .UseSqlServer(configuration.GetConnectionString("HealthTrack"))
            .Options;

        return new HealthTrackDbContext(options, new EphemeralDataProtectionProvider());
    }
}
