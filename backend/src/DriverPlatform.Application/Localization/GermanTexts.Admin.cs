using DriverPlatform.Domain.Enums;

namespace DriverPlatform.Application.Localization;

internal sealed partial class GermanTexts
{
    public override string BookingStatusName(BookingStatus status) => status switch
    {
        BookingStatus.AwaitingPayment => "„Zahlung ausstehend“",
        BookingStatus.New => "„zuzuweisen“",
        BookingStatus.Assigned => "„zugewiesen“",
        BookingStatus.PickedUp => "„abgeholt“",
        BookingStatus.Completed => "„abgeschlossen“",
        _ => "„storniert“",
    };
    public override string ShiftStatusName(AssignmentStatus status) => status switch
    {
        AssignmentStatus.Draft => "„Entwurf“",
        AssignmentStatus.Sent => "„an Fahrer gesendet“",
        AssignmentStatus.Seen => "„vom Fahrer gesehen“",
        AssignmentStatus.Confirmed => "„bestätigt“",
        AssignmentStatus.Completed => "„abgeschlossen“",
        _ => "„storniert“",
    };
    public override string BookingStatusChange(BookingStatus from, BookingStatus to) =>
        $"Eine Buchung mit Status {BookingStatusName(from)} kann nicht zu {BookingStatusName(to)} wechseln.";
    public override string ShiftStatusChange(AssignmentStatus from, AssignmentStatus to) =>
        $"Eine Schicht mit Status {ShiftStatusName(from)} kann nicht zu {ShiftStatusName(to)} wechseln.";
    public override string ShiftLocked(AssignmentStatus status) => $"Eine Schicht mit Status {ShiftStatusName(status)} kann nicht geändert werden.";
    public override string SayWhyBookingCancelled => "Geben Sie an, warum die Buchung storniert wird.";
    public override string SayWhyShiftCancelled => "Geben Sie an, warum die Schicht storniert wird.";
    public override string AlreadyPickedUp => "Der Fahrer hat in dieser Schicht bereits einen Kunden abgeholt.";
    public override string ChooseActiveDriver => "Wählen Sie einen aktiven Fahrer.";
    public override string ChooseActiveVehicle => "Wählen Sie ein aktives Fahrzeug.";
    public override string ChooseBookings => "Wählen Sie eine oder mehrere bestehende Buchungen.";
    public override string StartsBeforeEnds(string later, string earlier) => $"{later} beginnt, bevor {earlier} endet.";
    public override string TightGap(int minutes, string earlier, string later) =>
        $"Nur {minutes} Min. zwischen {earlier} und {later}, plus die Fahrt zur nächsten Abholung.";
    public override string MarkedNotAvailable => "Als nicht verfügbar markiert";
    public override string OnAnotherShift => "Zu dieser Zeit bereits in einer anderen Schicht";
    public override string DriverOnTwoShifts(string driver) => $"{driver} hat zwei Schichten zur gleichen Zeit.";
    public override string VehicleOnTwoShifts(string plate) => $"{plate} ist zur gleichen Zeit in zwei Schichten.";
    public override string AbsentOn(string reason, DateOnly date) => $"{reason} am {date:dd.MM.yyyy} (Anwesenheitskalender)";
    public override string NotEmployed => "An diesem Datum nicht beschäftigt";
    public override string GiveBothTimes => "Geben Sie Beginn und Ende an, oder keines von beiden für einen ganzen Tag.";
    public override string GiveDateOrKm => "Geben Sie ein Datum oder einen Kilometerstand an.";
    public override string GiveNewDate => "Geben Sie das neue Ablaufdatum an.";
    public override string UnknownLanguage => "Wählen Sie Italienisch, Englisch, Deutsch oder Französisch.";
    public override string MessageNotFound => "Nachricht nicht gefunden.";
    public override string MessageCannotBeResent => "Diese Nachricht kann nicht erneut gesendet werden.";
    public override string StatementNotFound => "Abrechnung nicht gefunden.";
    public override string StatementEmpty => "Keine Fahrten in diesem Monat: nichts auszustellen.";
    public override string StatementAlreadyPaid => "Die Abrechnung ist bereits bezahlt: zuerst die Zahlung rückgängig machen.";
    public override string StatementNotIssued => "Stellen Sie die Abrechnung zuerst aus.";
    public override string PartnerHasNoEmail => "Der Partner hat keine E-Mail-Adresse.";
    public override string StatementSendFailed(string reason) => "Senden fehlgeschlagen: " + reason;
    public override string StatementSubject(string number, string period) => $"Abrechnung {number} – {period}";
    public override string StatementBody(string period, int rides, string amount, DateOnly due) =>
        $"anbei die Abrechnung für {period}: {rides} Fahrten, zu zahlender Nettobetrag {amount}, fällig am {due:dd.MM.yyyy}.";
    public override string RecordNotFound => "Nicht gefunden. Vielleicht wurde es bereits gelöscht.";
    public override string AttendanceTypeInUse => "Diese Art wird im Kalender verwendet. Ändern Sie zuerst diese Tage.";
    public override string RangeTooLong(int days) => $"Wählen Sie höchstens {days} Tage.";
    public override string ReportNeedsFilter => "Wählen Sie Fahrer, Partner oder Fahrzeug (oder einen einzelnen Tag) für diesen Bericht.";
    public override string Report(ReportWord word) => word switch
    {
        ReportWord.ListTitle => "Fahrten",
        ReportWord.DailyTitle => "Einsatzplan",
        ReportWord.DriverTitle => "Fahrerbericht",
        ReportWord.PartnerTitle => "Partnerabrechnung",
        ReportWord.VehicleTitle => "Fahrzeugbericht",
        ReportWord.Period => "Zeitraum",
        ReportWord.Generated => "Erstellt",
        ReportWord.Date => "Datum",
        ReportWord.Time => "Zeit",
        ReportWord.Reference => "Referenz",
        ReportWord.Customer => "Kunde",
        ReportWord.Route => "Strecke",
        ReportWord.Km => "km",
        ReportWord.Pax => "Pers.",
        ReportWord.Vehicle => "Fahrzeug",
        ReportWord.Driver => "Fahrer",
        ReportWord.Status => "Status",
        ReportWord.Price => "Preis",
        ReportWord.Pay => "Lohn",
        ReportWord.Total => "Total",
        ReportWord.Rides => "Fahrten",
        ReportWord.Cancelled => "Storniert",
        ReportWord.Distance => "Distanz",
        ReportWord.Truncated => "Mehr Fahrten gefunden, als in einen Bericht passen: Suche eingrenzen.",
        ReportWord.NotAssigned => "Noch nicht zugewiesen",
        ReportWord.Flight => "Flug",
        ReportWord.Page => "Seite",
        ReportWord.Filters => "Filter",
        ReportWord.Passengers => "Fahrgäste",
        ReportWord.Class => "Klasse",
        ReportWord.StatementTitle => "Abrechnung",
        ReportWord.Number => "Nummer",
        ReportWord.Issued => "Ausgestellt",
        ReportWord.DueBy => "Fällig am",
        ReportWord.Draft => "Entwurf – noch nicht ausgestellt",
        ReportWord.BilledTo => "Rechnungsempfänger",
        ReportWord.Commission => "Provision",
        ReportWord.NetDue => "Zu zahlender Nettobetrag",
        ReportWord.NotCharged => "Stornierte Fahrten sind aufgeführt, werden aber nicht berechnet.",
        _ => word.ToString(),
    };

