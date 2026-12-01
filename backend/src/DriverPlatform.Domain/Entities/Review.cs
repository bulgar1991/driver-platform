using DriverPlatform.Domain.Common;
using DriverPlatform.Domain.Enums;

namespace DriverPlatform.Domain.Entities;

/// <summary>Sent after drop-off (the link works once), or written in by the office (<see cref="IsManual"/>).</summary>
public class Review : Entity
{
    /// <summary>Null for a review the office added by hand.</summary>
    public Guid? BookingId { get; set; }
    public Booking? Booking { get; set; }
    public Guid? DriverId { get; set; }
    public Driver? Driver { get; set; }
    public string TokenHash { get; set; } = "";
    public NotificationChannel Channel { get; set; }
    public int? Rating { get; set; }
    public string? Comment { get; set; }
    /// <summary>The client agreed that the rating and comment appear on the website with their first name.</summary>
    public bool PublishConsent { get; set; }
    public DateTimeOffset SentAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    /// <summary>Added by the office (from Google, TripAdvisor, a phone call…), not through the client's link.</summary>
    public bool IsManual { get; set; }
    /// <summary>Who wrote it, for a review added by hand.</summary>
    public string? AuthorName { get; set; }
    /// <summary>A picture shown with the review on the website (GET /api/photos/{id}).</summary>
    public Guid? PhotoId { get; set; }
    /// <summary>The car class shown under the author, for a review added by hand.</summary>
    public VehicleCategory? VehicleCategory { get; set; }
}
