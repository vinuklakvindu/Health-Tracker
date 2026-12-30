namespace HealthTrack.Web.Services;

/// <summary>Background job that looks for due reminders every few minutes while the site runs.</summary>
public class ReminderWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ReminderWorker> _logger;
    private readonly TimeSpan _interval;

    public ReminderWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<ReminderWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
        _interval = TimeSpan.FromMinutes(Math.Max(1, configuration.GetValue("Reminders:CheckEveryMinutes", 5)));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);
        try
        {
            do
            {
                await RunOnceAsync();
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // The site is shutting down.
        }
    }

    private async Task RunOnceAsync()
    {
        try
        {
            using var scope = _scopes.CreateScope();
            var created = await scope.ServiceProvider.GetRequiredService<INotificationService>().CreateDueRemindersAsync(DateTime.Now);
            if (created > 0) _logger.LogInformation("Created {Count} reminders.", created);
        }
        catch (Exception ex)
        {
            // One failed run must not stop later reminders.
            _logger.LogError(ex, "Could not create reminders.");
        }
    }
}
