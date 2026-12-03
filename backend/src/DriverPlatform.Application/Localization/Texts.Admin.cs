using DriverPlatform.Domain.Enums;

namespace DriverPlatform.Application.Localization;

/// <summary>What the staff read from the backend in the admin panel: errors, warnings, document names.</summary>
public abstract partial class Texts
{
    public abstract string BookingStatusName(BookingStatus status);
    public abstract string ShiftStatusName(AssignmentStatus status);
    public abstract string BookingStatusChange(BookingStatus from, BookingStatus to);
    public abstract string ShiftStatusChange(AssignmentStatus from, AssignmentStatus to);
    public abstract string ShiftLocked(AssignmentStatus status);
    public abstract string SayWhyBookingCancelled { get; }
    public abstract string SayWhyShiftCancelled { get; }
    public abstract string AlreadyPickedUp { get; }
    public abstract string ChooseActiveDriver { get; }
    public abstract string ChooseActiveVehicle { get; }
    public abstract string ChooseBookings { get; }
    public abstract string StartsBeforeEnds(string later, string earlier);
    public abstract string TightGap(int minutes, string earlier, string later);
    public abstract string MarkedNotAvailable { get; }
    public abstract string OnAnotherShift { get; }
    public abstract string DriverOnTwoShifts(string driver);
    public abstract string VehicleOnTwoShifts(string plate);
    public abstract string AbsentOn(string reason, DateOnly date);
    public abstract string NotEmployed { get; }
    public abstract string GiveBothTimes { get; }
    public abstract string GiveDateOrKm { get; }
    public abstract string GiveNewDate { get; }
    public abstract string UnknownLanguage { get; }
    public abstract string MessageNotFound { get; }
    public abstract string MessageCannotBeResent { get; }
    public abstract string StatementNotFound { get; }
    public abstract string StatementEmpty { get; }
    public abstract string StatementAlreadyPaid { get; }
    public abstract string StatementNotIssued { get; }
    public abstract string PartnerHasNoEmail { get; }
    public abstract string StatementSendFailed(string reason);
    public abstract string StatementSubject(string number, string period);
    public abstract string StatementBody(string period, int rides, string amount, DateOnly due);
    public abstract string RecordNotFound { get; }
    public abstract string AttendanceTypeInUse { get; }
    public abstract string RangeTooLong(int days);
    public abstract string ReportNeedsFilter { get; }
    public abstract string Report(ReportWord word);

    public abstract string DocumentName(DriverDocumentType type);
    public abstract string VehicleInsurance { get; }
    public abstract string VehicleInspection { get; }
    public abstract string DocumentExpired(string document, DateOnly date);
    public abstract string NoDrivingLicence { get; }
    public abstract string NoNccOrTaxiLicence { get; }
    public abstract string NoInsuranceDate { get; }
    public abstract string NoInspectionDate { get; }

    public abstract string DriverNotFound { get; }
    public abstract string PhoneTaken { get; }
    public abstract string VehicleNotFound { get; }
    public abstract string PlateTaken { get; }
    public abstract string VehicleHasShifts { get; }
    public abstract string DriverHasShifts { get; }
    public abstract string PhotoTooLarge { get; }
    public abstract string PhotoNotAnImage { get; }
    public abstract string BookingNotOnShift { get; }
    public abstract string ZoneNotFound { get; }
    public abstract string ZoneRateOncePerCategory { get; }
    public abstract string ZoneRateOutOfRange { get; }
    public abstract string ZoneRateNeeded { get; }
    public abstract string PickCentre { get; }
    public abstract string PolygonOutsideServiceArea { get; }
    public abstract string MeetingPointNameAndAddress { get; }
    public abstract string PlaceMeetingPoint { get; }
    public abstract string MeetingPointNamesUnique { get; }
    public abstract string SurchargeNotFound { get; }
    public abstract string PickADay { get; }
    public abstract string EnterBothDates { get; }
    public abstract string EndBeforeStart { get; }
    public abstract string EnterBothTimes { get; }
    public abstract string SameStartAndEnd { get; }
    public abstract string PartnerNotFound { get; }
    public abstract string HttpsOnly { get; }
    public abstract string PaymentNotFound { get; }
    public abstract string OnlyPaidRefundable { get; }
    public abstract string RefundRange(string min, string max);
    public abstract string ApplicationNotFound { get; }

    public abstract string EmailTaken { get; }
    public abstract string LastAdmin { get; }
    public abstract string CannotDeactivateSelf { get; }
    public abstract string UserNotFound { get; }
    public abstract string PasswordTooShort(int length);
    public abstract string PasswordTooEasy { get; }
    public abstract string CurrentPasswordWrong { get; }
    public abstract string ChooseDifferentPassword { get; }
    public abstract string TwoFactorAlreadyOn { get; }
    public abstract string TwoFactorStartAgain { get; }
    public abstract string TwoFactorWrongCode { get; }
    public abstract string TwoFactorIsOff { get; }
    public abstract string TwoFactorSetUpFirst { get; }
    public abstract string TwoFactorEmailFailed { get; }
    public abstract string TwoFactorEmailSubject(string company);
    public abstract string TwoFactorEmailBody(string firstName, string code, int minutes);
    public abstract string ContentKeyInvalid { get; }
    public abstract string SiteInMaintenance { get; }
    public abstract string ContentTooLong(int max);
    public abstract string TariffNotFound { get; }
    public abstract string LastTariff { get; }
    public abstract string TariffNameRequired { get; }
    public abstract string AuthorRequired { get; }
    public abstract string ReviewNotFound { get; }
    public abstract string ClientReviewLocked { get; }
}
