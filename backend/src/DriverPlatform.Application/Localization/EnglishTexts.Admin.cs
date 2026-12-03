using System.Globalization;
using DriverPlatform.Domain.Enums;

namespace DriverPlatform.Application.Localization;

internal sealed partial class EnglishTexts
{
    public override string BookingStatusName(BookingStatus status) => status switch
    {
        BookingStatus.AwaitingPayment => "awaiting payment",
        BookingStatus.New => "to assign",
        BookingStatus.Assigned => "assigned",
        BookingStatus.PickedUp => "picked up",
        BookingStatus.Completed => "completed",
        _ => "cancelled",
    };
    public override string ShiftStatusName(AssignmentStatus status) => status switch
    {
        AssignmentStatus.Draft => "draft",
        AssignmentStatus.Sent => "sent to driver",
        AssignmentStatus.Seen => "seen by driver",
        AssignmentStatus.Confirmed => "confirmed",
        AssignmentStatus.Completed => "completed",
        _ => "cancelled",
    };
    public override string BookingStatusChange(BookingStatus from, BookingStatus to) =>
        $"A booking that is {BookingStatusName(from)} cannot become {BookingStatusName(to)}.";
    public override string ShiftStatusChange(AssignmentStatus from, AssignmentStatus to) =>
        $"A shift that is {ShiftStatusName(from)} cannot become {ShiftStatusName(to)}.";
    public override string ShiftLocked(AssignmentStatus status) => $"A shift that is {ShiftStatusName(status)} cannot be changed.";
    public override string SayWhyBookingCancelled => "Say why the booking is cancelled.";
    public override string SayWhyShiftCancelled => "Say why the shift is cancelled.";
    public override string AlreadyPickedUp => "The driver has already picked up a client on this shift.";
    public override string ChooseActiveDriver => "Choose an active driver.";
    public override string ChooseActiveVehicle => "Choose an active vehicle.";
    public override string ChooseBookings => "Choose one or more existing bookings.";
    public override string StartsBeforeEnds(string later, string earlier) => $"{later} starts before {earlier} ends.";
    public override string TightGap(int minutes, string earlier, string later) =>
        $"Only {minutes} min between {earlier} and {later}, plus the drive to the next pickup.";
    public override string MarkedNotAvailable => "Marked as not available";
    public override string OnAnotherShift => "Already on another shift at this time";
    public override string DriverOnTwoShifts(string driver) => $"{driver} is on two shifts at the same time.";
    public override string VehicleOnTwoShifts(string plate) => $"{plate} is in two shifts at the same time.";
    public override string AbsentOn(string reason, DateOnly date) => $"{reason} on {date:dd.MM.yyyy} (attendance calendar)";
    public override string NotEmployed => "Not employed on this date";
    public override string GiveBothTimes => "Give both the start and the end time, or neither for a whole day.";
    public override string GiveDateOrKm => "Give a date or an odometer reading.";
    public override string GiveNewDate => "Give the new expiry date.";
    public override string UnknownLanguage => "Choose Italian, English, German or French.";
    public override string MessageNotFound => "Message not found.";
    public override string MessageCannotBeResent => "This message cannot be sent again.";
    public override string StatementNotFound => "Statement not found.";
    public override string StatementEmpty => "No rides this month: there is nothing to issue.";
    public override string StatementAlreadyPaid => "The statement is already paid: undo the payment first.";
    public override string StatementNotIssued => "Issue the statement first.";
    public override string PartnerHasNoEmail => "The partner has no email address.";
    public override string StatementSendFailed(string reason) => "Could not send: " + reason;
    public override string StatementSubject(string number, string period) => $"Statement {number} – {period}";
    public override string StatementBody(string period, int rides, string amount, DateOnly due) =>
        $"please find attached the statement for {period}: {rides} rides, net amount due {amount}, by {due:dd.MM.yyyy}.";
    public override string RecordNotFound => "Not found. It may have been deleted already.";
    public override string AttendanceTypeInUse => "This kind is used in the calendar. Change those days first.";
    public override string RangeTooLong(int days) => $"Pick at most {days} days.";
    public override string ReportNeedsFilter => "Pick the driver, partner or vehicle (or a single day) this report is about.";
    public override string Report(ReportWord word) => word switch
    {
        ReportWord.ListTitle => "Services",
        ReportWord.DailyTitle => "Operations sheet",
        ReportWord.DriverTitle => "Driver report",
        ReportWord.PartnerTitle => "Partner statement",
        ReportWord.VehicleTitle => "Vehicle report",
        ReportWord.Period => "Period",
        ReportWord.Generated => "Generated",
        ReportWord.Date => "Date",
        ReportWord.Time => "Time",
        ReportWord.Reference => "Reference",
        ReportWord.Customer => "Customer",
        ReportWord.Route => "Route",
        ReportWord.Km => "km",
        ReportWord.Pax => "Pax",
        ReportWord.Vehicle => "Vehicle",
        ReportWord.Driver => "Driver",
        ReportWord.Status => "Status",
        ReportWord.Price => "Price",
        ReportWord.Pay => "Pay",
        ReportWord.Total => "Total",
        ReportWord.Rides => "Rides",
        ReportWord.Cancelled => "Cancelled",
        ReportWord.Distance => "Distance",
        ReportWord.Truncated => "More rides matched than fit in one report: narrow the search.",
        ReportWord.NotAssigned => "Not assigned yet",
        ReportWord.Flight => "Flight",
        ReportWord.Page => "Page",
        ReportWord.Filters => "Filters",
        ReportWord.Passengers => "Passengers",
        ReportWord.Class => "Class",
        ReportWord.StatementTitle => "Statement",
        ReportWord.Number => "Number",
        ReportWord.Issued => "Issued",
        ReportWord.DueBy => "Due by",
        ReportWord.Draft => "Draft – not issued yet",
        ReportWord.BilledTo => "Billed to",
        ReportWord.Commission => "Commission",
        ReportWord.NetDue => "Net amount due",
        ReportWord.NotCharged => "Cancelled rides are listed but not charged.",
        _ => word.ToString(),
    };

