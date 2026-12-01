using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using DriverPlatform.Application.Abstractions;
using DriverPlatform.Application.Common;
using DriverPlatform.Application.Dispatch;
using DriverPlatform.Application.Geo;
using DriverPlatform.Application.Notifications;
using DriverPlatform.Domain.Entities;
using DriverPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using DriverPlatform.Application.Localization;

namespace DriverPlatform.Application.Reviews;

public sealed record ReviewPage(string Reference, DateTime PickupAt, string From, string To, string DriverFirstName, bool Submitted);

public sealed record SubmitReviewRequest
{
    [Range(1, 5)]
    public int Rating { get; init; }
    [MaxLength(2000)]
    public string? Comment { get; init; }
    /// <summary>Opt-in: show this review on the website with the first name and last initial.</summary>
    public bool PublishConsent { get; init; }
}

/// <summary>A published review: first name and last initial only, never contact details or the route.</summary>
/// <param name="VehicleCategory">Empty when not known (a review added by hand without one).</param>
/// <param name="Photo">Picture URL, when the office added one.</param>
public sealed record Testimonial(string Author, int Rating, string Comment, DateOnly Date, string VehicleCategory, string? Photo = null);

/// <param name="ClientName">The client, or the author of a review added by hand.</param>
/// <param name="Published">Shown on the website (the client agreed, or the office chose it for its own).</param>
public sealed record ReviewDto(
    Guid Id,
    string? BookingReference,
    DateTime? PickupAt,
    Guid? DriverId,
    string? DriverName,
    string ClientName,
    int? Rating,
    string? Comment,
    NotificationChannel Channel,
    DateTimeOffset SentAt,
    DateTimeOffset? SubmittedAt,
    bool IsManual,
    bool Published,
    Guid? PhotoId,
    VehicleCategory? VehicleCategory);

/// <summary>A review the office writes in by hand (from Google, a call, an email…).</summary>
public sealed record ManualReviewRequest
{
    [Required, MaxLength(100)]
    public string AuthorName { get; init; } = "";
    [Range(1, 5)]
    public int Rating { get; init; }
    [MaxLength(2000)]
    public string? Comment { get; init; }
    /// <summary>When it was written; today when empty.</summary>
    public DateOnly? Date { get; init; }
    public Guid? DriverId { get; init; }
    public VehicleCategory? VehicleCategory { get; init; }
    /// <summary>Show it on the website (needs a comment).</summary>
    public bool Publish { get; init; }
}

