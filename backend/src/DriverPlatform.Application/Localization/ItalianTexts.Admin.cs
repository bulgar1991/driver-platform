using DriverPlatform.Domain.Enums;

namespace DriverPlatform.Application.Localization;

internal sealed partial class ItalianTexts
{
    public override string BookingStatusName(BookingStatus status) => status switch
    {
        BookingStatus.AwaitingPayment => "«in attesa di pagamento»",
        BookingStatus.New => "«da assegnare»",
        BookingStatus.Assigned => "«assegnata»",
        BookingStatus.PickedUp => "«a bordo»",
        BookingStatus.Completed => "«completata»",
        _ => "«annullata»",
    };
    public override string ShiftStatusName(AssignmentStatus status) => status switch
    {
        AssignmentStatus.Draft => "«in bozza»",
        AssignmentStatus.Sent => "«inviato all'autista»",
        AssignmentStatus.Seen => "«visto dall'autista»",
        AssignmentStatus.Confirmed => "«confermato»",
        AssignmentStatus.Completed => "«completato»",
        _ => "«annullato»",
    };
    public override string BookingStatusChange(BookingStatus from, BookingStatus to) =>
        $"Una prenotazione {BookingStatusName(from)} non può passare a {BookingStatusName(to)}.";
    public override string ShiftStatusChange(AssignmentStatus from, AssignmentStatus to) =>
        $"Un turno {ShiftStatusName(from)} non può passare a {ShiftStatusName(to)}.";
    public override string ShiftLocked(AssignmentStatus status) => $"Un turno {ShiftStatusName(status)} non si può modificare.";
    public override string SayWhyBookingCancelled => "Indica perché la prenotazione è annullata.";
    public override string SayWhyShiftCancelled => "Indica perché il turno è annullato.";
    public override string AlreadyPickedUp => "L'autista ha già preso a bordo un cliente in questo turno.";
    public override string ChooseActiveDriver => "Scegli un autista attivo.";
    public override string ChooseActiveVehicle => "Scegli un veicolo attivo.";
    public override string ChooseBookings => "Scegli una o più prenotazioni esistenti.";
    public override string StartsBeforeEnds(string later, string earlier) => $"{later} inizia prima che finisca {earlier}.";
    public override string TightGap(int minutes, string earlier, string later) =>
        $"Solo {minutes} min tra {earlier} e {later}, più il tragitto fino alla partenza successiva.";
    public override string MarkedNotAvailable => "Segnato come non disponibile";
    public override string OnAnotherShift => "Già in un altro turno a quest'ora";
    public override string DriverOnTwoShifts(string driver) => $"{driver} è in due turni alla stessa ora.";
    public override string VehicleOnTwoShifts(string plate) => $"{plate} è in due turni alla stessa ora.";
    public override string AbsentOn(string reason, DateOnly date) => $"{reason} il {date:dd.MM.yyyy} (calendario presenze)";
    public override string NotEmployed => "Non in servizio in questa data";
    public override string GiveBothTimes => "Indicare sia l'ora di inizio sia quella di fine, oppure nessuna per l'intera giornata.";
    public override string GiveDateOrKm => "Indicare una data o una lettura del contachilometri.";
    public override string GiveNewDate => "Indicare la nuova data di scadenza.";
    public override string UnknownLanguage => "Scegliere italiano, inglese, tedesco o francese.";
    public override string MessageNotFound => "Messaggio non trovato.";
    public override string MessageCannotBeResent => "Questo messaggio non può essere reinviato.";
    public override string StatementNotFound => "Estratto conto non trovato.";
    public override string StatementEmpty => "Nessuna corsa in questo mese: non c'è nulla da emettere.";
    public override string StatementAlreadyPaid => "L'estratto conto è già pagato: annulla prima il pagamento.";
    public override string StatementNotIssued => "Emetti prima l'estratto conto.";
    public override string PartnerHasNoEmail => "Il partner non ha un indirizzo email.";
    public override string StatementSendFailed(string reason) => "Invio non riuscito: " + reason;
    public override string StatementSubject(string number, string period) => $"Estratto conto {number} – {period}";
    public override string StatementBody(string period, int rides, string amount, DateOnly due) =>
        $"in allegato l'estratto conto di {period}: {rides} corse, netto da pagare {amount}, con scadenza {due:dd.MM.yyyy}.";
    public override string RecordNotFound => "Non trovato. Forse è già stato eliminato.";
    public override string AttendanceTypeInUse => "Questo tipo è usato nel calendario. Modificare prima quei giorni.";
    public override string RangeTooLong(int days) => $"Scegliere al massimo {days} giorni.";
    public override string ReportNeedsFilter => "Scegli l'autista, il partner o il veicolo (o un solo giorno) del report.";
    public override string Report(ReportWord word) => word switch
    {
        ReportWord.ListTitle => "Servizi",
        ReportWord.DailyTitle => "Foglio operativo",
        ReportWord.DriverTitle => "Report autista",
        ReportWord.PartnerTitle => "Estratto conto partner",
        ReportWord.VehicleTitle => "Report veicolo",
        ReportWord.Period => "Periodo",
        ReportWord.Generated => "Generato",
        ReportWord.Date => "Data",
        ReportWord.Time => "Ora",
        ReportWord.Reference => "Riferimento",
        ReportWord.Customer => "Cliente",
        ReportWord.Route => "Percorso",
        ReportWord.Km => "km",
        ReportWord.Pax => "Pax",
        ReportWord.Vehicle => "Veicolo",
        ReportWord.Driver => "Autista",
        ReportWord.Status => "Stato",
        ReportWord.Price => "Prezzo",
        ReportWord.Pay => "Paga",
        ReportWord.Total => "Totale",
        ReportWord.Rides => "Corse",
        ReportWord.Cancelled => "Annullate",
        ReportWord.Distance => "Distanza",
        ReportWord.Truncated => "Più corse di quante ne stiano in un report: restringi la ricerca.",
        ReportWord.NotAssigned => "Non ancora assegnate",
        ReportWord.Flight => "Volo",
        ReportWord.Page => "Pagina",
        ReportWord.Filters => "Filtri",
        ReportWord.Passengers => "Passeggeri",
        ReportWord.Class => "Classe",
        ReportWord.StatementTitle => "Estratto conto",
        ReportWord.Number => "Numero",
        ReportWord.Issued => "Emesso",
        ReportWord.DueBy => "Scadenza",
        ReportWord.Draft => "Bozza – non ancora emesso",
        ReportWord.BilledTo => "Intestato a",
        ReportWord.Commission => "Commissione",
        ReportWord.NetDue => "Netto da pagare",
        ReportWord.NotCharged => "Le corse annullate sono elencate ma non addebitate.",
        _ => word.ToString(),
    };

