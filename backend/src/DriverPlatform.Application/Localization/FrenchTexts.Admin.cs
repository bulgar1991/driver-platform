using DriverPlatform.Domain.Enums;

namespace DriverPlatform.Application.Localization;

internal sealed partial class FrenchTexts
{
    public override string BookingStatusName(BookingStatus status) => status switch
    {
        BookingStatus.AwaitingPayment => "« en attente de paiement »",
        BookingStatus.New => "« à attribuer »",
        BookingStatus.Assigned => "« attribuée »",
        BookingStatus.PickedUp => "« prise en charge »",
        BookingStatus.Completed => "« terminée »",
        _ => "« annulée »",
    };
    public override string ShiftStatusName(AssignmentStatus status) => status switch
    {
        AssignmentStatus.Draft => "« brouillon »",
        AssignmentStatus.Sent => "« envoyé au chauffeur »",
        AssignmentStatus.Seen => "« vu par le chauffeur »",
        AssignmentStatus.Confirmed => "« confirmé »",
        AssignmentStatus.Completed => "« terminé »",
        _ => "« annulé »",
    };
    public override string BookingStatusChange(BookingStatus from, BookingStatus to) =>
        $"Une réservation au statut {BookingStatusName(from)} ne peut pas passer à {BookingStatusName(to)}.";
    public override string ShiftStatusChange(AssignmentStatus from, AssignmentStatus to) =>
        $"Un service au statut {ShiftStatusName(from)} ne peut pas passer à {ShiftStatusName(to)}.";
    public override string ShiftLocked(AssignmentStatus status) => $"Un service au statut {ShiftStatusName(status)} ne peut pas être modifié.";
    public override string SayWhyBookingCancelled => "Indiquez pourquoi la réservation est annulée.";
    public override string SayWhyShiftCancelled => "Indiquez pourquoi le service est annulé.";
    public override string AlreadyPickedUp => "Le chauffeur a déjà pris en charge un client dans ce service.";
    public override string ChooseActiveDriver => "Choisissez un chauffeur actif.";
    public override string ChooseActiveVehicle => "Choisissez un véhicule actif.";
    public override string ChooseBookings => "Choisissez une ou plusieurs réservations existantes.";
    public override string StartsBeforeEnds(string later, string earlier) => $"{later} commence avant la fin de {earlier}.";
    public override string TightGap(int minutes, string earlier, string later) =>
        $"Seulement {minutes} min entre {earlier} et {later}, plus le trajet jusqu'à la prise en charge suivante.";
    public override string MarkedNotAvailable => "Indiqué comme indisponible";
    public override string OnAnotherShift => "Déjà dans un autre service à cette heure";
    public override string DriverOnTwoShifts(string driver) => $"{driver} a deux services à la même heure.";
    public override string VehicleOnTwoShifts(string plate) => $"{plate} est dans deux services à la même heure.";
    public override string AbsentOn(string reason, DateOnly date) => $"{reason} le {date:dd.MM.yyyy} (calendrier des présences)";
    public override string NotEmployed => "Pas en service à cette date";
    public override string GiveBothTimes => "Indiquez l'heure de début et de fin, ou aucune pour une journée entière.";
    public override string GiveDateOrKm => "Indiquez une date ou un relevé du compteur.";
    public override string GiveNewDate => "Indiquez la nouvelle date d'échéance.";
    public override string UnknownLanguage => "Choisissez italien, anglais, allemand ou français.";
    public override string MessageNotFound => "Message introuvable.";
    public override string MessageCannotBeResent => "Ce message ne peut pas être renvoyé.";
    public override string StatementNotFound => "Relevé introuvable.";
    public override string StatementEmpty => "Aucune course ce mois-ci : rien à émettre.";
    public override string StatementAlreadyPaid => "Le relevé est déjà payé : annulez d'abord le paiement.";
    public override string StatementNotIssued => "Émettez d'abord le relevé.";
    public override string PartnerHasNoEmail => "Le partenaire n'a pas d'adresse e-mail.";
    public override string StatementSendFailed(string reason) => "Échec de l'envoi : " + reason;
    public override string StatementSubject(string number, string period) => $"Relevé {number} – {period}";
    public override string StatementBody(string period, int rides, string amount, DateOnly due) =>
        $"veuillez trouver ci-joint le relevé de {period} : {rides} courses, montant net dû {amount}, à régler avant le {due:dd.MM.yyyy}.";
    public override string RecordNotFound => "Introuvable. Il a peut-être déjà été supprimé.";
    public override string AttendanceTypeInUse => "Ce type est utilisé dans le calendrier. Modifiez d'abord ces jours.";
    public override string RangeTooLong(int days) => $"Choisissez au maximum {days} jours.";
    public override string ReportNeedsFilter => "Choisissez le chauffeur, le partenaire ou le véhicule (ou un seul jour) de ce rapport.";
    public override string Report(ReportWord word) => word switch
    {
        ReportWord.ListTitle => "Services",
        ReportWord.DailyTitle => "Feuille d'exploitation",
        ReportWord.DriverTitle => "Rapport chauffeur",
        ReportWord.PartnerTitle => "Relevé partenaire",
        ReportWord.VehicleTitle => "Rapport véhicule",
        ReportWord.Period => "Période",
        ReportWord.Generated => "Généré",
        ReportWord.Date => "Date",
        ReportWord.Time => "Heure",
        ReportWord.Reference => "Référence",
        ReportWord.Customer => "Client",
        ReportWord.Route => "Trajet",
        ReportWord.Km => "km",
        ReportWord.Pax => "Pass.",
        ReportWord.Vehicle => "Véhicule",
        ReportWord.Driver => "Chauffeur",
        ReportWord.Status => "Statut",
        ReportWord.Price => "Prix",
        ReportWord.Pay => "Paie",
        ReportWord.Total => "Total",
        ReportWord.Rides => "Courses",
        ReportWord.Cancelled => "Annulées",
        ReportWord.Distance => "Distance",
        ReportWord.Truncated => "Plus de courses trouvées qu'un rapport ne peut contenir : affinez la recherche.",
        ReportWord.NotAssigned => "Pas encore attribuées",
        ReportWord.Flight => "Vol",
        ReportWord.Page => "Page",
        ReportWord.Filters => "Filtres",
        ReportWord.Passengers => "Passagers",
        ReportWord.Class => "Classe",
        ReportWord.StatementTitle => "Relevé",
        ReportWord.Number => "Numéro",
        ReportWord.Issued => "Émis le",
        ReportWord.DueBy => "Échéance",
        ReportWord.Draft => "Brouillon – pas encore émis",
        ReportWord.BilledTo => "Facturé à",
        ReportWord.Commission => "Commission",
        ReportWord.NetDue => "Montant net dû",
        ReportWord.NotCharged => "Les courses annulées sont listées mais non facturées.",
        _ => word.ToString(),
    };

