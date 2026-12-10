using DriverPlatform.Application.Abstractions;
using DriverPlatform.Application.Content;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DriverPlatform.Infrastructure.Site;

/// <summary>
/// The maintenance flag as a file the web server checks on every page request (Site:MaintenanceFlagFile,
/// a volume shared with Caddy): present while the site is closed. Without a path (development, tests)
/// nothing is written and the app shows its own "back soon" page.
/// </summary>
public sealed class MaintenanceFlagFile(string? path, ILogger<MaintenanceFlagFile> logger) : IMaintenanceFlag
{
    public void Set(bool on)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }
        try
        {
            if (on && !File.Exists(path))
            {
                File.WriteAllText(path, "on\n");
                logger.LogInformation("Maintenance flag set: {Path}", path);
            }
            else if (!on && File.Exists(path))
            {
                File.Delete(path);
                logger.LogInformation("Maintenance flag removed: {Path}", path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogError(ex, "Could not update the maintenance flag {Path}", path);
        }
    }
}

/// <summary>
/// Keeps the flag file in line with the database: on start (after a deploy the volume may be new) and
/// every minute (a change made straight in the database).
/// </summary>
public sealed class MaintenanceFlagSync(IServiceScopeFactory scopes, IMaintenanceFlag flag, ILogger<MaintenanceFlagSync> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var status = await scope.ServiceProvider.GetRequiredService<ISiteStatusService>().GetAsync(stoppingToken);
                flag.Set(status.Maintenance);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Could not read the maintenance mode");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
