using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Services.Localization;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizationCacheTests
{
    [Theory]
    [InlineData("MenuTranslations", "dashboard")]
    [InlineData("MasterTranslations", "RoomTypes|room-type-1")]
    [InlineData("NotificationTemplates", "booking-confirmation")]
    [InlineData("HotelContent", "hotel-1")]
    public async Task Cache_invalidation_service_clears_language_scoped_translation_entries(string scope, string key)
    {
        var cache = new LocalizationCacheService();
        var audit = new RecordingAuditLogService();
        var service = new LocalizationService(
            new InMemoryLocalizationRepository(),
            cache,
            auditLogService: audit);
        cache.Set(scope, "mr-IN", key, "old");
        cache.Set(scope, "en-IN", key, "english");

        var response = await service.InvalidateTranslationCacheAsync(new TranslationCacheInvalidationRequest
        {
            Scope = scope,
            LanguageCode = "mr-IN"
        }, Guid.NewGuid());

        Assert.Equal(1, response.RemovedCount);
        Assert.False(cache.TryGet(scope, "mr-IN", key, out _));
        Assert.True(cache.TryGet(scope, "en-IN", key, out var english));
        Assert.Equal("english", english);
        Assert.Equal("LocalizationCache", audit.LastRequest?.EntityName);
        Assert.Equal("CacheInvalidation", audit.LastRequest?.ActionType);
    }

    [Fact]
    public async Task Cache_invalidation_can_target_generic_entity_translation_keys()
    {
        var cache = new LocalizationCacheService();
        var service = new LocalizationService(new InMemoryLocalizationRepository(), cache);
        var key = ILocalizationCacheService.BuildKey("PaymentMethods", "1", "PaymentMethodName");
        cache.Set("EntityTranslations", "mr-IN", key, "old");

        var response = await service.InvalidateTranslationCacheAsync(new TranslationCacheInvalidationRequest
        {
            Scope = "EntityTranslations",
            LanguageCode = "mr-IN",
            EntityType = "PaymentMethods",
            EntityId = "1",
            FieldName = "PaymentMethodName"
        });

        Assert.Equal(key, response.Key);
        Assert.Equal(1, response.RemovedCount);
        Assert.False(cache.TryGet("EntityTranslations", "mr-IN", key, out _));
    }

    [Fact]
    public async Task Translation_writes_invalidate_master_cache_and_emit_audit_records()
    {
        var cache = new LocalizationCacheService();
        var audit = new RecordingAuditLogService();
        var service = new LocalizationService(
            new InMemoryLocalizationRepository(),
            cache,
            auditLogService: audit);
        cache.Set("MasterTranslations", "mr-IN", "RoomTypes|room-type-1", "old");

        await service.SaveRoomTypeTranslationAsync(Guid.NewGuid(), new RoomTypeTranslationUpsertRequest
        {
            LanguageCode = "mr-IN",
            RoomTypeName = "Deluxe Room"
        }, Guid.NewGuid());

        Assert.False(cache.TryGet("MasterTranslations", "mr-IN", "RoomTypes|room-type-1", out _));
        Assert.Equal("RoomTypeTranslation", audit.LastRequest?.EntityName);
        Assert.Equal("Update", audit.LastRequest?.ActionType);
    }

    private sealed class RecordingAuditLogService : IAuditLogService
    {
        public AuditLogWriteRequest? LastRequest { get; private set; }

        public Task<Guid> WriteAsync(AuditLogWriteRequest request, CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task<PagedResponse<AuditLogDto>> ListAsync(AuditLogListQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResponse<AuditLogDto>());

        public Task<AuditLogDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<AuditLogDto?>(null);
    }
}
