using System.Net;
using System.Net.Http.Json;
using DriverPlatform.Application.Dispatch;
using DriverPlatform.Application.Geo;
using DriverPlatform.Domain.Enums;
using DriverPlatform.Infrastructure.Persistence;
using DriverPlatform.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DriverPlatform.Tests.Dispatch;

public sealed class DispatchApiTests
{
    private static DriverRequest Driver(string phone, DateOnly? nccExpiry = null) => new()
    {
        FirstName = "Marco",
        LastName = "Bianchi " + phone[^2..],
        Phone = phone,
        Languages = ["it", "en"],
        Documents =
        [
            new DriverDocumentDto { Type = DriverDocumentType.DrivingLicence, ExpiresOn = Today().AddYears(3) },
            new DriverDocumentDto { Type = DriverDocumentType.NccLicence, ExpiresOn = nccExpiry ?? Today().AddYears(2) },
        ],
    };

    private static VehicleRequest Vehicle(string plate, VehicleCategory category, int seats, int luggage = 4) => new()
    {
        PlateNumber = plate,
        Make = "Mercedes-Benz",
        Model = category.ToString(),
        Category = category,
        Seats = seats,
        LuggageCapacity = luggage,
        ChildSeatsAvailable = 1,
        InsuranceExpiresOn = Today().AddYears(1),
        InspectionExpiresOn = Today().AddYears(1),
    };

    private static DateOnly Today() => DateOnly.FromDateTime(OfficeTime.ToLocal(DateTimeOffset.UtcNow));