    public override string DocumentName(DriverDocumentType type) => type switch
    {
        DriverDocumentType.DrivingLicence => "Führerschein",
        DriverDocumentType.NccLicence => "NCC-Lizenz",
        DriverDocumentType.TaxiLicence => "Taxilizenz",
        DriverDocumentType.ProfessionalCertificate => "Berufsbescheinigung (CAP/KB)",
        DriverDocumentType.Insurance => "Versicherung",
        _ => "Führungszeugnis",
    };
    public override string VehicleInsurance => "Versicherung";
    public override string VehicleInspection => "Hauptuntersuchung (revisione)";
    public override string DocumentExpired(string document, DateOnly date) => $"{document} abgelaufen am {date.ToString("dd.MM.yyyy", Culture)}";
    public override string NoDrivingLicence => "Kein Führerschein hinterlegt";
    public override string NoNccOrTaxiLicence => "Keine NCC- oder Taxilizenz hinterlegt";
    public override string NoInsuranceDate => "Kein Versicherungsdatum hinterlegt";
    public override string NoInspectionDate => "Kein Datum der Hauptuntersuchung hinterlegt";

    public override string DriverNotFound => "Fahrer nicht gefunden.";
    public override string PhoneTaken => "Ein anderer Fahrer hat bereits diese Telefonnummer.";
    public override string VehicleNotFound => "Fahrzeug nicht gefunden.";
    public override string PlateTaken => "Ein anderes Fahrzeug hat bereits dieses Kennzeichen.";
    public override string VehicleHasShifts => "Dieses Fahrzeug war bereits in Schichten eingeplant und kann nicht gelöscht werden. Entfernen Sie stattdessen das Häkchen bei Aktiv.";
    public override string DriverHasShifts => "Dieser Fahrer hat Schichten oder Bewertungen und kann nicht gelöscht werden. Entfernen Sie stattdessen das Häkchen bei Aktiv.";
    public override string PhotoTooLarge => "Das Bild ist größer als 700 KB.";
    public override string PhotoNotAnImage => "Wählen Sie ein JPEG-, PNG- oder WebP-Bild.";
    public override string BookingNotOnShift => "Teilen Sie diese Buchung zuerst einer Schicht zu: Die Vergütung geht an den Fahrer der Schicht.";
    public override string ZoneNotFound => "Zone nicht gefunden.";
    public override string ZoneRateOncePerCategory => "Jede Fahrzeugkategorie kann nur einen Zonenpreis haben.";
    public override string ZoneRateOutOfRange => "Zonenpreise müssen zwischen 0 und 10.000 liegen (Grundgebühr bis 1.000, Kilometerpreis bis 100).";
    public override string ZoneRateNeeded => "Geben Sie den Zonenpreis für mindestens eine Fahrzeugkategorie ein oder wählen Sie Normale Tarife.";
    public override string PickCentre => "Wählen Sie den Mittelpunkt auf der Karte und legen Sie einen Radius fest.";
    public override string PolygonOutsideServiceArea => "Alle Punkte müssen im Einsatzgebiet liegen (Italien, Frankreich, Deutschland, Schweiz).";
    public override string MeetingPointNameAndAddress => "Name und Adresse sind erforderlich.";
    public override string PlaceMeetingPoint => "Platzieren Sie den Treffpunkt auf der Karte.";
    public override string MeetingPointNamesUnique => "Die Namen der Treffpunkte müssen in der Zone eindeutig sein.";
    public override string SurchargeNotFound => "Zuschlag nicht gefunden.";
    public override string PickADay => "Wählen Sie mindestens einen Tag.";
    public override string EnterBothDates => "Geben Sie beide Daten an.";
    public override string EndBeforeStart => "Das Enddatum liegt vor dem Startdatum.";
    public override string EnterBothTimes => "Geben Sie beide Uhrzeiten an.";
    public override string SameStartAndEnd => "Start- und Endzeit sind gleich.";
    public override string PartnerNotFound => "Partner nicht gefunden.";
    public override string HttpsOnly => "Verwenden Sie eine https://-Adresse.";
    public override string PaymentNotFound => "Zahlung nicht gefunden.";
    public override string OnlyPaidRefundable => "Nur bezahlte Zahlungen können erstattet werden.";
    public override string RefundRange(string min, string max) => $"Erstattung zwischen {min} und {max}.";
    public override string ApplicationNotFound => "Bewerbung nicht gefunden.";