public interface IReviewService
{
    /// <summary>After drop-off: creates the one-time review link and sends it. Needs Client and Assignment loaded.</summary>
    Task RequestAsync(Booking booking, CancellationToken cancellationToken);
    Task<ReviewPage> GetAsync(string token, CancellationToken cancellationToken);
    Task SubmitAsync(string token, SubmitReviewRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<ReviewDto>> ListAsync(Guid? driverId, int take, CancellationToken cancellationToken);
    Task<ReviewDto> CreateAsync(ManualReviewRequest request, CancellationToken cancellationToken);
    /// <summary>Only reviews added by hand can be changed or deleted; a client's own words stay as written.</summary>
    Task<ReviewDto> UpdateAsync(Guid id, ManualReviewRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
    Task<ReviewDto> SetPhotoAsync(Guid id, byte[] data, CancellationToken cancellationToken);
    Task<ReviewDto> RemovePhotoAsync(Guid id, CancellationToken cancellationToken);
    /// <summary>Good reviews whose authors agreed to publication, newest first.</summary>
    Task<IReadOnlyList<Testimonial>> TestimonialsAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Business plan §5 step 7: after "completed" the client gets a link by email (or WhatsApp when there
/// is no email) to rate the ride and the driver. The link works once and expires after 30 days.
/// </summary>
public sealed class ReviewService(
    IAppDbContext db,
    INotificationService notifications,
    IImageConverter images,
    IAuditLogger audit,
    IOptions<PaymentsOptions> site,
    TimeProvider clock) : IReviewService
{
    public static readonly TimeSpan LinkLifetime = TimeSpan.FromDays(30);

    public async Task RequestAsync(Booking booking, CancellationToken cancellationToken)
    {
        if (booking.Status != BookingStatus.Completed || booking.Assignment is null)
        {
            return;
        }
        if (booking.PartnerId is { } partnerId
            && await db.Partners.AnyAsync(p => p.Id == partnerId && !p.NotifyPassengers, cancellationToken))
        {
            return;
        }
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.BookingId == booking.Id, cancellationToken);
        if (review is not null)
        {
            // One request per ride; a completed ride is not asked twice.
            return;
        }

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var now = clock.GetUtcNow();
        var channel = string.IsNullOrEmpty(booking.Client.Email) ? NotificationChannel.WhatsApp : NotificationChannel.Email;
        db.Reviews.Add(new Review
        {
            BookingId = booking.Id,
            DriverId = booking.Assignment.DriverId,
            TokenHash = Hash(token),
            Channel = channel,
            SentAt = now,
            ExpiresAt = now + LinkLifetime,
        });
        await db.SaveChangesAsync(cancellationToken);

        await notifications.SendReviewRequestAsync(
            booking, $"{SiteLanguages.BaseUrl(site.Value.FrontendBaseUrl, booking.Client.Language)}/review/{token}", channel, cancellationToken);
    }

    public async Task<ReviewPage> GetAsync(string token, CancellationToken cancellationToken)
    {
        var review = await FindAsync(token, cancellationToken);
        var b = review.Booking!;
        return new ReviewPage(
            b.Reference,
            RideTime.ToLocal(b.PickupAt, b.Pickup),
            b.PickupMeetingPoint?.Name ?? b.Pickup.Address,
            b.DropoffMeetingPoint?.Name ?? b.Dropoff.Address,
            review.Driver!.FirstName,
            review.SubmittedAt is not null);
    }

    public async Task SubmitAsync(string token, SubmitReviewRequest request, CancellationToken cancellationToken)
    {
        var review = await FindAsync(token, cancellationToken);
        if (review.SubmittedAt is not null)
        {
            throw new ConflictException(Texts.Current.AlreadyRated);
        }
        review.Rating = request.Rating;
        review.Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        review.PublishConsent = request.PublishConsent && review.Comment is not null;
        review.SubmittedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ReviewDto>> ListAsync(Guid? driverId, int take, CancellationToken cancellationToken)
    {
        var reviews = await Query()
            .AsNoTracking()
            .Where(r => driverId == null || r.DriverId == driverId)
            .OrderByDescending(r => r.SentAt)
            .Take(Math.Clamp(take, 1, 500))
            .ToListAsync(cancellationToken);
        return reviews.Select(ToDto).ToList();
    }

    public async Task<ReviewDto> CreateAsync(ManualReviewRequest request, CancellationToken cancellationToken)
    {
        var review = new Review
        {
            IsManual = true,
            // Never reachable as a link: a random value only keeps the column unique.
            TokenHash = Hash(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))),
        };
        await ApplyAsync(review, request, cancellationToken);
        db.Reviews.Add(review);
        audit.Log("review.added", nameof(Review), review.Id.ToString(), new { review.AuthorName, review.Rating });
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(await FindByIdAsync(review.Id, cancellationToken));
    }

    public async Task<ReviewDto> UpdateAsync(Guid id, ManualReviewRequest request, CancellationToken cancellationToken)
    {
        var review = await ManualAsync(id, cancellationToken);
        await ApplyAsync(review, request, cancellationToken);
        audit.Log("review.changed", nameof(Review), id.ToString(), new { review.AuthorName, review.Rating });
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(await FindByIdAsync(id, cancellationToken));
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var review = await ManualAsync(id, cancellationToken);
        Photos.Remove(db, review.PhotoId);
        db.Reviews.Remove(review);
        audit.Log("review.deleted", nameof(Review), id.ToString(), new { review.AuthorName });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ReviewDto> SetPhotoAsync(Guid id, byte[] data, CancellationToken cancellationToken)
    {
        var review = await ManualAsync(id, cancellationToken);
        Photos.Remove(db, review.PhotoId);
        review.PhotoId = Photos.Add(db, images, data).Photo.Id;
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(await FindByIdAsync(id, cancellationToken));
    }

    public async Task<ReviewDto> RemovePhotoAsync(Guid id, CancellationToken cancellationToken)
    {
        var review = await ManualAsync(id, cancellationToken);
        Photos.Remove(db, review.PhotoId);
        review.PhotoId = null;
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(await FindByIdAsync(id, cancellationToken));
    }

    private async Task ApplyAsync(Review review, ManualReviewRequest request, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var author = request.AuthorName.Trim();
        if (author.Length == 0)
        {
            errors["authorName"] = [Texts.Current.AuthorRequired];
        }
        if (request.DriverId is { } driverId && !await db.Drivers.AnyAsync(d => d.Id == driverId, cancellationToken))
        {
            errors["driverId"] = [Texts.Current.DriverNotFound];
        }
        var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
        var today = DateOnly.FromDateTime(OfficeTime.ToLocal(clock.GetUtcNow()));
        var date = request.Date is { } d && d <= today ? d : today;
        var at = OfficeTime.ToUtc(date.ToDateTime(new TimeOnly(12, 0)))!.Value;

        review.AuthorName = author;
        review.Rating = request.Rating;
        review.Comment = comment;
        review.DriverId = request.DriverId;
        review.VehicleCategory = request.VehicleCategory;
        review.PublishConsent = request.Publish && comment is not null;
        review.SentAt = at;
        review.SubmittedAt = at;
        review.ExpiresAt = at;
    }

    private IQueryable<Review> Query() => db.Reviews
        .Include(r => r.Booking).ThenInclude(b => b!.Client)
        .Include(r => r.Driver);

    private async Task<Review> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await Query().FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
        ?? throw new NotFoundException(Texts.Current.ReviewNotFound);

    private async Task<Review> ManualAsync(Guid id, CancellationToken cancellationToken)
    {
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException(Texts.Current.ReviewNotFound);
        if (!review.IsManual)
        {
            throw new ConflictException(Texts.Current.ClientReviewLocked);
        }
        return review;
    }

    private static ReviewDto ToDto(Review r) => new(
        r.Id,
        r.Booking?.Reference,
        r.Booking is { } b ? RideTime.ToLocal(b.PickupAt, b.Pickup) : null,
        r.DriverId,
        r.Driver is { } d ? $"{d.FirstName} {d.LastName}" : null,
        r.Booking is { } booking ? $"{booking.Client.FirstName} {booking.Client.LastName}" : r.AuthorName ?? "",
        r.Rating, r.Comment, r.Channel, r.SentAt, r.SubmittedAt,
        r.IsManual, r.PublishConsent, r.PhotoId, r.VehicleCategory ?? r.Booking?.VehicleCategory);

    public async Task<IReadOnlyList<Testimonial>> TestimonialsAsync(CancellationToken cancellationToken)
    {
        // The office's own picks (added by hand) are shown whatever the stars; clients' only from 4 up.
        var reviews = await db.Reviews.AsNoTracking()
            .Include(r => r.Booking).ThenInclude(b => b!.Client)
            .Where(r => r.PublishConsent && r.Comment != null && r.SubmittedAt != null && (r.IsManual || r.Rating >= 4))
            .OrderByDescending(r => r.SubmittedAt)
            .Take(12)
            .ToListAsync(cancellationToken);
        return reviews.Select(r => new Testimonial(
            r.Booking is { } b ? $"{b.Client.FirstName} {Initial(b.Client.LastName)}".Trim() : r.AuthorName ?? "",
            r.Rating!.Value,
            r.Comment!,
            DateOnly.FromDateTime(OfficeTime.ToLocal(r.SubmittedAt!.Value)),
            (r.VehicleCategory ?? r.Booking?.VehicleCategory)?.ToString() ?? "",
            r.PhotoId is { } photo ? $"/api/photos/{photo}" : null)).ToList();
    }

    private static string Initial(string lastName) => lastName.Length > 0 ? $"{char.ToUpperInvariant(lastName[0])}." : "";

    /// <summary>Unknown and expired links give the same answer.</summary>
    private async Task<Review> FindAsync(string token, CancellationToken cancellationToken)
    {
        var hash = Hash(token);
        var review = await db.Reviews
            .Include(r => r.Booking)
            .Include(r => r.Driver)
            .FirstOrDefaultAsync(r => r.TokenHash == hash, cancellationToken);
        if (review is null || (review.SubmittedAt is null && review.ExpiresAt < clock.GetUtcNow()))
        {
            throw new NotFoundException(Texts.Current.ReviewLinkInvalid);
        }
        return review;
    }

    private static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
