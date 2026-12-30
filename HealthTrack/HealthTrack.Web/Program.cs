using System.Globalization;
using System.Threading.RateLimiting;
using HealthTrack.Web.Data;
using HealthTrack.Web.Infrastructure;
using HealthTrack.Web.Models.Entities;
using HealthTrack.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// One fixed culture, so "72.5" and dates mean the same thing on every computer.
var culture = new CultureInfo("en-GB");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<HealthTrackDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("HealthTrack")));
builder.Services.AddDataProtection().SetApplicationName("HealthTrack");

// Business logic
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IClientAccessService, ClientAccessService>();
builder.Services.AddScoped<ITrackingService, TrackingService>();
builder.Services.AddScoped<IPlanService, PlanService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<DemoDataSeeder>();
builder.Services.AddHostedService<ReminderWorker>();

// Sign-in cookie
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "HealthTrack.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = async context =>
        {
            var accounts = context.HttpContext.RequestServices.GetRequiredService<IAccountService>();
            if (await accounts.IsSessionValidAsync(context.Principal!)) return;
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        };
    });

// Every page needs a signed-in user unless it says [AllowAnonymous].
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Slows down password guessing from one address.
var signInLimit = builder.Configuration.GetValue("Security:SignInAttemptsPerMinute", 20);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("sign-in", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = signInLimit, Window = TimeSpan.FromMinutes(1) }));
});

// All forms are checked for an antiforgery token.
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");
app.UseHttpsRedirection();
app.UseSecurityHeaders(app.Environment);
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

await PrepareDatabaseAsync(app);
app.Run();

// Creates or updates the database, then adds the demo accounts to an empty one.
static async Task PrepareDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        await scope.ServiceProvider.GetRequiredService<HealthTrackDbContext>().Database.MigrateAsync();
        if (app.Configuration.GetValue("DemoData:Enabled", false))
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
    }
    catch (Exception ex)
    {
        logger.LogCritical(ex, "The database is not available. Check that SQL Server LocalDB is installed and that the HealthTrack connection string in appsettings.json is correct.");
        throw;
    }
}