    public override string EmailTaken => "Es gibt bereits ein Konto mit dieser E-Mail.";
    public override string LastAdmin => "Dies ist der letzte aktive Administrator. Machen Sie zuerst jemand anderen zum Administrator.";
    public override string CannotDeactivateSelf => "Sie können Ihr eigenes Konto nicht deaktivieren.";
    public override string UserNotFound => "Benutzer nicht gefunden.";
    public override string PasswordTooShort(int length) => $"Verwenden Sie mindestens {length} Zeichen; ein kurzer Satz ist leicht zu merken.";
    public override string PasswordTooEasy => "Dieses Passwort ist zu leicht zu erraten.";
    public override string CurrentPasswordWrong => "Das aktuelle Passwort ist nicht korrekt.";
    public override string ChooseDifferentPassword => "Wählen Sie ein anderes Passwort.";
    public override string TwoFactorAlreadyOn => "Die Zwei-Schritt-Anmeldung ist bereits aktiv.";
    public override string TwoFactorStartAgain => "Starten Sie die Einrichtung erneut: Der Code konnte nicht geprüft werden.";
    public override string TwoFactorWrongCode => "Der Code ist nicht korrekt. Prüfen Sie die Uhrzeit Ihres Telefons und verwenden Sie den neuesten Code.";
    public override string TwoFactorIsOff => "Die Zwei-Schritt-Anmeldung ist ausgeschaltet.";
    public override string TwoFactorSetUpFirst => "Richten Sie zuerst die Zwei-Schritt-Anmeldung ein.";
    public override string TwoFactorEmailFailed => "Die E-Mail konnte nicht gesendet werden. Verwenden Sie den Code aus Ihrer Authenticator-App.";
    public override string TwoFactorEmailSubject(string company) => $"Ihr Anmeldecode – {company}";
    public override string TwoFactorEmailBody(string firstName, string code, int minutes) =>
        $"Hallo {firstName},\n\nIhr Anmeldecode lautet {code}. Er gilt {minutes} Minuten.\n\nWenn Sie sich nicht anmelden wollten, ändern Sie Ihr Passwort: Jemand kennt es.";
    public override string ContentKeyInvalid => "Unbekannter Inhaltsschlüssel.";
    public override string SiteInMaintenance => "Die Website wird gerade gewartet. Bitte versuchen Sie es in Kürze erneut oder kontaktieren Sie uns per Telefon oder E-Mail.";
    public override string ContentTooLong(int max) => $"Texte haben höchstens {max} Zeichen.";
    public override string TariffNotFound => "Tarif nicht gefunden.";
    public override string LastTariff => "Mindestens ein Tarif muss auf der Website bleiben.";
    public override string TariffNameRequired => "Geben Sie den Namen des Tarifs auf Englisch ein.";
    public override string AuthorRequired => "Geben Sie an, wer die Bewertung geschrieben hat.";
    public override string ReviewNotFound => "Bewertung nicht gefunden.";
    public override string ClientReviewLocked => "Die Bewertung eines Kunden kann nicht geändert werden, nur die vom Büro hinzugefügten.";
}
