using System.Net;
using DriverPlatform.Application.Abstractions;
using DriverPlatform.Application.Bookings;
using DriverPlatform.Application.Common;
using DriverPlatform.Application.DriverPortal;
using DriverPlatform.Application.Geo;
using DriverPlatform.Application.Localization;
using DriverPlatform.Domain.Entities;
using DriverPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DriverPlatform.Application.Notifications;

/// <param name="Phone">The driver's number, digits only (for wa.me).</param>
public sealed record ShiftWhatsAppMessage(string Phone, string Text);

public interface INotificationService
{
    /// <summary>WhatsApp and email to the driver with the personal link. Needs Driver, Vehicle and Bookings loaded.</summary>
    Task SendShiftToDriverAsync(Assignment shift, NotificationKind kind, CancellationToken cancellationToken);
    /// <summary>The shift as a plain WhatsApp text (sent by the office from its own WhatsApp). Needs Driver, Vehicle and Bookings loaded.</summary>
    ShiftWhatsAppMessage ShiftWhatsAppText(Assignment shift);

    /// <summary>
    /// A logged WhatsApp message written out again as plain text, for the office to send from its own
    /// WhatsApp (wa.me) while the Business account is not connected. Null when it can't be rebuilt
    /// (a review link is stored only as a hash).
    /// </summary>
    Task<ShiftWhatsAppMessage?> WhatsAppTextAsync(NotificationLog log, CancellationToken cancellationToken);

    /// <summary>Tells the driver a ride was closed as completed (by them, the office or with the whole shift).</summary>
    Task SendRideCompletedToDriverAsync(Booking booking, Driver driver, CancellationToken cancellationToken);

    /// <summary>Tells each client of the shift who drives them, once per driver and car.</summary>
    Task SendDriverDetailsAsync(Assignment shift, CancellationToken cancellationToken);

    Task SendReviewRequestAsync(Booking booking, string reviewUrl, NotificationChannel channel, CancellationToken cancellationToken);
}

