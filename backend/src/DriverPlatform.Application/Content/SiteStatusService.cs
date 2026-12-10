using DriverPlatform.Application.Abstractions;
using DriverPlatform.Application.Common;
using DriverPlatform.Application.Localization;
using DriverPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DriverPlatform.Application.Content;

/// <summary>Whether the public website is open, for the site itself and the panel.</summary>
public sealed record SiteStatusDto(bool Maintenance, DateTimeOffset? MaintenanceSince);

public sealed record SetMaintenanceRequest(bool Maintenance);

public interface ISiteStatusService
{
    Task<SiteStatusDto> GetAsync(CancellationToken cancellationToken);
    Task<SiteStatusDto> SetMaintenanceAsync(bool on, CancellationToken cancellationToken);
    /// <summary>Throws <see cref="SiteClosedException"/> while the site is in maintenance mode.</summary>
    Task EnsureOpenAsync(CancellationToken cancellationToken);
}

/// <summary>Maintenance mode: switched on and off in Admin → Website content.</summary>
public sealed class SiteStatusService(IAppDbContext db, IAuditLogger audit, TimeProvider clock, IMaintenanceFlag flag)
    : ISiteStatusService
{
    public async Task<SiteStatusDto> GetAsync(CancellationToken cancellationToken)
    {
        var row = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return ToDto(row);
    }

    public async Task<SiteStatusDto> SetMaintenanceAsync(bool on, CancellationToken cancellationToken)
    {
        var row = await db.SiteSettings.FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            row = new SiteSettings();
            db.SiteSettings.Add(row);
        }
        if (row.MaintenanceMode != on)
        {
            row.MaintenanceMode = on;
            row.MaintenanceSince = on ? clock.GetUtcNow() : null;
            audit.Log(on ? "site.maintenance_on" : "site.maintenance_off", nameof(SiteSettings), row.Id.ToString());
            await db.SaveChangesAsync(cancellationToken);
        }
        flag.Set(on);
        return ToDto(row);
    }

    public async Task EnsureOpenAsync(CancellationToken cancellationToken)
    {
        if ((await GetAsync(cancellationToken)).Maintenance)
        {
            throw new SiteClosedException(Texts.Current.SiteInMaintenance);
        }
    }

    private static SiteStatusDto ToDto(SiteSettings? row) =>
        new(row?.MaintenanceMode ?? false, row?.MaintenanceMode == true ? row.MaintenanceSince : null);
}