    public override string DocumentName(DriverDocumentType type) => type switch
    {
        DriverDocumentType.DrivingLicence => "Permis de conduire",
        DriverDocumentType.NccLicence => "Licence NCC",
        DriverDocumentType.TaxiLicence => "Licence de taxi",
        DriverDocumentType.ProfessionalCertificate => "Certificat professionnel (CAP/KB)",
        DriverDocumentType.Insurance => "Assurance",
        _ => "Casier judiciaire",
    };
    public override string VehicleInsurance => "Assurance";
    public override string VehicleInspection => "Contrôle technique (revisione)";
    public override string DocumentExpired(string document, DateOnly date) => $"{document} expiré le {date.ToString("dd/MM/yyyy", Culture)}";
    public override string NoDrivingLicence => "Aucun permis de conduire enregistré";
    public override string NoNccOrTaxiLicence => "Aucune licence NCC ou taxi enregistrée";
    public override string NoInsuranceDate => "Aucune date d'assurance enregistrée";
    public override string NoInspectionDate => "Aucune date de contrôle technique enregistrée";

    public override string DriverNotFound => "Chauffeur introuvable.";
    public override string PhoneTaken => "Un autre chauffeur a déjà ce numéro de téléphone.";
    public override string VehicleNotFound => "Véhicule introuvable.";
    public override string PlateTaken => "Un autre véhicule a déjà cette immatriculation.";
    public override string VehicleHasShifts => "Ce véhicule a déjà servi pour des services : il ne peut pas être supprimé. Décochez Actif.";
    public override string DriverHasShifts => "Ce chauffeur a des services ou des avis : il ne peut pas être supprimé. Décochez Actif.";
    public override string PhotoTooLarge => "L'image dépasse 700 Ko.";
    public override string PhotoNotAnImage => "Choisissez une image JPEG, PNG ou WebP.";
    public override string BookingNotOnShift => "Ajoutez d'abord cette réservation à un service : la rémunération va au chauffeur du service.";
    public override string ZoneNotFound => "Zone introuvable.";
    public override string ZoneRateOncePerCategory => "Chaque catégorie de véhicule ne peut avoir qu'un seul prix de zone.";
    public override string ZoneRateOutOfRange => "Les prix de zone doivent être entre 0 et 10 000 (prise en charge jusqu'à 1 000, prix au km jusqu'à 100).";
    public override string ZoneRateNeeded => "Saisissez le prix de zone pour au moins une catégorie de véhicule, ou choisissez Tarifs normaux.";
    public override string PickCentre => "Choisissez le centre sur la carte et indiquez un rayon.";
    public override string PolygonOutsideServiceArea => "Tous les points doivent être dans la zone desservie (Italie, France, Allemagne, Suisse).";
    public override string MeetingPointNameAndAddress => "Le nom et l'adresse sont obligatoires.";
    public override string PlaceMeetingPoint => "Placez le point de rendez-vous sur la carte.";
    public override string MeetingPointNamesUnique => "Les noms des points de rendez-vous doivent être uniques dans la zone.";
    public override string SurchargeNotFound => "Majoration introuvable.";
    public override string PickADay => "Choisissez au moins un jour.";
    public override string EnterBothDates => "Indiquez les deux dates.";
    public override string EndBeforeStart => "La date de fin est antérieure à la date de début.";
    public override string EnterBothTimes => "Indiquez les deux heures.";
    public override string SameStartAndEnd => "L'heure de début et de fin sont identiques.";
    public override string PartnerNotFound => "Partenaire introuvable.";
    public override string HttpsOnly => "Utilisez une adresse https://.";
    public override string PaymentNotFound => "Paiement introuvable.";
    public override string OnlyPaidRefundable => "Seuls les paiements réussis peuvent être remboursés.";
    public override string RefundRange(string min, string max) => $"Remboursement entre {min} et {max}.";
    public override string ApplicationNotFound => "Candidature introuvable.";