/// <summary>
/// Business plan §5: messages to drivers and clients on WhatsApp and email. A message that fails
/// is logged (NotificationLog) and never breaks the action that triggered it.
/// </summary>
public sealed class NotificationService(
    IAppDbContext db,
    IWhatsAppSender whatsApp,
    IEmailSender email,
    IDriverLinks driverLinks,
    IBookingLinks bookingLinks,
    IOptions<CompanyOptions> company,
    TimeProvider clock,
    ILogger<NotificationService> logger) : INotificationService
{
    public ShiftWhatsAppMessage ShiftWhatsAppText(Assignment shift)
    {
        var driver = shift.Driver;
        var t = DriverTexts(driver);
        var when = t.ShortDateTime(LocalTime.ToLocal(shift.StartsAt, RideTime.ZoneOf(shift.Bookings)));
        var live = shift.Bookings.Where(b => b.Status != BookingStatus.Cancelled).ToList();
        var lines = new List<string>
        {
            t.Hello(driver.FirstName),
            "",
            t.NewShift(when, live.Count, shift.Vehicle.PlateNumber),
            "",
        };
        lines.AddRange(RideLines(live, t).Select(l => "• " + l));
        if (!string.IsNullOrWhiteSpace(shift.DispatcherNotes))
        {
            lines.AddRange(["", shift.DispatcherNotes.Trim()]);
        }
        lines.AddRange(["", $"{t.OpenMyShifts}: {driverLinks.Url(driver)}"]);
        return new ShiftWhatsAppMessage(new string(driver.Phone.Where(char.IsDigit).ToArray()), string.Join("\n", lines));
    }

    public async Task<ShiftWhatsAppMessage?> WhatsAppTextAsync(NotificationLog log, CancellationToken cancellationToken)
    {
        // Empty for an email: the text is still written out (the Messages detail shows it).
        var phone = new string(log.Recipient.Where(char.IsDigit).ToArray());
        switch (log.Kind)
        {
            case NotificationKind.DriverShift or NotificationKind.DriverShiftChanged when log.AssignmentId is { } shiftId:
            {
                var shift = await ShiftAsync(shiftId, cancellationToken);
                if (shift is null)
                {
                    return null;
                }
                if (log.Kind == NotificationKind.DriverShift)
                {
                    return ShiftWhatsAppText(shift) with { Phone = phone };
                }
                var t = DriverTexts(shift.Driver);
                return new ShiftWhatsAppMessage(phone, Join(
                    [t.Hello(shift.Driver.FirstName), "", log.Subject ?? "", "", .. RideLines(shift.Bookings, t).Select(l => "• " + l)],
                    $"{t.OpenMyShifts}: {driverLinks.Url(shift.Driver)}"));
            }
            case NotificationKind.DriverRideCompleted when log.BookingId is { } bookingId:
            {
                var booking = await db.Bookings.AsNoTracking()
                    .Include(b => b.Assignment).ThenInclude(a => a!.Driver)
                    .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);
                if (booking?.Assignment is not { } assignment)
                {
                    return null;
                }
                var t = DriverTexts(assignment.Driver);
                return new ShiftWhatsAppMessage(phone, Join(
                    [t.Hello(assignment.Driver.FirstName), "", t.RideCompleted(booking.Reference), booking.Describe(t), "", t.RideCompletedThanks],
                    $"{t.OpenMyShifts}: {driverLinks.Url(assignment.Driver)}"));
            }
            case NotificationKind.ClientDriverDetails when log.BookingId is { } bookingId:
            {
                var booking = await db.Bookings.AsNoTracking()
                    .Include(b => b.Client)
                    .Include(b => b.Assignment).ThenInclude(a => a!.Driver)
                    .Include(b => b.Assignment).ThenInclude(a => a!.Vehicle)
                    .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);
                if (booking?.Assignment is not { } assignment)
                {
                    return null;
                }
                var client = booking.Client;
                var t = Texts.For(client.Language);
                var vehicle = assignment.Vehicle;
                var car = string.Join(" ", new[] { vehicle.Color, vehicle.Make, vehicle.Model }.Where(x => !string.IsNullOrEmpty(x)));
                var pickup = t.ShortDateTime(RideTime.ToLocal(booking.PickupAt, booking.Pickup));
                var where = booking.PickupMeetingPoint?.DisplayName(t) ?? booking.Pickup.Address;
                var manage = bookingLinks.ManageUrl(booking.ReturnOfBookingId is null ? booking : await OutboundAsync(booking, cancellationToken));
                return new ShiftWhatsAppMessage(phone, Join(
                    [t.Dear(client.FirstName), "", t.YourDriver(pickup, where, assignment.Driver.FirstName, assignment.Driver.Phone),
                     t.Car(car, vehicle.PlateNumber), booking.PickupMeetingPoint?.Instructions(t) ?? ""],
                    $"{t.ViewBooking}: {manage}"));
            }
            default:
                return null;
        }
    }

    private static string Join(IEnumerable<string> lines, string last) =>
        string.Join("\n", lines.Append("").Append(last)).Replace("\n\n\n", "\n\n");

    private Task<Assignment?> ShiftAsync(Guid id, CancellationToken cancellationToken) =>
        db.Assignments.AsNoTracking()
            .Include(a => a.Driver)
            .Include(a => a.Vehicle)
            .Include(a => a.Bookings)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    private static List<string> RideLines(IEnumerable<Booking> bookings, Texts t) =>
        bookings.Where(b => b.Status != BookingStatus.Cancelled).OrderBy(b => b.PickupAt)
            .Select(b => b.CollectOnBoard ? $"{b.Describe(t)} – {t.CollectFromClient(t.Money(b.TotalPrice, b.Currency))}" : b.Describe(t)).ToList();

    public async Task SendShiftToDriverAsync(Assignment shift, NotificationKind kind, CancellationToken cancellationToken)
    {
        var driver = shift.Driver;
        var t = DriverTexts(driver);
        var when = t.ShortDateTime(LocalTime.ToLocal(shift.StartsAt, RideTime.ZoneOf(shift.Bookings)));
        var rides = shift.Bookings.Count(b => b.Status != BookingStatus.Cancelled);
        var headline = kind switch
        {
            NotificationKind.DriverShiftChanged when shift.Status == AssignmentStatus.Cancelled => t.ShiftCancelled(when),
            NotificationKind.DriverShiftChanged => t.ShiftChanged(when),
            _ => t.NewShift(when, rides, shift.Vehicle.PlateNumber),
        };

        await SendToDriverAsync(kind, driver, t, headline, RideLines(shift.Bookings, t),
            log => log.AssignmentId = shift.Id, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SendRideCompletedToDriverAsync(Booking booking, Driver driver, CancellationToken cancellationToken)
    {
        var t = DriverTexts(driver);
        var headline = t.RideCompleted(booking.Reference);
        await SendToDriverAsync(NotificationKind.DriverRideCompleted, driver, t, headline, [booking.Describe(t), t.RideCompletedThanks],
            log => { log.BookingId = booking.Id; log.AssignmentId = booking.AssignmentId; }, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Email only when the driver has an address: otherwise WhatsApp, whatever was chosen.</summary>
    private async Task SendToDriverAsync(
        NotificationKind kind,
        Driver driver,
        Texts t,
        string headline,
        IReadOnlyList<string> lines,
        Action<NotificationLog> link,
        CancellationToken cancellationToken)
    {
        var url = driverLinks.Url(driver);
        var byEmail = driver.NotifyBy != DriverNotify.WhatsApp && !string.IsNullOrEmpty(driver.Email);
        if (driver.NotifyBy != DriverNotify.Email || !byEmail)
        {
            await SendAsync(kind, NotificationChannel.WhatsApp, driver.Phone, log =>
            {
                log.DriverId = driver.Id;
                log.Subject = headline;
                link(log);
            }, () => whatsApp.SendTemplateAsync(driver.Phone, kind, t.Language, [driver.FirstName, headline, url], cancellationToken), cancellationToken);
        }

        if (byEmail)
        {
            await SendEmailAsync(kind, driver.Email!, $"{driver.FirstName} {driver.LastName}", headline,
                [t.Hello(driver.FirstName), headline, .. lines], (t.OpenMyShifts, url),
                log => { log.DriverId = driver.Id; link(log); }, cancellationToken);
        }
    }

    public async Task SendDriverDetailsAsync(Assignment shift, CancellationToken cancellationToken)
    {
        var key = $"{shift.DriverId:N}:{shift.VehicleId:N}";
        var driver = shift.Driver;
        var vehicle = shift.Vehicle;
        var car = string.Join(" ", new[] { vehicle.Color, vehicle.Make, vehicle.Model }.Where(s => !string.IsNullOrEmpty(s)));

        var silent = await SilentPartnersAsync(shift.Bookings, cancellationToken);
        foreach (var booking in shift.Bookings.Where(b => b.Status == BookingStatus.Assigned && b.DriverDetailsSentKey != key))
        {
            if (booking.PartnerId is { } partnerId && silent.Contains(partnerId))
            {
                // The partner talks to its own passengers.
                continue;
            }
            var client = booking.Client;
            var t = Texts.For(client.Language);
            var pickup = t.ShortDateTime(RideTime.ToLocal(booking.PickupAt, booking.Pickup));
            var where = booking.PickupMeetingPoint?.DisplayName(t) ?? booking.Pickup.Address;
            var details = $"{driver.FirstName}, {driver.Phone}, {car} ({vehicle.PlateNumber})";
            var manage = bookingLinks.ManageUrl(booking.ReturnOfBookingId is null ? booking : await OutboundAsync(booking, cancellationToken));

            await SendAsync(NotificationKind.ClientDriverDetails, NotificationChannel.WhatsApp, client.Phone,
                log => { log.BookingId = booking.Id; log.Subject = t.DriverSubject(booking.Reference); },
                () => whatsApp.SendTemplateAsync(client.Phone, NotificationKind.ClientDriverDetails, client.Language,
                    [client.FirstName, booking.Reference, pickup, where, details], cancellationToken), cancellationToken);
            if (!string.IsNullOrEmpty(client.Email))
            {
                await SendEmailAsync(NotificationKind.ClientDriverDetails, client.Email, $"{client.FirstName} {client.LastName}",
                    t.DriverSubject(booking.Reference),
                    [
                        t.Dear(client.FirstName),
                        t.YourDriver(pickup, where, driver.FirstName, driver.Phone),
                        t.Car(car, vehicle.PlateNumber),
                        booking.PickupMeetingPoint?.Instructions(t) ?? "",
                    ],
                    (t.ViewBooking, manage),
                    log => log.BookingId = booking.Id, cancellationToken);
            }
            booking.DriverDetailsSentKey = key;
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SendReviewRequestAsync(Booking booking, string reviewUrl, NotificationChannel channel, CancellationToken cancellationToken)
    {
        var client = booking.Client;
        if (channel == NotificationChannel.Email && !string.IsNullOrEmpty(client.Email))
        {
            var t = Texts.For(client.Language);
            await SendEmailAsync(NotificationKind.ReviewRequest, client.Email, $"{client.FirstName} {client.LastName}",
                t.ReviewSubject(booking.Reference),
                [t.Dear(client.FirstName), t.ReviewAsk],
                (t.RateRide, reviewUrl),
                log => log.BookingId = booking.Id, cancellationToken);
        }
        else
        {
            await SendAsync(NotificationKind.ReviewRequest, NotificationChannel.WhatsApp, client.Phone,
                log => { log.BookingId = booking.Id; log.Subject = Texts.For(client.Language).ReviewSubject(booking.Reference); },
                () => whatsApp.SendTemplateAsync(client.Phone, NotificationKind.ReviewRequest, client.Language,
                    [client.FirstName, booking.Reference, reviewUrl], cancellationToken), cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The driver's first language the site has, else Italian: drivers work in Italy.</summary>
    private static Texts DriverTexts(Driver driver) =>
        driver.Languages.Select(l => l.Trim().ToLowerInvariant()).FirstOrDefault(l => l is "it" or "en" or "de" or "fr") is { } language
            ? Texts.For(language)
            : Texts.Italian;

    /// <summary>Partners that asked us not to message their passengers.</summary>
    private async Task<HashSet<Guid>> SilentPartnersAsync(IEnumerable<Booking> bookings, CancellationToken cancellationToken)
    {
        var ids = bookings.Where(b => b.PartnerId != null).Select(b => b.PartnerId!.Value).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }
        return (await db.Partners.Where(p => ids.Contains(p.Id) && !p.NotifyPassengers).Select(p => p.Id).ToListAsync(cancellationToken)).ToHashSet();
    }

    private async Task<Booking> OutboundAsync(Booking returnLeg, CancellationToken cancellationToken) =>
        await db.Bookings.FindAsync([returnLeg.ReturnOfBookingId!.Value], cancellationToken) ?? returnLeg;

    private Task SendEmailAsync(
        NotificationKind kind,
        string to,
        string toName,
        string subject,
        IReadOnlyList<string> paragraphs,
        (string Label, string Url) button,
        Action<NotificationLog> link,
        CancellationToken cancellationToken)
    {
        var lines = paragraphs.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        var html =
            "<div style=\"font-family:Arial,Helvetica,sans-serif;color:#1a1a1a;font-size:14px;line-height:1.5\">" +
            $"<p style=\"font-size:18px;letter-spacing:2px\">{Encode(company.Value.Name.ToUpperInvariant())}</p>" +
            string.Concat(lines.Select(l => $"<p>{Encode(l)}</p>")) +
            $"<p><a href=\"{Encode(button.Url)}\" style=\"display:inline-block;background:#C9A45C;color:#0B0B0C;padding:10px 18px;text-decoration:none\">{Encode(button.Label)}</a></p>" +
            "</div>";
        var text = string.Join("\n\n", lines) + $"\n\n{button.Label}: {button.Url}\n";

        return SendAsync(kind, NotificationChannel.Email, to, log => { log.Subject = subject; link(log); }, async () =>
        {
            await email.SendAsync(new EmailMessage(to, toName, subject, html, text, []), cancellationToken);
            return null;
        }, cancellationToken);
    }

    private async Task SendAsync(
        NotificationKind kind,
        NotificationChannel channel,
        string recipient,
        Action<NotificationLog> link,
        Func<Task<string?>> send,
        CancellationToken cancellationToken)
    {
        var log = new NotificationLog
        {
            Kind = kind,
            Channel = channel,
            Recipient = recipient,
            CreatedAt = clock.GetUtcNow(),
        };
        link(log);
        if (log.Subject is { Length: > 300 } long_)
        {
            log.Subject = long_[..300];
        }
        if (string.IsNullOrWhiteSpace(recipient))
        {
            log.Status = NotificationStatus.Skipped;
        }
        else
        {
            try
            {
                log.ProviderMessageId = await send();
                log.Status = NotificationStatus.Sent;
                if (channel == NotificationChannel.WhatsApp && !whatsApp.IsConnected)
                {
                    // Nothing reached the phone: not a failure, but not "sent" either.
                    log.Status = NotificationStatus.Skipped;
                    log.Error = "WhatsApp is not connected yet: the message was not sent.";
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Status = NotificationStatus.Failed;
                log.Error = ex.Message.Length > 480 ? ex.Message[..480] : ex.Message;
                logger.LogError(ex, "{Kind} by {Channel} to {Recipient} failed", kind, channel, recipient);
            }
        }
        db.NotificationLogs.Add(log);
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
