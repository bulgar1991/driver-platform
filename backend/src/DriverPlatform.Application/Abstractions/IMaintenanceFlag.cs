namespace DriverPlatform.Application.Abstractions;

/// <summary>
/// Tells the web server that the site is in maintenance mode, so it answers visitors with the
/// separate "back soon" page instead of the site (deploy/Caddyfile, a file on a shared volume).
/// </summary>
public interface IMaintenanceFlag
{
    void Set(bool on);
}
