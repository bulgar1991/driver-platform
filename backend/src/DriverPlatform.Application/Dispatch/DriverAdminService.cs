using DriverPlatform.Application.Abstractions;
using DriverPlatform.Application.Common;
using DriverPlatform.Application.DriverPortal;
using DriverPlatform.Application.Geo;
using DriverPlatform.Domain.Entities;
using DriverPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using DriverPlatform.Application.Localization;

namespace DriverPlatform.Application.Dispatch;

public interface IDriverAdminService
{
    Task<IReadOnlyList<DriverDto>> ListAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<DriverDto> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<DriverDto> CreateAsync(DriverRequest request, CancellationToken cancellationToken);
    Task<DriverDto> UpdateAsync(Guid id, DriverRequest request, CancellationToken cancellationToken);
    Task<DriverLinkResponse> GetLinkAsync(Guid id, CancellationToken cancellationToken);
    Task<DriverLinkResponse> RotateLinkAsync(Guid id, CancellationToken cancellationToken);
    /// <param name="includePay">Admins only: what the driver earns per ride and in the month.</param>
    Task<DriverRidesResponse> RidesAsync(Guid id, int year, int month, bool includePay, CancellationToken cancellationToken);
    Task<DriverDto> SetPhotoAsync(Guid id, byte[] data, CancellationToken cancellationToken);
    Task<DriverDto> RemovePhotoAsync(Guid id, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}

/// <summary>Drivers with shifts or reviews are deactivated, not deleted: those records keep pointing at them.</summary>
public sealed class DriverAdminService(IAppDbContext db, IDriverLinks links, IImageConverter images, IAuditLogger audit, TimeProvider clock) : IDriverAdminService
{
    public async Task<IReadOnlyList<DriverDto>> ListAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var drivers = await db.Drivers.AsNoTracking().Include(d => d.Documents)
            .Where(d => includeInactive || d.IsActive)
            .OrderBy(d => d.LastName).ThenBy(d => d.FirstName)
            .ToListAsync(cancellationToken);
        var stats = await StatsAsync(drivers.Select(d => d.Id).ToList(), cancellationToken);
        return drivers.Select(d => ToDto(d, stats.GetValueOrDefault(d.Id))).ToList();
    }

    public async Task<DriverDto> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await ToDtoAsync(await FindAsync(id, cancellationToken), cancellationToken);

    public async Task<DriverLinkResponse> GetLinkAsync(Guid id, CancellationToken cancellationToken)
    {
        var driver = await FindAsync(id, cancellationToken);
        var url = links.Url(driver);
        await db.SaveChangesAsync(cancellationToken);
        return new DriverLinkResponse(url);
    }

    public async Task<DriverLinkResponse> RotateLinkAsync(Guid id, CancellationToken cancellationToken)
    {
        var driver = await FindAsync(id, cancellationToken);
        var url = links.Rotate(driver);
        audit.Log("driver.link_rotated", nameof(Driver), id.ToString(), new { driver.LinkVersion });
        await db.SaveChangesAsync(cancellationToken);
        return new DriverLinkResponse(url);
    }

    private sealed record Stats(decimal? Rating, int RatingCount, int CompletedRides, int CancelledShifts);

