using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DriverPlatform.Application.Reviews;
using DriverPlatform.Domain.Enums;
using DriverPlatform.Tests.Infrastructure;

namespace DriverPlatform.Tests.Reviews;

/// <summary>Reviews the office writes in by hand, with stars, text and a picture, shown on the website.</summary>
public sealed class ManualReviewTests
{
    private static MultipartFormDataContent File(byte[] data)
    {
        var file = new ByteArrayContent(data);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent { { file, "file", "photo" } };
    }

    private static async Task<T> Read<T>(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(TestData.Json))!;
    }

    [Fact]
    public async Task Office_adds_a_review_with_photo_and_it_shows_on_the_website()
    {
        using var factory = new ApiFactory();
        var admin = await factory.CreateAdminClientAsync();

        var created = await Read<ReviewDto>(await admin.PostAsJsonAsync("/api/admin/reviews", new ManualReviewRequest
        {
            AuthorName = "  Anna K. ",
            Rating = 5,
            Comment = "Driver on time, spotless car.",
            Date = new DateOnly(2026, 11, 2),
            VehicleCategory = VehicleCategory.Van,
            Publish = true,
        }, TestData.Json));
        Assert.True(created.IsManual);
        Assert.True(created.Published);
        Assert.Equal("Anna K.", created.ClientName);
        Assert.Null(created.BookingReference);

        var withPhoto = await Read<ReviewDto>(await admin.PutAsync($"/api/admin/reviews/{created.Id}/photo", File(TestImages.Png(40, 30))));
        Assert.NotNull(withPhoto.PhotoId);

        var site = await factory.CreateClient().GetFromJsonAsync<List<Testimonial>>("/api/testimonials", TestData.Json);
        var shown = Assert.Single(site!);
        Assert.Equal(("Anna K.", 5, "Van"), (shown.Author, shown.Rating, shown.VehicleCategory));
        Assert.Equal($"/api/photos/{withPhoto.PhotoId}", shown.Photo);
        Assert.Equal(new DateOnly(2026, 11, 2), shown.Date);

        var listed = await admin.GetFromJsonAsync<List<ReviewDto>>("/api/admin/reviews", TestData.Json);
        Assert.Single(listed!);

        // Edited (no longer on the site), then deleted.
        var hidden = await Read<ReviewDto>(await admin.PutAsJsonAsync($"/api/admin/reviews/{created.Id}", new ManualReviewRequest
        {
            AuthorName = "Anna K.", Rating = 3, Comment = "Fine.", Publish = false,
        }, TestData.Json));
        Assert.Equal((3, false), (hidden.Rating, hidden.Published));
        Assert.Empty((await factory.CreateClient().GetFromJsonAsync<List<Testimonial>>("/api/testimonials", TestData.Json))!);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/reviews/{created.Id}")).StatusCode);
        Assert.Empty((await admin.GetFromJsonAsync<List<ReviewDto>>("/api/admin/reviews", TestData.Json))!);
    }

    [Fact]
    public async Task A_review_needs_an_author_and_one_to_five_stars()
    {
        using var factory = new ApiFactory();
        var admin = await factory.CreateAdminClientAsync();

        var noAuthor = await admin.PostAsJsonAsync("/api/admin/reviews", new ManualReviewRequest { AuthorName = " ", Rating = 4 }, TestData.Json);
        var noStars = await admin.PostAsJsonAsync("/api/admin/reviews", new ManualReviewRequest { AuthorName = "Luca", Rating = 0 }, TestData.Json);
        var anonymous = await factory.CreateClient().PostAsJsonAsync("/api/admin/reviews", new ManualReviewRequest { AuthorName = "Luca", Rating = 4 }, TestData.Json);

        Assert.Equal(HttpStatusCode.BadRequest, noAuthor.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noStars.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }
}
