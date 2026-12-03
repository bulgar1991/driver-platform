using System.Net;
using System.Net.Http.Json;
using DriverPlatform.Application.Content;
using DriverPlatform.Tests.Infrastructure;

namespace DriverPlatform.Tests.Content;

/// <summary>Maintenance mode: visitors cannot quote, book or apply; signed-in staff still can.</summary>
public sealed class MaintenanceModeTests
{
    private static async Task<SiteStatusDto> Status(HttpClient client) =>
        (await client.GetFromJsonAsync<SiteStatusDto>("/api/site-status", TestData.Json))!;

    [Fact]
    public async Task While_the_site_is_in_maintenance_visitors_cannot_quote_or_book_but_staff_can()
    {
        using var factory = new ApiFactory();
        var admin = await factory.CreateAdminClientAsync();
        using var visitor = factory.CreateClient();
        Assert.False((await Status(visitor)).Maintenance);

        var on = await admin.PutAsJsonAsync("/api/admin/content/maintenance", new SetMaintenanceRequest(true), TestData.Json);
        Assert.Equal(HttpStatusCode.OK, on.StatusCode);
        var status = await Status(visitor);
        Assert.True(status.Maintenance);
        Assert.NotNull(status.MaintenanceSince);

        var quote = await visitor.PostAsJsonAsync("/api/quotes", TestData.Trip(), TestData.Json);
        var booking = await visitor.PostAsJsonAsync("/api/bookings", TestData.Booking(TestData.Trip()), TestData.Json);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, quote.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, booking.StatusCode);
        // The office tries the site before opening it again.
        await admin.QuoteAsync(TestData.Trip());

        await admin.PutAsJsonAsync("/api/admin/content/maintenance", new SetMaintenanceRequest(false), TestData.Json);
        status = await Status(visitor);
        Assert.False(status.Maintenance);
        Assert.Null(status.MaintenanceSince);
        await visitor.QuoteAsync(TestData.Trip());
    }

    [Fact]
    public async Task A_dispatcher_cannot_switch_maintenance_mode()
    {
        using var factory = new ApiFactory();
        var dispatcher = await factory.CreateDispatcherClientAsync();

        var response = await dispatcher.PutAsJsonAsync("/api/admin/content/maintenance", new SetMaintenanceRequest(true), TestData.Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