    public override string DocumentName(DriverDocumentType type) => type switch
    {
        DriverDocumentType.DrivingLicence => "Driving licence",
        DriverDocumentType.NccLicence => "NCC licence",
        DriverDocumentType.TaxiLicence => "Taxi licence",
        DriverDocumentType.ProfessionalCertificate => "Professional certificate (CAP/KB)",
        DriverDocumentType.Insurance => "Insurance",
        _ => "Criminal record",
    };
    public override string VehicleInsurance => "Insurance";
    public override string VehicleInspection => "Inspection (revisione)";
    public override string DocumentExpired(string document, DateOnly date) =>
        $"{document} expired on {date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}";
    public override string NoDrivingLicence => "No driving licence on file";
    public override string NoNccOrTaxiLicence => "No NCC or taxi licence on file";
    public override string NoInsuranceDate => "No insurance date on file";
    public override string NoInspectionDate => "No inspection date on file";

    public override string DriverNotFound => "Driver not found.";
    public override string PhoneTaken => "Another driver already has this phone number.";
    public override string VehicleNotFound => "Vehicle not found.";
    public override string PlateTaken => "Another vehicle already has this plate.";
    public override string VehicleHasShifts => "This vehicle has been on shifts, so it can't be deleted. Untick Active instead.";
    public override string DriverHasShifts => "This driver has shifts or reviews, so they can't be deleted. Untick Active instead.";
    public override string PhotoTooLarge => "The picture is larger than 700 KB.";
    public override string PhotoNotAnImage => "Choose a JPEG, PNG or WebP picture.";
    public override string BookingNotOnShift => "Put this booking on a shift first: pay goes to the shift's driver.";
    public override string ZoneNotFound => "Zone not found.";
    public override string ZoneRateOncePerCategory => "Each vehicle category can have only one zone price.";
    public override string ZoneRateOutOfRange => "Zone prices must be between 0 and 10,000 (base fee up to 1,000, price per km up to 100).";
    public override string ZoneRateNeeded => "Enter the zone price for at least one vehicle category, or choose Normal rates.";
    public override string PickCentre => "Pick the centre on the map and set a radius.";
    public override string PolygonOutsideServiceArea => "All points must be in the service area (Italy, France, Germany, Switzerland).";
    public override string MeetingPointNameAndAddress => "Name and address are required.";
    public override string PlaceMeetingPoint => "Pick the meeting point on the map.";
    public override string MeetingPointNamesUnique => "Meeting point names must be unique within the zone.";
    public override string SurchargeNotFound => "Surcharge not found.";
    public override string PickADay => "Pick at least one day.";
    public override string EnterBothDates => "Enter both dates.";
    public override string EndBeforeStart => "The end date is before the start date.";
    public override string EnterBothTimes => "Enter both times.";
    public override string SameStartAndEnd => "Start and end time are the same.";
    public override string PartnerNotFound => "Partner not found.";
    public override string HttpsOnly => "Use an https:// address.";
    public override string PaymentNotFound => "Payment not found.";
    public override string OnlyPaidRefundable => "Only paid payments can be refunded.";
    public override string RefundRange(string min, string max) => $"Refund between {min} and {max}.";
    public override string ApplicationNotFound => "Application not found.";

    public override string EmailTaken => "There is already an account with this email.";
    public override string LastAdmin => "This is the last active admin. Make someone else admin first.";
    public override string CannotDeactivateSelf => "You cannot deactivate your own account.";
    public override string UserNotFound => "User not found.";
    public override string PasswordTooShort(int length) => $"Use at least {length} characters; a short sentence is easy to remember.";
    public override string PasswordTooEasy => "This password is too easy to guess.";
    public override string CurrentPasswordWrong => "The current password is not correct.";
    public override string ChooseDifferentPassword => "Choose a different password.";
    public override string TwoFactorAlreadyOn => "Two-step sign-in is already on.";
    public override string TwoFactorStartAgain => "Start the setup again: the code could not be checked.";
    public override string TwoFactorWrongCode => "The code is not correct. Check the time on your phone and use the newest code.";
    public override string TwoFactorIsOff => "Two-step sign-in is off.";
    public override string TwoFactorSetUpFirst => "Set up two-step sign-in first.";
    public override string TwoFactorEmailFailed => "The email could not be sent. Use the code from your authenticator app.";
    public override string TwoFactorEmailSubject(string company) => $"Your sign-in code – {company}";
    public override string TwoFactorEmailBody(string firstName, string code, int minutes) =>
        $"Hello {firstName},\n\nyour sign-in code is {code}. It works for {minutes} minutes.\n\nIf you did not try to sign in, change your password: someone knows it.";
    public override string ContentKeyInvalid => "Unknown content key.";
    public override string SiteInMaintenance => "The website is under maintenance. Please try again shortly, or contact us by phone or email.";
    public override string ContentTooLong(int max) => $"Texts are at most {max} characters.";
    public override string TariffNotFound => "Tariff not found.";
    public override string LastTariff => "At least one tariff must stay on the site.";
    public override string TariffNameRequired => "Enter the tariff's name in English.";
    public override string AuthorRequired => "Enter who wrote the review.";
    public override string ReviewNotFound => "Review not found.";
    public override string ClientReviewLocked => "A client's own review cannot be changed; only reviews added by the office can.";
}
