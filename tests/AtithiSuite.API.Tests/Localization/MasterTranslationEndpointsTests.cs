using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Localization;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class MasterTranslationEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public MasterTranslationEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Room_type_translation_endpoint_upserts_and_reads_marathi_content()
    {
        using var client = ProductionReadinessAuth.Admin(_factory).WithPermissions("admin.manage");
        var roomTypeId = Guid.NewGuid();

        var saveResponse = await client.PutAsJsonAsync($"/api/v1/room-types/{roomTypeId}/translations", new RoomTypeTranslationUpsertRequest
        {
            LanguageCode = "mr-IN",
            RoomTypeName = "डिलक्स रूम",
            Description = "प्रशस्त खोली",
            SeoTitle = "डिलक्स रूम"
        });

        Assert.Equal(HttpStatusCode.OK, saveResponse.StatusCode);
        var saved = await saveResponse.Content.ReadFromJsonAsync<RoomTypeTranslationDto>();
        Assert.Equal("mr-IN", saved!.LanguageCode);
        Assert.Equal("डिलक्स रूम", saved.RoomTypeName);

        var getResponse = await client.GetAsync($"/api/v1/room-types/{roomTypeId}/translations?languageCode=mr-IN");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<RoomTypeTranslationDto>();
        Assert.Equal(saved.RoomTypeName, fetched!.RoomTypeName);
    }

    [Fact]
    public async Task Generic_entity_translation_endpoint_accepts_batch_upsert()
    {
        using var client = ProductionReadinessAuth.Admin(_factory).WithPermissions("admin.manage");

        var response = await client.PutAsJsonAsync("/api/v1/localization/entity-translations", new EntityTranslationBatchUpsertRequest
        {
            Translations =
            [
                new()
                {
                    EntityType = "PaymentMethods",
                    EntityId = "1",
                    FieldName = "PaymentMethodName",
                    LanguageCode = "mr-IN",
                    TranslatedValue = "रोख"
                }
            ]
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = await response.Content.ReadFromJsonAsync<List<EntityTranslationDto>>();
        Assert.Single(saved!);
        Assert.Equal("रोख", saved![0].TranslatedValue);

        var fetched = await client.GetFromJsonAsync<EntityTranslationDto>(
            "/api/v1/localization/entity-translations?entityType=PaymentMethods&entityId=1&fieldName=PaymentMethodName&languageCode=mr-IN");
        Assert.Equal("रोख", fetched!.TranslatedValue);
    }
}