    public override string DocumentName(DriverDocumentType type) => type switch
    {
        DriverDocumentType.DrivingLicence => "Patente di guida",
        DriverDocumentType.NccLicence => "Licenza NCC",
        DriverDocumentType.TaxiLicence => "Licenza taxi",
        DriverDocumentType.ProfessionalCertificate => "Certificato professionale (CAP/KB)",
        DriverDocumentType.Insurance => "Assicurazione",
        _ => "«Casellario giudiziale»",
    };
    public override string VehicleInsurance => "Assicurazione";
    public override string VehicleInspection => "Revisione";
    public override string DocumentExpired(string document, DateOnly date) => $"{document} scaduto il {date.ToString("dd/MM/yyyy", Culture)}";
    public override string NoDrivingLicence => "Nessuna patente registrata";
    public override string NoNccOrTaxiLicence => "Nessuna licenza NCC o taxi registrata";
    public override string NoInsuranceDate => "Nessuna data di assicurazione registrata";
    public override string NoInspectionDate => "Nessuna data di revisione registrata";

    public override string DriverNotFound => "Autista non trovato.";
    public override string PhoneTaken => "Un altro autista ha già questo numero di telefono.";
    public override string VehicleNotFound => "Veicolo non trovato.";
    public override string PlateTaken => "Un altro veicolo ha già questa targa.";
    public override string VehicleHasShifts => "Questo veicolo è stato usato nei turni e non può essere eliminato. Togli la spunta da Attivo.";
    public override string DriverHasShifts => "Questo autista ha turni o recensioni e non può essere eliminato. Togli la spunta da Attivo.";
    public override string PhotoTooLarge => "L'immagine supera i 700 KB.";
    public override string PhotoNotAnImage => "Scegli un'immagine JPEG, PNG o WebP.";
    public override string BookingNotOnShift => "Prima assegna questa prenotazione a un turno: il compenso va all'autista del turno.";
    public override string ZoneNotFound => "Zona non trovata.";
    public override string ZoneRateOncePerCategory => "Ogni categoria di veicolo può avere un solo prezzo di zona.";
    public override string ZoneRateOutOfRange => "I prezzi di zona devono essere tra 0 e 10.000 (quota fissa fino a 1.000, prezzo al km fino a 100).";
    public override string ZoneRateNeeded => "Inserisci il prezzo di zona per almeno una categoria di veicolo, oppure scegli Tariffe normali.";
    public override string PickCentre => "Scegli il centro sulla mappa e imposta un raggio.";
    public override string PolygonOutsideServiceArea => "Tutti i punti devono essere nell'area servita (Italia, Francia, Germania, Svizzera).";
    public override string MeetingPointNameAndAddress => "Nome e indirizzo sono obbligatori.";
    public override string PlaceMeetingPoint => "Posiziona il punto d'incontro sulla mappa.";
    public override string MeetingPointNamesUnique => "I nomi dei punti d'incontro devono essere unici nella zona.";
    public override string SurchargeNotFound => "Supplemento non trovato.";
    public override string PickADay => "Scegli almeno un giorno.";
    public override string EnterBothDates => "Inserisci entrambe le date.";
    public override string EndBeforeStart => "La data di fine è prima della data di inizio.";
    public override string EnterBothTimes => "Inserisci entrambi gli orari.";
    public override string SameStartAndEnd => "Ora di inizio e di fine coincidono.";
    public override string PartnerNotFound => "Partner non trovato.";
    public override string HttpsOnly => "Usa un indirizzo https://.";
    public override string PaymentNotFound => "Pagamento non trovato.";
    public override string OnlyPaidRefundable => "Si possono rimborsare solo i pagamenti riusciti.";
    public override string RefundRange(string min, string max) => $"Rimborso tra {min} e {max}.";
    public override string ApplicationNotFound => "Candidatura non trovata.";

