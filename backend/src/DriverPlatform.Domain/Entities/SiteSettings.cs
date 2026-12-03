using DriverPlatform.Domain.Common;

namespace DriverPlatform.Domain.Entities;

/// <summary>Single row of switches for the public website, changed in Admin → Website content.</summary>
public class SiteSettings : Entity
{
    /// <summary>
    /// Visitors see a "back soon" page and cannot book or apply; the panel, the partner API and the
    /// personal links (drivers, clients' bookings, reviews) keep working.
    /// </summary>
    public bool MaintenanceMode { get; set; }
    /// <summary>When maintenance mode was last switched on.</summary>
    public DateTimeOffset? MaintenanceSince { get; set; }
}
