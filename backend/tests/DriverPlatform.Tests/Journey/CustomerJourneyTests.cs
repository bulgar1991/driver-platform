using System.Net;
using System.Net.Http.Json;
using DriverPlatform.Application.Bookings;
using DriverPlatform.Application.Content;
using DriverPlatform.Application.Dispatch;
using DriverPlatform.Application.DriverPortal;
using DriverPlatform.Application.Geo;
using DriverPlatform.Application.Messages;
using DriverPlatform.Application.MyBooking;
using DriverPlatform.Application.Reviews;
using DriverPlatform.Domain.Enums;
using DriverPlatform.Tests.Infrastructure;

namespace DriverPlatform.Tests.Journey;

/// <summary>
/// One client from the first visit to the published review, through every part of the system the
/// way people use it: the website, payment, emails and WhatsApp, the panel, the driver's link.
/// </summary>
public sealed class CustomerJourneyTests
{
    private static DateOnly Today() => DateOnly.FromDateTime(OfficeTime.ToLocal(DateTimeOffset.UtcNow));

    private static string Api(string publicUrl)
    {
        var path = new Uri(publicUrl).AbsolutePath;
        return "/api" + path[path.IndexOf("/my-booking/", StringComparison.Ordinal)..];
    }

    [Fact]
    public async Task A_client_books_pays_rides_and_reviews_while_the_office_and_driver_do_their_part()
    {
        using var factory = new ApiFactory();
        var admin = await factory.CreateAdminClientAsync();
        var office = await factory.CreateDispatcherClientAsync();
        using var visitor = factory.CreateClient();

        // ── 1. The visitor opens the site, gets a price and books ──────────────────────────────
        Assert.False((await visitor.GetFromJsonAsync<SiteStatusDto>("/api/site-status", TestData.Json))!.Maintenance);
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/api/booking-options")).StatusCode);
        var pickupAt = OfficeTime.ToLocal(DateTimeOffset.UtcNow).AddHours(2.5);
        var trip = TestData.Trip(TestData.VeniceRialto, TestData.VeniceAirport) with
        {
            PickupAt = pickupAt.AddTicks(-(pickupAt.Ticks % TimeSpan.TicksPerMinute)),
        };
        var quote = await visitor.QuoteAsync(trip);
        var sedan = quote.Vehicles.Single(o => o.Category == VehicleCategory.Sedan);

        var created = await visitor.PostAsJsonAsync("/api/bookings", TestData.Booking(trip, sedan.Total), TestData.Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var booked = (await created.Content.ReadFromJsonAsync<CreateBookingResponse>(TestData.Json))!;
        var page = (await visitor.GetFromJsonAsync<MyBookingResponse>(Api(booked.ManageUrl), TestData.Json))!;
        Assert.Equal(BookingStatus.AwaitingPayment, page.Status);
        Assert.True(page.CanPay);
        // Not paid yet: nothing for the office to assign, no email.
        var dashboard = (await office.GetFromJsonAsync<DashboardResponse>("/api/admin/dashboard", TestData.Json))!;
        Assert.DoesNotContain(dashboard.NextUnassigned, b => b.Reference == booked.Reference);
        Assert.Empty(factory.Emails.Sent);

        // ── 2. Payment (the test stand-in for Stripe's page and webhook) ───────────────────────
        (await visitor.PostAsJsonAsync($"/api/dev/payments/{booked.PaymentUrl!.Split('/').Last()}/complete",
            new { method = "Card" }, TestData.Json)).EnsureSuccessStatusCode();
        page = (await visitor.GetFromJsonAsync<MyBookingResponse>(Api(booked.ManageUrl), TestData.Json))!;
        Assert.Equal(BookingStatus.New, page.Status);
        Assert.False(page.CanPay);
        var invoice = Assert.Single(page.Invoices);
        Assert.Equal(sedan.Total, invoice.TotalAmount);
        var pdf = await visitor.GetAsync($"{Api(booked.ManageUrl)}/invoices/{invoice.Number}");
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        var confirmation = Assert.Single(factory.Emails.Sent);
        Assert.Equal("maria@example.com", confirmation.To);
        Assert.Contains(booked.Reference, confirmation.Subject);
        Assert.Contains(booked.ManageUrl, confirmation.TextBody);
        Assert.Single(confirmation.Attachments);

        // ── 3. The office sees it and plans the ride ───────────────────────────────────────────
        dashboard = (await office.GetFromJsonAsync<DashboardResponse>("/api/admin/dashboard", TestData.Json))!;
        Assert.Contains(dashboard.NextUnassigned, b => b.Reference == booked.Reference);
        var item = (await office.GetFromJsonAsync<PagedResult<BookingListItem>>(
            $"/api/admin/bookings?search={booked.Reference}", TestData.Json))!.Items.Single();

        var driver = (await (await office.PostAsJsonAsync("/api/admin/drivers", new DriverRequest
        {
            FirstName = "Marco",
            LastName = "Bianchi",
            Phone = "+393400000001",
            Email = "marco@drivers.test",
            Documents =
            [
                new DriverDocumentDto { Type = DriverDocumentType.DrivingLicence, ExpiresOn = Today().AddYears(3) },
                new DriverDocumentDto { Type = DriverDocumentType.NccLicence, ExpiresOn = Today().AddYears(3) },
            ],
        }, TestData.Json)).Content.ReadFromJsonAsync<DriverDto>(TestData.Json))!;
        var vehicle = (await (await office.PostAsJsonAsync("/api/admin/vehicles", new VehicleRequest
        {
            PlateNumber = "GA123BC",
            Make = "Mercedes-Benz",
            Model = "E-Class",
            Color = "Black",
            Category = VehicleCategory.Sedan,
            Seats = 3,
            LuggageCapacity = 3,
            InsuranceExpiresOn = Today().AddYears(1),
            InspectionExpiresOn = Today().AddYears(1),
        }, TestData.Json)).Content.ReadFromJsonAsync<VehicleDto>(TestData.Json))!;
        var shiftSaved = await office.PostAsJsonAsync("/api/admin/shifts",
            new ShiftRequest { DriverId = driver.Id, VehicleId = vehicle.Id, BookingIds = [item.Id] }, TestData.Json);
        Assert.True(shiftSaved.IsSuccessStatusCode, await shiftSaved.Content.ReadAsStringAsync());
        var shift = (await shiftSaved.Content.ReadFromJsonAsync<ShiftResult>(TestData.Json))!.Shift;
        var sent = await office.PutAsJsonAsync($"/api/admin/shifts/{shift.Id}/status",
            new ShiftStatusRequest { Status = AssignmentStatus.Sent }, TestData.Json);
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        var link = (await office.GetFromJsonAsync<DriverLinkResponse>($"/api/admin/drivers/{driver.Id}/link", TestData.Json))!;
        var driverApi = $"/api/driver/{link.Url.Split('/').Last()}";
        Assert.Contains(factory.WhatsApp.Sent, m => m.Template == NotificationKind.DriverShift && m.Parameters[^1] == link.Url);
        Assert.Contains(factory.Emails.Sent, e => e.To == "marco@drivers.test" && e.TextBody.Contains(link.Url));

        // ── 4. The office closes the website for maintenance during the day ───────────────────
        (await admin.PutAsJsonAsync("/api/admin/content/maintenance", new SetMaintenanceRequest(true), TestData.Json)).EnsureSuccessStatusCode();
        var refused = await visitor.PostAsJsonAsync("/api/quotes", trip, TestData.Json);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, refused.StatusCode);
        // …but the client who already booked and the driver on shift are not affected.
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(Api(booked.ManageUrl))).StatusCode);

        // ── 5. The driver works the ride from the personal link ────────────────────────────────
        var portal = (await visitor.GetFromJsonAsync<DriverPortalResponse>(driverApi, TestData.Json))!;
        var ride = Assert.Single(Assert.Single(portal.Shifts).Bookings);
        Assert.Equal(TestData.VeniceRialto.Address, ride.Pickup.Address);
        Assert.Equal("Maria Rossi", ride.ClientName);
        Assert.Equal(HttpStatusCode.OK, (await visitor.PostAsync($"{driverApi}/shifts/{shift.Id}/confirm", null)).StatusCode);
        // Confirmed: the client is told who is coming.
        Assert.Contains(factory.Emails.Sent, e => e.To == "maria@example.com" && e.TextBody.Contains("GA123BC"));
        Assert.Equal(HttpStatusCode.OK, (await visitor.PostAsync($"{driverApi}/bookings/{item.Id}/picked-up", null)).StatusCode);
        var done = await visitor.PostAsync($"{driverApi}/bookings/{item.Id}/completed", null);
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
        Assert.Equal(AssignmentStatus.Completed,
            Assert.Single((await done.Content.ReadFromJsonAsync<DriverPortalResponse>(TestData.Json))!.Shifts).Status);

        // ── 6. The panel and the client's page agree ──────────────────────────────────────────
        var detail = (await office.GetFromJsonAsync<BookingDetail>($"/api/admin/bookings/{item.Id}", TestData.Json))!;
        Assert.Equal(BookingStatus.Completed, detail.Status);
        page = (await visitor.GetFromJsonAsync<MyBookingResponse>(Api(booked.ManageUrl), TestData.Json))!;
        Assert.Equal(BookingStatus.Completed, page.Status);
        dashboard = (await office.GetFromJsonAsync<DashboardResponse>("/api/admin/dashboard", TestData.Json))!;
        Assert.DoesNotContain(dashboard.NextUnassigned, b => b.Reference == booked.Reference);
        Assert.Empty(dashboard.Clashes);

        // ── 7. The review request, the review and the website ─────────────────────────────────
        var reviewEmail = Assert.Single(factory.Emails.Sent, e => e.Subject.StartsWith("How was your ride"));
        var reviewToken = reviewEmail.TextBody.Split("/review/")[1].Trim();
        var reviewed = await visitor.PostAsJsonAsync($"/api/reviews/{reviewToken}",
            new SubmitReviewRequest { Rating = 5, Comment = "Perfect, on time.", PublishConsent = true }, TestData.Json);
        Assert.Equal(HttpStatusCode.NoContent, reviewed.StatusCode);
        var testimonials = (await visitor.GetFromJsonAsync<List<Testimonial>>("/api/testimonials", TestData.Json))!;
        Assert.Contains(testimonials, t => t.Author == "Maria R." && t.Rating == 5);
        var drivers = (await office.GetFromJsonAsync<List<DriverDto>>("/api/admin/drivers", TestData.Json))!;
        Assert.Equal(1, drivers.Single(d => d.Id == driver.Id).CompletedRides);

        // ── 8. Admin → Messages has the whole conversation for this booking ───────────────────
        var today = Today();
        var messages = (await office.GetFromJsonAsync<MessageList>(
            $"/api/admin/messages?from={today.AddDays(-1):yyyy-MM-dd}&to={today.AddDays(1):yyyy-MM-dd}&pageSize=100", TestData.Json))!;
        var kinds = messages.Items.Select(m => m.Kind).ToHashSet();
        Assert.Contains(NotificationKind.BookingConfirmation, kinds);
        Assert.Contains(NotificationKind.DriverShift, kinds);
        Assert.Contains(NotificationKind.ClientDriverDetails, kinds);
        Assert.Contains(NotificationKind.ReviewRequest, kinds);
        Assert.DoesNotContain(messages.Items, m => m.Status == NotificationStatus.Failed);

        // ── 9. The website opens again ────────────────────────────────────────────────────────
        (await admin.PutAsJsonAsync("/api/admin/content/maintenance", new SetMaintenanceRequest(false), TestData.Json)).EnsureSuccessStatusCode();
        await visitor.QuoteAsync(trip);
    }
}