    /// <summary>Business plan §7: client ratings, number of rides and cancellations per driver.</summary>
    private async Task<Dictionary<Guid, Stats>> StatsAsync(List<Guid> ids, CancellationToken cancellationToken)
    {
        var ratings = await db.Reviews.AsNoTracking()
            .Where(r => r.DriverId != null && ids.Contains(r.DriverId.Value) && r.Rating != null)
            .GroupBy(r => r.DriverId!.Value)
            .Select(g => new { DriverId = g.Key, Average = g.Average(r => (double)r.Rating!), Count = g.Count() })
            .ToListAsync(cancellationToken);
        var rides = await db.Bookings.AsNoTracking()
            .Where(b => b.Status == BookingStatus.Completed && b.Assignment != null && ids.Contains(b.Assignment.DriverId))
            .GroupBy(b => b.Assignment!.DriverId)
            .Select(g => new { DriverId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var cancelled = await db.Assignments.AsNoTracking()
            .Where(a => a.Status == AssignmentStatus.Cancelled && ids.Contains(a.DriverId))
            .GroupBy(a => a.DriverId)
            .Select(g => new { DriverId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return ids.ToDictionary(id => id, id =>
        {
            var r = ratings.FirstOrDefault(x => x.DriverId == id);
            return new Stats(
                r is null ? null : Math.Round((decimal)r.Average, 1),
                r?.Count ?? 0,
                rides.FirstOrDefault(x => x.DriverId == id)?.Count ?? 0,
                cancelled.FirstOrDefault(x => x.DriverId == id)?.Count ?? 0);
        });
    }

    private async Task<DriverDto> ToDtoAsync(Driver driver, CancellationToken cancellationToken) =>
        ToDto(driver, (await StatsAsync([driver.Id], cancellationToken)).GetValueOrDefault(driver.Id));

    public async Task<DriverDto> CreateAsync(DriverRequest request, CancellationToken cancellationToken)
    {
        await EnsureUniquePhoneAsync(request.Phone, null, cancellationToken);
        var driver = new Driver();
        Apply(driver, request);
        links.EnsureHash(driver);
        db.Drivers.Add(driver);

        audit.Log("driver.created", nameof(Driver), driver.Id.ToString(), new { request.FirstName, request.LastName });
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(driver, cancellationToken);
    }

    public async Task<DriverDto> UpdateAsync(Guid id, DriverRequest request, CancellationToken cancellationToken)
    {
        var driver = await FindAsync(id, cancellationToken);
        await EnsureUniquePhoneAsync(request.Phone, id, cancellationToken);
        Apply(driver, request);

        audit.Log("driver.updated", nameof(Driver), id.ToString(), new
        {
            request.IsActive,
            request.IsAvailable,
            Documents = request.Documents.Select(d => new { d.Type, d.ExpiresOn }),
        });
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(driver, cancellationToken);
    }

    /// <summary>Every ride on the driver's shifts with a pickup in that Italian calendar month.</summary>
    public async Task<DriverRidesResponse> RidesAsync(Guid id, int year, int month, bool includePay, CancellationToken cancellationToken)
    {
        if (!await db.Drivers.AnyAsync(d => d.Id == id, cancellationToken))
        {
            throw new NotFoundException(Texts.Current.DriverNotFound);
        }
        var (from, to) = OfficeTime.Month(year, month);

        var rides = await db.Bookings.AsNoTracking()
            .Where(b => b.Assignment != null && b.Assignment.DriverId == id && b.PickupAt >= from && b.PickupAt < to)
            .OrderBy(b => b.PickupAt)
            .Select(b => new
            {
                b.Id, b.Reference, b.PickupAt, PickupPoint = b.Pickup, Pickup = b.Pickup.Address, Dropoff = b.Dropoff.Address, b.DistanceKm,
                b.DurationMinutes, b.Status, b.Assignment!.Vehicle.PlateNumber,
                Vehicle = b.Assignment.Vehicle.Make + " " + b.Assignment.Vehicle.Model, b.TotalPrice, b.Currency, b.DriverPay,
            })
            .ToListAsync(cancellationToken);
        var list = rides.Select(r => new DriverRide(
            r.Id, r.Reference, RideTime.ToLocal(r.PickupAt, r.PickupPoint), r.Pickup, r.Dropoff, r.DistanceKm, r.DurationMinutes,
            r.Status, r.PlateNumber, r.Vehicle, r.TotalPrice, r.Currency, includePay ? r.DriverPay : null)).ToList();

        var completed = list.Where(r => r.Status == BookingStatus.Completed).ToList();
        return new DriverRidesResponse(
            year, month, list, completed.Count, completed.Sum(r => r.DistanceKm),
            includePay ? completed.Sum(r => r.DriverPay ?? 0) : null,
            includePay ? completed.Count(r => r.DriverPay is null) : null);
    }

    public async Task<DriverDto> SetPhotoAsync(Guid id, byte[] data, CancellationToken cancellationToken)
    {
        var driver = await FindAsync(id, cancellationToken);
        Photos.Remove(db, driver.PhotoId);
        driver.PhotoId = Photos.Add(db, images, data).Photo.Id;

        audit.Log("driver.photo_set", nameof(Driver), id.ToString(), new { data.Length });
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(driver, cancellationToken);
    }

    public async Task<DriverDto> RemovePhotoAsync(Guid id, CancellationToken cancellationToken)
    {
        var driver = await FindAsync(id, cancellationToken);
        Photos.Remove(db, driver.PhotoId);
        driver.PhotoId = null;

        audit.Log("driver.photo_removed", nameof(Driver), id.ToString());
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(driver, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var driver = await FindAsync(id, cancellationToken);
        if (await db.Assignments.AnyAsync(a => a.DriverId == id, cancellationToken)
            || await db.Reviews.AnyAsync(r => r.DriverId == id, cancellationToken))
        {
            throw new ConflictException(Texts.Current.DriverHasShifts);
        }
        Photos.Remove(db, driver.PhotoId);
        db.DriverDocuments.RemoveRange(driver.Documents);
        db.Drivers.Remove(driver);

        audit.Log("driver.deleted", nameof(Driver), id.ToString(), new { driver.FirstName, driver.LastName });
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Driver> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Drivers.Include(d => d.Documents).FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
        ?? throw new NotFoundException(Texts.Current.DriverNotFound);

    private async Task EnsureUniquePhoneAsync(string phone, Guid? exceptId, CancellationToken cancellationToken)
    {
        var normalized = NormalizePhone(phone);
        if (await db.Drivers.AnyAsync(d => d.Phone == normalized && d.Id != exceptId, cancellationToken))
        {
            throw new RequestValidationException("phone", Texts.Current.PhoneTaken);
        }
    }

    private void Apply(Driver driver, DriverRequest request)
    {
        driver.FirstName = request.FirstName.Trim();
        driver.LastName = request.LastName.Trim();
        driver.Phone = NormalizePhone(request.Phone);
        driver.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        driver.Languages = request.Languages.Select(l => l.Trim().ToLowerInvariant()).Where(l => l.Length > 0).Distinct().ToList();
        driver.PreferredAreas = request.PreferredAreas.Select(a => a.Trim()).Where(a => a.Length > 0).Distinct().ToList();
        driver.CommissionPercent = request.CommissionPercent;
        driver.IsActive = request.IsActive;
        driver.IsAvailable = request.IsAvailable;
        driver.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        if (request.LeftOn is { } left && request.HiredOn is { } hired && left < hired)
        {
            throw new RequestValidationException("leftOn", Texts.Current.EndBeforeStart);
        }
        driver.EmployeeNumber = Clean(request.EmployeeNumber);
        driver.TaxCode = Clean(request.TaxCode)?.ToUpperInvariant();
        driver.DateOfBirth = request.DateOfBirth;
        driver.PlaceOfBirth = Clean(request.PlaceOfBirth);
        driver.HiredOn = request.HiredOn;
        driver.LeftOn = request.LeftOn;
        driver.ContractType = request.ContractType;
        driver.MaxDrivingHours = request.MaxDrivingHours;
        driver.HourlyCost = request.HourlyCost;
        driver.JobFunction = Clean(request.JobFunction);
        driver.ExcludeFromAttendance = request.ExcludeFromAttendance;
        driver.Address = Clean(request.Address);
        driver.HomePhone = Clean(request.HomePhone);
        driver.NotifyBy = request.NotifyBy;

        // Documents are replaced as a list: kept by id, the others added or removed.
        var keep = request.Documents.Where(d => d.Id is not null).Select(d => d.Id!.Value).ToHashSet();
        foreach (var removed in driver.Documents.Where(d => !keep.Contains(d.Id)).ToList())
        {
            driver.Documents.Remove(removed);
            db.DriverDocuments.Remove(removed);
        }
        foreach (var input in request.Documents)
        {
            var document = input.Id is { } existingId ? driver.Documents.FirstOrDefault(d => d.Id == existingId) : null;
            if (document is null)
            {
                document = new DriverDocument { DriverId = driver.Id };
                driver.Documents.Add(document);
                db.DriverDocuments.Add(document);
            }
            document.Type = input.Type;
            document.Number = string.IsNullOrWhiteSpace(input.Number) ? null : input.Number.Trim();
            document.ExpiresOn = input.ExpiresOn;
        }
    }

    private DriverDto ToDto(Driver d, Stats? stats) => new(
        d.Id, d.FirstName, d.LastName, d.Phone, d.Email, d.Languages, d.PreferredAreas, d.CommissionPercent,
        d.IsActive, d.IsAvailable, d.Notes, d.PhotoId,
        d.Documents.OrderBy(x => x.Type).Select(x => new DriverDocumentDto { Id = x.Id, Type = x.Type, Number = x.Number, ExpiresOn = x.ExpiresOn }).ToList(),
        DocumentRules.AlertCount(DocumentRules.Dated(d), Today()),
        stats?.Rating,
        stats?.RatingCount ?? 0,
        stats?.CompletedRides ?? 0,
        stats?.CancelledShifts ?? 0,
        d.EmployeeNumber, d.TaxCode, d.DateOfBirth, d.PlaceOfBirth, d.HiredOn, d.LeftOn, d.ContractType, d.MaxDrivingHours,
        d.HourlyCost, d.JobFunction, d.ExcludeFromAttendance, d.Address, d.HomePhone, d.NotifyBy);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private DateOnly Today() => DateOnly.FromDateTime(OfficeTime.ToLocal(clock.GetUtcNow()));

    internal static string NormalizePhone(string phone) =>
        new(phone.Where(c => char.IsDigit(c) || c == '+').ToArray());
}
