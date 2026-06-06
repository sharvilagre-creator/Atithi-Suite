using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomPhotoEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomPhotoEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task RoomPhotoUploadListUpdatePrimaryAndDelete_WorkTogether()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var first = await UploadPhotoAsync(client, "room-first.jpg", "First room photo", displayOrder: 1);
        var second = await UploadPhotoAsync(client, "room-second.png", "Second room photo", displayOrder: 2, contentType: "image/png");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        var firstPayload = await first.Content.ReadFromJsonAsync<JsonElement>();
        var secondPayload = await second.Content.ReadFromJsonAsync<JsonElement>();
        var firstId = firstPayload.GetProperty("id").GetGuid();
        var secondId = secondPayload.GetProperty("id").GetGuid();
        Assert.True(firstPayload.GetProperty("isPrimary").GetBoolean());
        Assert.False(secondPayload.GetProperty("isPrimary").GetBoolean());

        var updated = await client.PutAsJsonAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/photos/{secondId}", new
        {
            altText = "Updated second photo",
            displayOrder = 1,
            isPrimary = true
        });
        updated.EnsureSuccessStatusCode();

        var primary = await client.PostAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/photos/{secondId}/primary", null);
        primary.EnsureSuccessStatusCode();

        var list = await client.GetAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/photos");
        list.EnsureSuccessStatusCode();
        var photos = (await list.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Equal(2, photos.Count);
        Assert.Single(photos, item => item.GetProperty("isPrimary").GetBoolean());
        Assert.True(photos.Single(item => item.GetProperty("id").GetGuid() == secondId).GetProperty("isPrimary").GetBoolean());

        var deleted = await client.DeleteAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/photos/{firstId}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var afterDelete = await client.GetAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/photos");
        var remaining = (await afterDelete.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Single(remaining);
        Assert.Equal(secondId, remaining[0].GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task UploadRoomPhoto_WithUnsupportedContentType_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent("not an image"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(file, "file", "room.txt");

        var response = await client.PostAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/photos", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static Task<HttpResponseMessage> UploadPhotoAsync(HttpClient client, string fileName, string altText, int displayOrder, string contentType = "image/jpeg")
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(contentType == "image/png"
            ? [0x89, 0x50, 0x4E, 0x47, 0x01]
            : [0xFF, 0xD8, 0xFF, 0xE0, 0x01]);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        form.Add(new StringContent(altText), "altText");
        form.Add(new StringContent(displayOrder.ToString()), "displayOrder");
        return client.PostAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/photos", form);
    }
}