    private static async Task<T> Read<T>(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(TestData.Json))!;
    }

    private sealed record Fleet(HttpClient Staff, DriverDto Driver, DriverDto OtherDriver, VehicleDto Sedan, VehicleDto Van);

    private static async Task<Fleet> FleetAsync(ApiFactory factory)
    {
        var staff = await factory.CreateDispatcherClientAsync();
        var driver = await Read<DriverDto>(await staff.PostAsJsonAsync("/api/admin/drivers", Driver("+393400000001"), TestData.Json), HttpStatusCode.Created);
        var other = await Read<DriverDto>(await staff.PostAsJsonAsync("/api/admin/drivers", Driver("+393400000002"), TestData.Json), HttpStatusCode.Created);
        var sedan = await Read<VehicleDto>(await staff.PostAsJsonAsync("/api/admin/vehicles", Vehicle("ga 123 bc", VehicleCategory.Sedan, 3), TestData.Json), HttpStatusCode.Created);
        var van = await Read<VehicleDto>(await staff.PostAsJsonAsync("/api/admin/vehicles", Vehicle("GC789FG", VehicleCategory.Van, 7, 8), TestData.Json), HttpStatusCode.Created);
        return new Fleet(staff, driver, other, sedan, van);
    }

    private static Task<HttpResponseMessage> CreateShift(HttpClient staff, Guid driver, Guid vehicle, params Guid[] bookings) =>
        staff.PostAsJsonAsync("/api/admin/shifts", new ShiftRequest { DriverId = driver, VehicleId = vehicle, BookingIds = [.. bookings] }, TestData.Json);

    private static async Task<BookingListItem> FindBooking(HttpClient staff, string reference) =>
        (await staff.GetFromJsonAsync<PagedResult<BookingListItem>>($"/api/admin/bookings?search={reference}&includeUnpaid=true", TestData.Json))!.Items.Single();

    [Fact]
    public async Task Drivers_and_vehicles_are_kept_unique_and_normalised()
    {
        using var factory = new ApiFactory();
        var fleet = await FleetAsync(factory);

        var samePhone = await fleet.Staff.PostAsJsonAsync("/api/admin/drivers", Driver("+39 340 000 0001"), TestData.Json);
        var samePlate = await fleet.Staff.PostAsJsonAsync("/api/admin/vehicles", Vehicle("GA-123-BC", VehicleCategory.Sedan, 3), TestData.Json);

        Assert.Equal("GA123BC", fleet.Sedan.PlateNumber);
        Assert.Equal(2, fleet.Driver.Documents.Count);
        Assert.Equal(HttpStatusCode.BadRequest, samePhone.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, samePlate.StatusCode);
    }

    [Fact]
    public async Task Booking_days_count_the_paid_rides_per_office_day()
    {
        using var factory = new ApiFactory();
        var staff = await factory.CreateDispatcherClientAsync();
        var client = factory.CreateClient();
        await client.BookAndPayAsync();
        await client.PostAsJsonAsync("/api/bookings", TestData.Booking(TestData.Trip()), TestData.Json); // never paid
        var from = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1));
        var to = from.AddDays(60);

        var days = (await staff.GetFromJsonAsync<List<BookingDay>>($"/api/admin/bookings/days?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", TestData.Json))!;
        var tooLong = await staff.GetAsync($"/api/admin/bookings/days?from={from:yyyy-MM-dd}&to={from.AddDays(200):yyyy-MM-dd}");

        Assert.Equal(1, Assert.Single(days).Count);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    [Fact]
    public async Task Rides_to_assign_leave_out_those_whose_pickup_has_passed()
    {
        using var factory = new ApiFactory();
        var staff = await factory.CreateDispatcherClientAsync();
        var client = factory.CreateClient();
        var future = await client.BookAndPayAsync();
        var past = await client.BookAndPayAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var booking = await db.Bookings.SingleAsync(b => b.Reference == past.Reference);
            booking.PickupAt = DateTimeOffset.UtcNow.AddHours(-1);
            await db.SaveChangesAsync();
        }

        var all = await staff.GetFromJsonAsync<PagedResult<BookingListItem>>("/api/admin/bookings?unassigned=true", TestData.Json);
        var upcoming = await staff.GetFromJsonAsync<PagedResult<BookingListItem>>("/api/admin/bookings?unassigned=true&upcoming=true", TestData.Json);

        Assert.Equal(2, all!.Total);
        Assert.Equal(future.Reference, Assert.Single(upcoming!.Items).Reference);
    }

    [Fact]
    public async Task Booking_list_hides_unpaid_bookings_and_finds_by_name()
    {
        using var factory = new ApiFactory();
        var staff = await factory.CreateDispatcherClientAsync();
        var client = factory.CreateClient();
        var paid = await client.BookAndPayAsync();
        await client.PostAsJsonAsync("/api/bookings", TestData.Booking(TestData.Trip()), TestData.Json); // never paid

        var list = await staff.GetFromJsonAsync<PagedResult<BookingListItem>>("/api/admin/bookings", TestData.Json);
        var unassigned = await staff.GetFromJsonAsync<PagedResult<BookingListItem>>("/api/admin/bookings?unassigned=true&search=rossi", TestData.Json);
        var withUnpaid = await staff.GetFromJsonAsync<PagedResult<BookingListItem>>("/api/admin/bookings?includeUnpaid=true", TestData.Json);

        Assert.Equal(paid.Reference, Assert.Single(list!.Items).Reference);
        Assert.Equal(BookingStatus.New, list.Items[0].Status);
        Assert.Single(unassigned!.Items);
        Assert.Equal(2, withUnpaid!.Total);
    }

    [Fact]
    public async Task Shift_assigns_the_bookings_and_cancelling_it_frees_them()
    {
        using var factory = new ApiFactory();
        var fleet = await FleetAsync(factory);
        var client = factory.CreateClient();
        var first = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = TestData.QuietPickup().Date.AddHours(9) });
        var second = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = TestData.QuietPickup().Date.AddHours(9).AddMinutes(30) });
        var firstId = (await FindBooking(fleet.Staff, first.Reference)).Id;
        var secondId = (await FindBooking(fleet.Staff, second.Reference)).Id;

        var result = await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, secondId, firstId), HttpStatusCode.Created);

        Assert.Equal(AssignmentStatus.Draft, result.Shift.Status);
        Assert.Equal([first.Reference, second.Reference], result.Shift.Bookings.Select(b => b.Reference));
        Assert.All(result.Shift.Bookings, b => Assert.Equal(BookingStatus.Assigned, b.Status));
        Assert.Equal(DateOnly.FromDateTime(TestData.QuietPickup()), result.Shift.ShiftDate);
        // The two rides are close together: a warning, not an error.
        Assert.Contains(result.Warnings, w => w.Contains("min between"));
        Assert.Equal(fleet.Driver.FirstName + " " + fleet.Driver.LastName, (await FindBooking(fleet.Staff, first.Reference)).DriverName);

        var cancel = await fleet.Staff.PutAsJsonAsync($"/api/admin/shifts/{result.Shift.Id}/status",
            new ShiftStatusRequest { Status = AssignmentStatus.Cancelled, Reason = "Driver ill" }, TestData.Json);
        Assert.Equal(AssignmentStatus.Cancelled, (await Read<ShiftDto>(cancel)).Status);
        var freed = await FindBooking(fleet.Staff, first.Reference);
        Assert.Equal(BookingStatus.New, freed.Status);
        Assert.Null(freed.AssignmentId);
    }

    [Fact]
    public async Task Shift_rules_block_unpaid_bookings_small_cars_expired_documents_and_double_booking()
    {
        using var factory = new ApiFactory();
        var fleet = await FleetAsync(factory);
        var client = factory.CreateClient();
        var group = await client.BookAndPayAsync(TestData.Trip() with { Passengers = 6, LargeLuggage = 6 }, VehicleCategory.Van);
        var groupId = (await FindBooking(fleet.Staff, group.Reference)).Id;
        var unpaid = await client.PostAsJsonAsync("/api/bookings", TestData.Booking(TestData.Trip()), TestData.Json);
        var unpaidRef = (await unpaid.Content.ReadFromJsonAsync<Application.Bookings.CreateBookingResponse>(TestData.Json))!.Reference;
        var unpaidId = (await FindBooking(fleet.Staff, unpaidRef)).Id;
        var expired = await Read<DriverDto>(await fleet.Staff.PostAsJsonAsync("/api/admin/drivers",
            Driver("+393400000009", nccExpiry: Today().AddDays(-1)), TestData.Json), HttpStatusCode.Created);

        var tooSmall = await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, groupId);
        var notPaid = await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Van.Id, unpaidId);
        var expiredDriver = await CreateShift(fleet.Staff, expired.Id, fleet.Van.Id, groupId);
        Assert.Equal(HttpStatusCode.BadRequest, tooSmall.StatusCode);
        Assert.Contains("seats", await tooSmall.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, notPaid.StatusCode);
        Assert.Contains("not paid", await notPaid.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, expiredDriver.StatusCode);
        Assert.Contains("NCC licence expired", await expiredDriver.Content.ReadAsStringAsync());

        // The van fits; then the same driver cannot take another ride at the same time.
        await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Van.Id, groupId), HttpStatusCode.Created);
        var overlapping = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = TestData.QuietPickup().AddMinutes(20) });
        var overlappingId = (await FindBooking(fleet.Staff, overlapping.Reference)).Id;

        var busy = await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, overlappingId);
        Assert.Equal(HttpStatusCode.BadRequest, busy.StatusCode);
        Assert.Contains("another shift", await busy.Content.ReadAsStringAsync());

        var availability = await fleet.Staff.GetFromJsonAsync<AvailabilityResponse>(
            $"/api/admin/shifts/availability?bookingIds={overlappingId}", TestData.Json);
        Assert.False(availability!.Drivers.Single(d => d.Id == fleet.Driver.Id).Available);
        Assert.True(availability.Drivers.Single(d => d.Id == fleet.OtherDriver.Id).Available);
        Assert.False(availability.Vehicles.Single(v => v.Id == fleet.Van.Id).Available);
        Assert.Equal(fleet.Sedan.Id, availability.Vehicles[0].Id); // smallest free car first
    }

    [Fact]
    public async Task One_driver_cannot_take_two_bookings_at_the_same_time()
    {
        using var factory = new ApiFactory();
        var fleet = await FleetAsync(factory);
        var client = factory.CreateClient();
        var at10 = TestData.QuietPickup().Date.AddHours(10);
        var first = (await FindBooking(fleet.Staff, (await client.BookAndPayAsync(TestData.Trip() with { PickupAt = at10 })).Reference)).Id;
        var second = (await FindBooking(fleet.Staff, (await client.BookAndPayAsync(TestData.Trip() with { PickupAt = at10 })).Reference)).Id;

        // Both 10:00 rides in one shift: blocked.
        var together = await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, first, second);
        Assert.Equal(HttpStatusCode.BadRequest, together.StatusCode);

        // One shift at 10:00, then a second shift for the same driver at 10:00: blocked; another driver can take it.
        await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, first), HttpStatusCode.Created);
        var sameDriver = await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Van.Id, second);
        Assert.Equal(HttpStatusCode.BadRequest, sameDriver.StatusCode);
        Assert.Contains("another shift", await sameDriver.Content.ReadAsStringAsync());
        await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.OtherDriver.Id, fleet.Van.Id, second), HttpStatusCode.Created);
    }

    [Fact]
    public async Task A_pickup_moved_after_assigning_shows_a_clash_on_the_dashboard()
    {
        using var factory = new ApiFactory();
        var fleet = await FleetAsync(factory);
        var client = factory.CreateClient();
        var day = TestData.QuietPickup().Date;
        var morning = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = day.AddHours(9) });
        var noon = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = day.AddHours(13) });
        var morningId = (await FindBooking(fleet.Staff, morning.Reference)).Id;
        var noonId = (await FindBooking(fleet.Staff, noon.Reference)).Id;
        await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, morningId), HttpStatusCode.Created);
        var later = await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, noonId), HttpStatusCode.Created);
        Assert.Empty((await fleet.Staff.GetFromJsonAsync<DashboardResponse>("/api/admin/dashboard", TestData.Json))!.Clashes);

        // As a Booking.com change would: the 13:00 ride now starts at 9:00 too.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var booking = await db.Bookings.Include(b => b.Assignment).SingleAsync(b => b.Id == noonId);
            var moved = booking.PickupAt - OfficeTime.ToUtc(day.AddHours(9))!.Value;
            booking.PickupAt -= moved;
            booking.Assignment!.StartsAt -= moved;
            booking.Assignment.EndsAt -= moved;
            await db.SaveChangesAsync();
        }

        var clashes = (await fleet.Staff.GetFromJsonAsync<DashboardResponse>("/api/admin/dashboard", TestData.Json))!.Clashes;
        Assert.Contains(clashes, c => c.ShiftId == later.Shift.Id && c.Problem.Contains("two shifts") && c.Problem.Contains(fleet.Driver.FirstName));
        Assert.Contains(clashes, c => c.Problem.Contains("GA123BC"));
    }

    [Fact]
    public async Task The_shift_comes_as_a_whatsapp_text_for_the_drivers_number()
    {
        using var factory = new ApiFactory();
        var fleet = await FleetAsync(factory);
        var booking = await factory.CreateClient().BookAndPayAsync();
        var id = (await FindBooking(fleet.Staff, booking.Reference)).Id;
        var shift = await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, id), HttpStatusCode.Created);

        var message = (await fleet.Staff.GetFromJsonAsync<DriverPlatform.Application.Notifications.ShiftWhatsAppMessage>(
            $"/api/admin/shifts/{shift.Shift.Id}/whatsapp", TestData.Json))!;

        Assert.Equal("393400000001", message.Phone);
        Assert.Contains(booking.Reference, message.Text);
        Assert.Contains("GA123BC", message.Text);
        Assert.Contains("http", message.Text); // the driver's personal link
    }

    [Fact]
    public async Task Completing_every_booking_completes_the_shift()
    {
        using var factory = new ApiFactory();
        var fleet = await FleetAsync(factory);
        var booking = await factory.CreateClient().BookAndPayAsync();
        var id = (await FindBooking(fleet.Staff, booking.Reference)).Id;
        var shift = await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, id), HttpStatusCode.Created);

        var backwards = await fleet.Staff.PutAsJsonAsync($"/api/admin/bookings/{id}/status", new BookingStatusRequest { Status = BookingStatus.New }, TestData.Json);
        var pickedUp = await fleet.Staff.PutAsJsonAsync($"/api/admin/bookings/{id}/status", new BookingStatusRequest { Status = BookingStatus.PickedUp }, TestData.Json);
        var completed = await fleet.Staff.PutAsJsonAsync($"/api/admin/bookings/{id}/status", new BookingStatusRequest { Status = BookingStatus.Completed }, TestData.Json);

        Assert.Equal(HttpStatusCode.BadRequest, backwards.StatusCode);
        Assert.Equal(BookingStatus.PickedUp, (await Read<BookingDetail>(pickedUp)).Status);
        Assert.Equal(BookingStatus.Completed, (await Read<BookingDetail>(completed)).Status);
        var after = await fleet.Staff.GetFromJsonAsync<ShiftDto>($"/api/admin/shifts/{shift.Shift.Id}", TestData.Json);
        Assert.Equal(AssignmentStatus.Completed, after!.Status);        // The office closed it: the driver hears it went well.
        Assert.Single(factory.WhatsApp.Sent, m => m.Template == NotificationKind.DriverRideCompleted);
    }

    [Fact]
    public async Task Ride_history_lists_the_drivers_rides_of_the_month()
    {
        using var factory = new ApiFactory();
        var fleet = await FleetAsync(factory);
        var client = factory.CreateClient();
        var day = TestData.QuietPickup().Date;
        var a = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = day.AddHours(8) });
        var b = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = day.AddHours(12) });
        var aId = (await FindBooking(fleet.Staff, a.Reference)).Id;
        var bId = (await FindBooking(fleet.Staff, b.Reference)).Id;
        await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, aId, bId), HttpStatusCode.Created);
        await fleet.Staff.PutAsJsonAsync($"/api/admin/bookings/{aId}/status", new BookingStatusRequest { Status = BookingStatus.PickedUp }, TestData.Json);
        await fleet.Staff.PutAsJsonAsync($"/api/admin/bookings/{aId}/status", new BookingStatusRequest { Status = BookingStatus.Completed }, TestData.Json);

        var url = $"/api/admin/drivers/{fleet.Driver.Id}/rides?year={day.Year}&month={day.Month}";
        var history = await Read<DriverRidesResponse>(await fleet.Staff.GetAsync(url));
        var other = await Read<DriverRidesResponse>(await fleet.Staff.GetAsync($"/api/admin/drivers/{fleet.OtherDriver.Id}/rides?year={day.Year}&month={day.Month}"));
        var before = day.AddMonths(-1);
        var lastMonth = await Read<DriverRidesResponse>(await fleet.Staff.GetAsync($"/api/admin/drivers/{fleet.Driver.Id}/rides?year={before.Year}&month={before.Month}"));

        Assert.Equal([a.Reference, b.Reference], history.Rides.Select(r => r.Reference));
        Assert.Equal([BookingStatus.Completed, BookingStatus.Assigned], history.Rides.Select(r => r.Status));
        Assert.Equal("GA123BC", history.Rides[0].VehiclePlate);
        Assert.Equal(TestData.RomeTermini.Address, history.Rides[0].PickupAddress);
        Assert.Equal(1, history.CompletedRides);
        Assert.Equal(history.Rides[0].DistanceKm, history.CompletedKm);
        Assert.Empty(other.Rides);
        Assert.Empty(lastMonth.Rides);
        Assert.Equal(HttpStatusCode.BadRequest, (await fleet.Staff.GetAsync($"/api/admin/drivers/{fleet.Driver.Id}/rides?year={day.Year}&month=13")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await fleet.Staff.GetAsync($"/api/admin/drivers/{Guid.NewGuid()}/rides?year={day.Year}&month={day.Month}")).StatusCode);
    }

    [Fact]
    public async Task Admin_types_pay_per_ride_and_gets_the_monthly_salary()
    {
        using var factory = new ApiFactory();
        // Before any other staff user: the bootstrap admin is only created in an empty staff table.
        var admin = await factory.CreateAdminClientAsync();
        var fleet = await FleetAsync(factory);
        var client = factory.CreateClient();
        var day = TestData.QuietPickup().Date;
        var a = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = day.AddHours(8) });
        var b = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = day.AddHours(12) });
        var loose = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = day.AddHours(18) });
        var aId = (await FindBooking(fleet.Staff, a.Reference)).Id;
        var bId = (await FindBooking(fleet.Staff, b.Reference)).Id;
        var looseId = (await FindBooking(fleet.Staff, loose.Reference)).Id;
        await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, aId, bId), HttpStatusCode.Created);
        await fleet.Staff.PutAsJsonAsync($"/api/admin/bookings/{aId}/status", new BookingStatusRequest { Status = BookingStatus.Completed }, TestData.Json);

        var set = await Read<DriverPayRequest>(await admin.PutAsJsonAsync($"/api/admin/bookings/{aId}/driver-pay", new DriverPayRequest { Amount = 45.505m }, TestData.Json));
        await admin.PutAsJsonAsync($"/api/admin/bookings/{bId}/driver-pay", new DriverPayRequest { Amount = 30 }, TestData.Json);
        var byDispatcher = await fleet.Staff.PutAsJsonAsync($"/api/admin/bookings/{aId}/driver-pay", new DriverPayRequest { Amount = 999 }, TestData.Json);
        var notOnShift = await admin.PutAsJsonAsync($"/api/admin/bookings/{looseId}/driver-pay", new DriverPayRequest { Amount = 20 }, TestData.Json);

        var url = $"/api/admin/drivers/{fleet.Driver.Id}/rides?year={day.Year}&month={day.Month}";
        var forAdmin = await Read<DriverRidesResponse>(await admin.GetAsync(url));
        var forDispatcher = await Read<DriverRidesResponse>(await fleet.Staff.GetAsync(url));
        var month = await Read<List<DriverPayLine>>(await admin.GetAsync($"/api/admin/driver-pay?year={day.Year}&month={day.Month}"));

        Assert.Equal(45.51m, set.Amount);
        Assert.Equal(HttpStatusCode.Forbidden, byDispatcher.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, notOnShift.StatusCode);
        Assert.Equal([45.51m, 30m], forAdmin.Rides.Select(r => r.DriverPay));
        Assert.Equal(45.51m, forAdmin.PayTotal); // only the completed ride counts
        Assert.Equal(0, forAdmin.RidesWithoutPay);
        Assert.All(forDispatcher.Rides, r => Assert.Null(r.DriverPay));
        Assert.Null(forDispatcher.PayTotal);
        var line = Assert.Single(month);
        Assert.Equal(fleet.Driver.Id, line.DriverId);
        Assert.Equal((1, 45.51m), (line.CompletedRides, line.PayTotal));
        Assert.Equal(HttpStatusCode.Forbidden, (await fleet.Staff.GetAsync($"/api/admin/driver-pay?year={day.Year}&month={day.Month}")).StatusCode);
        // The whole month at once: every ride on a shift, all drivers, with its pay (the loose ride is not on a shift).
        var rides = await Read<List<DriverPayRide>>(await admin.GetAsync($"/api/admin/driver-pay/rides?year={day.Year}&month={day.Month}"));
        Assert.Equal([a.Reference, b.Reference], rides.Select(r => r.Reference));
        Assert.Equal([45.51m, 30m], rides.Select(r => r.DriverPay));
        Assert.All(rides, r => Assert.Equal(fleet.Driver.Id, r.DriverId));
        Assert.Equal(HttpStatusCode.Forbidden, (await fleet.Staff.GetAsync($"/api/admin/driver-pay/rides?year={day.Year}&month={day.Month}")).StatusCode);
    }

    [Fact]
    public async Task Pay_does_not_follow_a_ride_to_another_driver()
    {
        using var factory = new ApiFactory();
        // Before any other staff user: the bootstrap admin is only created in an empty staff table.
        var admin = await factory.CreateAdminClientAsync();
        var fleet = await FleetAsync(factory);
        var day = TestData.QuietPickup().Date;
        var booking = await factory.CreateClient().BookAndPayAsync(TestData.Trip() with { PickupAt = day.AddHours(9) });
        var id = (await FindBooking(fleet.Staff, booking.Reference)).Id;
        var shift = await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, id), HttpStatusCode.Created);
        await admin.PutAsJsonAsync($"/api/admin/bookings/{id}/driver-pay", new DriverPayRequest { Amount = 40 }, TestData.Json);

        var moved = await fleet.Staff.PutAsJsonAsync($"/api/admin/shifts/{shift.Shift.Id}",
            new ShiftRequest { DriverId = fleet.OtherDriver.Id, VehicleId = fleet.Sedan.Id, BookingIds = [id] }, TestData.Json);
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);

        var history = await Read<DriverRidesResponse>(await admin.GetAsync($"/api/admin/drivers/{fleet.OtherDriver.Id}/rides?year={day.Year}&month={day.Month}"));
        Assert.Null(Assert.Single(history.Rides).DriverPay);
    }

    [Fact]
    public async Task Removing_a_booking_from_a_shift_puts_it_back_in_the_queue()
    {
        using var factory = new ApiFactory();
        var fleet = await FleetAsync(factory);
        var client = factory.CreateClient();
        var a = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = TestData.QuietPickup().Date.AddHours(8) });
        var b = await client.BookAndPayAsync(TestData.Trip() with { PickupAt = TestData.QuietPickup().Date.AddHours(12) });
        var aId = (await FindBooking(fleet.Staff, a.Reference)).Id;
        var bId = (await FindBooking(fleet.Staff, b.Reference)).Id;
        var shift = await Read<ShiftResult>(await CreateShift(fleet.Staff, fleet.Driver.Id, fleet.Sedan.Id, aId, bId), HttpStatusCode.Created);
        await fleet.Staff.PutAsJsonAsync($"/api/admin/shifts/{shift.Shift.Id}/status", new ShiftStatusRequest { Status = AssignmentStatus.Confirmed }, TestData.Json);

        var updated = await Read<ShiftResult>(await fleet.Staff.PutAsJsonAsync($"/api/admin/shifts/{shift.Shift.Id}",
            new ShiftRequest { DriverId = fleet.Driver.Id, VehicleId = fleet.Sedan.Id, BookingIds = [aId] }, TestData.Json));

        Assert.Equal(a.Reference, Assert.Single(updated.Shift.Bookings).Reference);
        Assert.Equal(AssignmentStatus.Draft, updated.Shift.Status); // changed, so it needs confirming again
        Assert.Equal(BookingStatus.New, (await FindBooking(fleet.Staff, b.Reference)).Status);
    }

    [Fact]
    public async Task Dashboard_counts_rides_to_assign_and_expiring_documents()
    {
        using var factory = new ApiFactory();
        var staff = await factory.CreateDispatcherClientAsync();
        await staff.PostAsJsonAsync("/api/admin/drivers", Driver("+393400000005", nccExpiry: Today().AddDays(10)), TestData.Json);
        // Today (later), an earlier day and next month: only today's ride is still to assign.
        var client = factory.CreateClient();
        var today = await client.BookAndPayAsync();
        var past = await client.BookAndPayAsync();
        var nextMonth = await client.BookAndPayAsync();
        var officeToday = DateOnly.FromDateTime(OfficeTime.ToLocal(DateTimeOffset.UtcNow));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            async Task Move(string reference, DateTimeOffset at)
            {
                var booking = await db.Bookings.SingleAsync(b => b.Reference == reference);
                booking.PickupAt = at;
            }
            await Move(today.Reference, OfficeTime.ToUtc(officeToday.ToDateTime(new TimeOnly(23, 59)))!.Value);
            await Move(past.Reference, OfficeTime.ToUtc(officeToday.AddDays(-1).ToDateTime(new TimeOnly(12, 0)))!.Value);
            var nextMonthDay = new DateOnly(officeToday.Year, officeToday.Month, 1).AddMonths(1);
            await Move(nextMonth.Reference, OfficeTime.ToUtc(nextMonthDay.ToDateTime(new TimeOnly(12, 0)))!.Value);
            await db.SaveChangesAsync();
        }

        var dashboard = await staff.GetFromJsonAsync<DashboardResponse>("/api/admin/dashboard", TestData.Json);

        Assert.Equal(1, dashboard!.UnassignedThisMonth);
        Assert.Equal(today.Reference, Assert.Single(dashboard.NextUnassigned).Reference);
        var alert = Assert.Single(dashboard.DocumentAlerts);
        Assert.Equal("NCC licence", alert.Document);
        Assert.False(alert.Expired);
    }

    [Fact]
    public async Task Dispatch_needs_a_signed_in_staff_member()
    {
        using var factory = new ApiFactory();

        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/admin/bookings")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/admin/drivers")).StatusCode);
    }
}
