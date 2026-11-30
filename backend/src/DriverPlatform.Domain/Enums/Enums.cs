namespace DriverPlatform.Domain.Enums;

public enum StaffRole
{
    Admin,
    Dispatcher,
}


public enum BookingSource
{
    Website,
    Booking,
    Partner,
    /// <summary>Entered by the office (phone, WhatsApp, email).</summary>
    Office,
}

public enum BookingStatus
{
    /// <summary>Created on the website, waiting for payment.</summary>
    AwaitingPayment,
    /// <summary>Paid or received from a partner; waiting for the dispatcher.</summary>
    New,
    Assigned,
    PickedUp,
    Completed,
    Cancelled,
}

public enum PaymentMethod
{
    /// <summary>Online, through Stripe.</summary>
    Card,
    PayPal,
    /// <summary>Paid to the driver at the ride.</summary>
    CashOnBoard,
    CardOnBoard,
    /// <summary>Paid at the office.</summary>
    CashAtOffice,
    BankTransfer,
    /// <summary>The partner collected it from the client.</summary>
    PaidByPartner,
    /// <summary>On a later invoice (monthly statement and the like).</summary>
    FollowingInvoice,
    Other,
}

public enum PaymentStatus
{
    Pending,
    Succeeded,
    Failed,
    Refunded,
    PartiallyRefunded,
}

public enum InvoiceType
{
    Invoice,
    CreditNote,
}

public enum InvoiceStatus
{
    Issued,
    Sent,
    Cancelled,
}

public enum AssignmentStatus
{
    Draft,
    Sent,
    Seen,
    Confirmed,
    Completed,
    Cancelled,
}

public enum DriverDocumentType
{
    DrivingLicence,
    NccLicence,
    TaxiLicence,
    ProfessionalCertificate,
    Insurance,
    CriminalRecord,
}

public enum ZoneType
{
    /// <summary>No car access (e.g. historic centre of Venice); pickup moves to a meeting point.</summary>
    NoCarAccess,
    /// <summary>Zona a traffico limitato: fees or restrictions apply.</summary>
    LimitedTraffic,
    Airport,
    TrainStation,
    Port,
}

/// <summary>How rides starting or ending in a zone are priced.</summary>
public enum ZonePricing
{
    /// <summary>The normal rates (Pricing page).</summary>
    Standard,
    /// <summary>One price per vehicle category, whatever the distance (up to an optional limit).</summary>
    FixedPrice,
    /// <summary>The zone's own base fee and price per km instead of the normal ones.</summary>
    PerKm,
}

public enum ZoneShape
{
    Circle,
    Polygon,
}

public enum SurchargeKind
{
    DaysOfWeek,
    DateRange,
    TimeOfDay,
}

public enum ExtraType
{
    ChildSeat,
    ExtraLuggage,
    NameSign,
}

public enum ChildSeatGroup
{
    /// <summary>Group 0+, 0–13 kg.</summary>
    Infant,
    /// <summary>Group 1, 9–18 kg.</summary>
    Toddler,
    /// <summary>Group 2/3, 15–36 kg.</summary>
    Booster,
}

public enum NotificationChannel
{
    Email,
    WhatsApp,
    Sms,
}

public enum PriceLineKind
{
    /// <summary>Base fee + km × rate.</summary>
    Fare,
    Surcharge,
    /// <summary>Return-trip discount (negative amount).</summary>
    Discount,
    ZoneFee,
    Extra,
}

public enum NotificationKind
{
    /// <summary>Driver: a new shift with the personal link.</summary>
    DriverShift,
    /// <summary>Driver: an assigned shift was changed or cancelled.</summary>
    DriverShiftChanged,
    /// <summary>Client: the driver's name, phone and car.</summary>
    ClientDriverDetails,
    /// <summary>Client: the one-time review link after drop-off.</summary>
    ReviewRequest,
    /// <summary>Client: payment confirmed, with the invoice attached.</summary>
    BookingConfirmation,
    /// <summary>Client: a refund or cancellation, with the credit note attached.</summary>
    BookingRefund,
    /// <summary>Partner: the monthly statement, PDF attached.</summary>
    PartnerStatement,
    /// <summary>Driver: a ride of theirs was closed as completed.</summary>
    DriverRideCompleted,
}

public enum NotificationStatus
{
    Sent,
    Failed,
    /// <summary>No address for this channel (e.g. a driver without email).</summary>
    Skipped,
}

public enum PartnerKind
{
    /// <summary>Agencies, hotels, cruise companies… Bookings get source "Partner".</summary>
    Company,
    /// <summary>Booking.com: bookings get source "Booking".</summary>
    Booking,
}

public enum DriverLicenceKind
{
    /// <summary>Noleggio con conducente.</summary>
    Ncc,
    Taxi,
    /// <summary>Professional licence (CAP/KB) but no NCC or taxi licence yet.</summary>
    ProfessionalOnly,
}

public enum DriverApplicationStatus
{
    New,
    Contacted,
    Accepted,
    Rejected,
}

public enum DriverContractType
{
    Employee,
    FixedTerm,
    Freelance,
    Agency,
}

/// <summary>Where shift messages go: WhatsApp and email (email only when an address is on file), or just one.</summary>
public enum DriverNotify
{
    WhatsAppAndEmail,
    WhatsApp,
    Email,
}