    public override string EmailTaken => "Un compte existe déjà avec cet e-mail.";
    public override string LastAdmin => "C'est le dernier administrateur actif. Nommez d'abord quelqu'un d'autre administrateur.";
    public override string CannotDeactivateSelf => "Vous ne pouvez pas désactiver votre propre compte.";
    public override string UserNotFound => "Utilisateur introuvable.";
    public override string PasswordTooShort(int length) => $"Utilisez au moins {length} caractères ; une courte phrase se retient facilement.";
    public override string PasswordTooEasy => "Ce mot de passe est trop facile à deviner.";
    public override string CurrentPasswordWrong => "Le mot de passe actuel est incorrect.";
    public override string ChooseDifferentPassword => "Choisissez un autre mot de passe.";
    public override string TwoFactorAlreadyOn => "La connexion en deux étapes est déjà activée.";
    public override string TwoFactorStartAgain => "Recommencez la configuration : le code n'a pas pu être vérifié.";
    public override string TwoFactorWrongCode => "Le code est incorrect. Vérifiez l'heure de votre téléphone et utilisez le code le plus récent.";
    public override string TwoFactorIsOff => "La connexion en deux étapes est désactivée.";
    public override string TwoFactorSetUpFirst => "Configurez d'abord la connexion en deux étapes.";
    public override string TwoFactorEmailFailed => "L'email n'a pas pu être envoyé. Utilisez le code de votre application d'authentification.";
    public override string TwoFactorEmailSubject(string company) => $"Votre code de connexion – {company}";
    public override string TwoFactorEmailBody(string firstName, string code, int minutes) =>
        $"Bonjour {firstName},\n\nvotre code de connexion est {code}. Il est valable {minutes} minutes.\n\nSi vous n'avez pas essayé de vous connecter, changez votre mot de passe : quelqu'un le connaît.";
    public override string ContentKeyInvalid => "Clé de contenu inconnue.";
    public override string SiteInMaintenance => "Le site est en maintenance. Veuillez réessayer dans un instant, ou contactez-nous par téléphone ou e-mail.";
    public override string ContentTooLong(int max) => $"Les textes font au plus {max} caractères.";
    public override string TariffNotFound => "Tarif introuvable.";
    public override string LastTariff => "Au moins un tarif doit rester sur le site.";
    public override string TariffNameRequired => "Saisissez le nom du tarif en anglais.";
    public override string AuthorRequired => "Indiquez qui a écrit l'avis.";
    public override string ReviewNotFound => "Avis introuvable.";
    public override string ClientReviewLocked => "L'avis d'un client ne peut pas être modifié ; seuls ceux ajoutés par le bureau le peuvent.";
}