    public override string EmailTaken => "Esiste già un account con questa email.";
    public override string LastAdmin => "È l'ultimo amministratore attivo. Rendi prima amministratore qualcun altro.";
    public override string CannotDeactivateSelf => "Non puoi disattivare il tuo account.";
    public override string UserNotFound => "Utente non trovato.";
    public override string PasswordTooShort(int length) => $"Usa almeno {length} caratteri; una breve frase si ricorda facilmente.";
    public override string PasswordTooEasy => "Questa password è troppo facile da indovinare.";
    public override string CurrentPasswordWrong => "La password attuale non è corretta.";
    public override string ChooseDifferentPassword => "Scegli una password diversa.";
    public override string TwoFactorAlreadyOn => "La verifica in due passaggi è già attiva.";
    public override string TwoFactorStartAgain => "Ricomincia la configurazione: non è stato possibile verificare il codice.";
    public override string TwoFactorWrongCode => "Il codice non è corretto. Controlla l'ora del telefono e usa il codice più recente.";
    public override string TwoFactorIsOff => "La verifica in due passaggi è disattivata.";
    public override string TwoFactorSetUpFirst => "Configura prima la verifica in due passaggi.";
    public override string TwoFactorEmailFailed => "Impossibile inviare l'email. Usa il codice dell'app di autenticazione.";
    public override string TwoFactorEmailSubject(string company) => $"Il tuo codice di accesso – {company}";
    public override string TwoFactorEmailBody(string firstName, string code, int minutes) =>
        $"Ciao {firstName},\n\nil tuo codice di accesso è {code}. È valido per {minutes} minuti.\n\nSe non hai provato ad accedere, cambia la password: qualcuno la conosce.";
    public override string ContentKeyInvalid => "Chiave di contenuto sconosciuta.";
    public override string SiteInMaintenance => "Il sito è in manutenzione. Riprova tra poco, oppure contattaci per telefono o email.";
    public override string ContentTooLong(int max) => $"I testi hanno al massimo {max} caratteri.";
    public override string TariffNotFound => "Tariffa non trovata.";
    public override string LastTariff => "Almeno una tariffa deve restare sul sito.";
    public override string TariffNameRequired => "Inserisci il nome della tariffa in inglese.";
    public override string AuthorRequired => "Indica chi ha scritto la recensione.";
    public override string ReviewNotFound => "Recensione non trovata.";
    public override string ClientReviewLocked => "La recensione di un cliente non si può modificare; solo quelle aggiunte dall'ufficio.";
}
