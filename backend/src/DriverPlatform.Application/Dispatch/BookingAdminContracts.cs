using System.ComponentModel.DataAnnotations;
using DriverPlatform.Domain.Enums;
using DriverPlatform.Domain.ValueObjects;

namespace DriverPlatform.Application.Dispatch;

public sealed record BookingQuery
{
    /// <summary>Italian dates, inclusive.</summary>
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public BookingStatus? Status { get; init; }
    /// <summary>Paid or partner bookings not in a shift yet.</summary>
    public bool Unassigned { get; init; }
    /// <summary>Only rides whose pickup time has not passed yet.</summary>
    public bool Upcoming { get; init; }
    /// <summary>Also list bookings still waiting for the client's payment (hidden by default).</summary>
    public bool IncludeUnpaid { get; init; }
    [MaxLength(100)]
    public string? Search { get; init; }
    [Range(1, 10_000)]
    public int Page { get; init; } = 1;
    [Range(1, 200)]
    public int PageSize { get; init; } = 50;
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record BookingListItem(
    Guid Id,
    string Reference,
    BookingStatus Status,
    BookingSource Source,
    DateTime PickupAt,
    string PickupLabel,
    string DropoffLabel,
    string ClientName,
    string ClientPhone,
    int Passengers,
    int LargeLuggage,
    int SmallLuggage,
    int ChildSeats,
    VehicleCategory VehicleCategory,
    decimal DistanceKm,
    int DurationMinutes,
    decimal TotalPrice,
    string? FlightNumber,
    Guid? AssignmentId,
    string? DriverName,
    string? VehiclePlate,
    bool IsReturnLeg,
    /// <summary>The partner or Booking that sent the booking; null for the website.</summary>
    string? PartnerName);

public sealed record BookingDetail(
    Guid Id,
    string Reference,
    BookingStatus Status,
    BookingSource Source,
    DateTime PickupAt,
    GeoPoint Pickup,
    GeoPoint Dropoff,
    MeetingPoint? PickupMeetingPoint,
    MeetingPoint? DropoffMeetingPoint,
    int Passengers,
    int LargeLuggage,
    int SmallLuggage,
    IReadOnlyList<ChildSeatRequest> ChildSeats,
    string? FlightNumber,
    /// <summary>As on the ticket: the airport's local time.</summary>
    DateTime? FlightDepartsAt,
    DateTime? FlightLandsAt,
    bool NameSign,
    string? NameSignText,
    string? ClientNotes,
    string? InternalNotes,
    VehicleCategory VehicleCategory,
    decimal DistanceKm,
    int DurationMinutes,
    decimal TotalPrice,
    string Currency,
    IReadOnlyList<PriceLine> PriceLines,
    BookingClient Client,
    PaymentStatus? PaymentStatus,
    Guid? AssignmentId,
    string? DriverName,
    string? VehiclePlate,
    string? LinkedReference,
    string? CancellationReason,
    DateTimeOffset CreatedAt,
    string? PartnerName,
    string? ExternalReference,
    /// <summary>The latest payment: how and whether it was paid.</summary>
    Guid? PaymentId = null,
    PaymentMethod? PaymentMethod = null,
    bool CollectOnBoard = false);

/// <param name="NotesForDriver">Kept on the client, so they follow every booking of theirs.</param>
/// <param name="Rides">All of the client's bookings, this one included.</param>
public sealed record BookingClient(string Name, string? Email, string Phone, string Language, string? NotesForDriver, int Rides);

public sealed record BookingStatusRequest
{
    public BookingStatus Status { get; init; }
    [MaxLength(300)]
    public string? Reason { get; init; }
}

public sealed record BookingFlightRequest
{
    [MaxLength(16), RegularExpression("^[A-Za-z0-9 ]{2,16}$")]
    public string? FlightNumber { get; init; }
    /// <summary>As on the ticket: the airport's local time, without an offset.</summary>
    public DateTime? FlightDepartsAt { get; init; }
    public DateTime? FlightLandsAt { get; init; }
}

public sealed record ClientNotesRequest
{
    [MaxLength(1000)]
    public string? NotesForDriver { get; init; }
}

public sealed record BookingNotesRequest
{
    [MaxLength(2000)]
    public string? InternalNotes { get; init; }
}
