using DriverPlatform.Application.Abstractions;
using DriverPlatform.Application.Geo;
using DriverPlatform.Application.Localization;
using DriverPlatform.Domain.Entities;
using DriverPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DriverPlatform.Application.Dispatch;

/// <summary>A shift whose times no longer work: its driver or car in two places at once.</summary>
/// <param name="StartsAt">When the clash starts, office time.</param>
public sealed record ShiftClash(Guid ShiftId, DateTime StartsAt, string DriverName, string Problem);

/// <summary>
/// Saving a shift already refuses a driver or car at two rides at once. A ride's time can still change
/// afterwards (Booking.com moves a pickup), so open shifts are checked again each time they are read.
/// </summary>
public static class ShiftClashes
{
    private static readonly AssignmentStatus[] Open =
        [AssignmentStatus.Draft, AssignmentStatus.Sent, AssignmentStatus.Seen, AssignmentStatus.Confirmed];

    public static async Task<IReadOnlyList<ShiftClash>> FindAsync(IAppDbContext db, DateTimeOffset from, CancellationToken cancellationToken)
    {
        var shifts = await db.Assignments.AsNoTracking()
            .Include(a => a.Driver).Include(a => a.Vehicle).Include(a => a.Bookings)
            .Where(a => Open.Contains(a.Status) && a.EndsAt > from)
            .OrderBy(a => a.StartsAt)
            .ToListAsync(cancellationToken);
        return Find(shifts);
    }

    public static IReadOnlyList<ShiftClash> Find(IReadOnlyList<Assignment> shifts)
    {
        var clashes = new List<ShiftClash>();
        string Name(Assignment a) => $"{a.Driver.FirstName} {a.Driver.LastName}";

        foreach (var shift in shifts)
        {
            var rides = shift.Bookings.Where(b => b.Status != BookingStatus.Cancelled).OrderBy(b => b.PickupAt).ToList();
            for (var i = 1; i < rides.Count; i++)
            {
                if (rides[i].PickupAt < rides[i - 1].PickupAt.AddMinutes(rides[i - 1].DurationMinutes))
                {
                    clashes.Add(new ShiftClash(shift.Id, OfficeTime.ToLocal(rides[i].PickupAt), Name(shift),
                        Texts.Current.StartsBeforeEnds(rides[i].Reference, rides[i - 1].Reference)));
                }
            }
        }

        for (var i = 0; i < shifts.Count; i++)
        {
            for (var j = i + 1; j < shifts.Count; j++)
            {
                var (a, b) = (shifts[i], shifts[j]);
                if (!(a.StartsAt < b.EndsAt && b.StartsAt < a.EndsAt))
                {
                    continue;
                }
                var at = OfficeTime.ToLocal(b.StartsAt);
                if (a.DriverId == b.DriverId)
                {
                    clashes.Add(new ShiftClash(b.Id, at, Name(b), Texts.Current.DriverOnTwoShifts(Name(b))));
                }
                if (a.VehicleId == b.VehicleId)
                {
                    clashes.Add(new ShiftClash(b.Id, at, Name(b), Texts.Current.VehicleOnTwoShifts(b.Vehicle.PlateNumber)));
                }
            }
        }
        return clashes.OrderBy(c => c.StartsAt).ToList();
    }
}
