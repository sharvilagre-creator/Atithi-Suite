using System.Globalization;
using System.Net.Mail;
using AtithiSuite.Application.Caching;
using AtithiSuite.Application.DTOs.SourceChannels;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface ISourceChannelService
{
    Task<SourceChannelLookupsDto> GetLookupsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<SourceChannelPagedResult<BookingSourceDto>> GetBookingSourcesAsync(SourceChannelListQuery query, CancellationToken cancellationToken = default);
    Task<BookingSourceDto> CreateBookingSourceAsync(UpsertBookingSourceRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateBookingSourceAsync(int id, UpsertBookingSourceRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteBookingSourceAsync(int id, CancellationToken cancellationToken = default);
    Task<SourceChannelPagedResult<TravelAgentDto>> GetTravelAgentsAsync(
        Guid hotelId,
        SourceChannelListQuery query,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<TravelAgentDto> CreateTravelAgentAsync(
        Guid hotelId,
        UpsertTravelAgentRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<bool> UpdateTravelAgentAsync(
        Guid hotelId,
        Guid id,
        UpsertTravelAgentRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<bool> DeleteTravelAgentAsync(
        Guid hotelId,
        Guid id,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
}

public sealed class SourceChannelService : ISourceChannelService
{
    private static readonly string[] SourceTypes = ["Direct", "OTA", "Agent", "Corporate", "Internal", "Mobile", "Website"];
    private static readonly string[] AgentTypes = ["TravelAgent", "OTA", "CorporateAgent", "LocalAgent", "ChannelManager"];
    private static readonly string[] CommissionTypes = ["None", "Percentage", "FixedAmount", "PerBooking", "PerNight"];
    private static readonly string[] Statuses = ["Active", "Inactive"];
    private static readonly string[] AgentStatuses = ["Active", "Inactive", "Blocked"];

    private readonly ISourceChannelRepository _repo;
    private readonly IMasterDataTranslationService _translations;
    private readonly ILogger<SourceChannelService> _logger;
    private readonly IAppCache? _cache;
    private readonly ICacheInvalidator? _cacheInvalidator;

    public SourceChannelService(
        ISourceChannelRepository repo,
        IMasterDataTranslationService translations,
        ILogger<SourceChannelService> logger,
        IAppCache? cache = null,
        ICacheInvalidator? cacheInvalidator = null)
    {
        _repo = repo;
        _translations = translations;
        _logger = logger;
        _cache = cache;
        _cacheInvalidator = cacheInvalidator;
    }

    private static CacheKeyScope SourceChannelScope { get; } = new(AccessScope: "source-channel");

    private Task<T> CachedSourceChannelAsync<T>(
        string valueKey,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken) =>
        _cache is null
            ? factory(cancellationToken)
            : _cache.GetOrCreateAsync(CacheDomain.MasterData, SourceChannelScope, valueKey, factory, cancellationToken: cancellationToken);

    private Task InvalidateSourceChannelAsync(string reason, CancellationToken cancellationToken) =>
        _cacheInvalidator?.InvalidateAsync(CacheDomain.MasterData, SourceChannelScope, reason, cancellationToken)
        ?? Task.CompletedTask;

    public async Task<SourceChannelLookupsDto> GetLookupsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        return await CachedSourceChannelAsync(
            $"lookups:{CurrentLanguageCode()}:{AccessScopeKey(currentUserId, canViewAll, hotelAccessIds)}",
            LoadAsync,
            cancellationToken);

        async Task<SourceChannelLookupsDto> LoadAsync(CancellationToken token)
        {
        var hotels = (await _repo.ListHotelsAsync(
                AccessScope(currentUserId, canViewAll, hotelAccessIds),
                token))
            .Select(x => new SourceChannelLookupDto
            {
                Id = x.HotelId.ToString(),
                Code = x.HotelCode ?? string.Empty,
                Name = x.Name,
                Status = x.Status
            })
            .ToList();

        await LocalizeLookupNamesAsync(hotels, "Hotels", "DisplayName", token);

        return new SourceChannelLookupsDto
        {
            SourceTypes = SourceTypes,
            AgentTypes = AgentTypes,
            CommissionTypes = CommissionTypes,
            Statuses = Statuses,
            Hotels = hotels
        };
        }
    }

    private static SourceChannelAccessScope AccessScope(
        Guid? currentUserId,
        bool canViewAll,
        IReadOnlyCollection<Guid>? hotelAccessIds) =>
        new(currentUserId, canViewAll, hotelAccessIds);

    private static string AccessScopeKey(Guid? currentUserId, bool canViewAll, IReadOnlyCollection<Guid>? hotelAccessIds) =>
        canViewAll
            ? "all"
            : $"{currentUserId:N}:{string.Join(',', (hotelAccessIds ?? Array.Empty<Guid>()).OrderBy(id => id).Select(id => id.ToString("N")))}";

    private static string ListQueryKey(SourceChannelListQuery query) =>
        $"{Math.Max(1, query.Page)}:{Math.Clamp(query.Size, 1, 100)}:{TrimToNull(query.Search)}:{TrimToNull(query.Status)}:{TrimToNull(query.Sort)}:{TrimToNull(query.SourceType)}:{TrimToNull(query.AgentType)}";

    public async Task<SourceChannelPagedResult<BookingSourceDto>> GetBookingSourcesAsync(SourceChannelListQuery query, CancellationToken cancellationToken = default)
    {
        return await CachedSourceChannelAsync($"booking-sources:{CurrentLanguageCode()}:{ListQueryKey(query)}", LoadAsync, cancellationToken);

        async Task<SourceChannelPagedResult<BookingSourceDto>> LoadAsync(CancellationToken token)
        {
        string? sourceType = null;
        if (!string.IsNullOrWhiteSpace(query.SourceType))
        {
            sourceType = NormalizeChoice(query.SourceType, SourceTypes, "sourceType");
        }

        string? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            status = NormalizeChoice(query.Status, Statuses, "status");
        }

        var (page, size) = PageAndSize(query);
        var result = await _repo.ListBookingSourcesAsync(
            new SourceChannelBookingSourceListQuery(
                TrimToNull(query.Search),
                sourceType,
                status,
                TrimToNull(query.Sort),
                page,
                size),
            token);
        var items = result.Items.Select(ToDto).ToList();
        await LocalizeBookingSourcesAsync(items, token);
        return ToPagedResult(items, result.TotalCount, page, size);
        }
    }

    public async Task<BookingSourceDto> CreateBookingSourceAsync(UpsertBookingSourceRequest request, CancellationToken cancellationToken = default)
    {
        ValidateBookingSource(request);
        var code = NormalizeCode(request.BookingSourceCode);
        if (await _repo.BookingSourceCodeExistsAsync(code, cancellationToken: cancellationToken))
        {
            throw SourceChannelConflictException.For("bookingSourceCode", $"Booking source code '{code}' already exists.");
        }

        var row = new BookingSource
        {
            CreatedOnUtc = DateTime.UtcNow
        };
        Apply(row, request);

        row.Id = await _repo.CreateBookingSourceAsync(row, cancellationToken);
        _logger.LogInformation("Booking source {BookingSourceCode} created", row.BookingSourceCode);
        await InvalidateSourceChannelAsync("booking-source-created", cancellationToken);
        return ToDto(row);
    }

    public async Task<bool> UpdateBookingSourceAsync(int id, UpsertBookingSourceRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetBookingSourceAsync(id, cancellationToken);
        if (row is null) return false;

        ValidateBookingSource(request);
        var code = NormalizeCode(request.BookingSourceCode);
        if (await _repo.BookingSourceCodeExistsAsync(code, id, cancellationToken))
        {
            throw SourceChannelConflictException.For("bookingSourceCode", $"Booking source code '{code}' already exists.");
        }

        Apply(row, request);
        row.ModifiedOnUtc = DateTime.UtcNow;
        if (!await _repo.UpdateBookingSourceAsync(row, cancellationToken))
        {
            return false;
        }

        _logger.LogInformation("Booking source {BookingSourceCode} updated", row.BookingSourceCode);
        await InvalidateSourceChannelAsync("booking-source-updated", cancellationToken);
        return true;
    }

    public async Task<bool> DeleteBookingSourceAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetBookingSourceAsync(id, cancellationToken);
        if (row is null) return false;

        if (!await _repo.SoftDeleteBookingSourceAsync(id, DateTime.UtcNow, cancellationToken))
        {
            return false;
        }

        _logger.LogInformation("Booking source {BookingSourceCode} soft deleted", row.BookingSourceCode);
        await InvalidateSourceChannelAsync("booking-source-deleted", cancellationToken);
        return true;
    }

    public async Task<SourceChannelPagedResult<TravelAgentDto>> GetTravelAgentsAsync(
        Guid hotelId,
        SourceChannelListQuery query,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        return await CachedSourceChannelAsync($"travel-agents:{CurrentLanguageCode()}:{hotelId:N}:{AccessScopeKey(currentUserId, canViewAll, hotelAccessIds)}:{ListQueryKey(query)}", LoadAsync, cancellationToken);

        async Task<SourceChannelPagedResult<TravelAgentDto>> LoadAsync(CancellationToken token)
        {
        ValidateHotelId(hotelId);
        string? agentType = null;
        if (!string.IsNullOrWhiteSpace(query.AgentType))
        {
            agentType = NormalizeChoice(query.AgentType, AgentTypes, "agentType");
        }

        string? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            status = NormalizeChoice(query.Status, AgentStatuses, "status");
        }

        var (page, size) = PageAndSize(query);
        var result = await _repo.ListTravelAgentsAsync(
            new SourceChannelTravelAgentListQuery(
                hotelId,
                TrimToNull(query.Search),
                agentType,
                status,
                TrimToNull(query.Sort),
                page,
                size,
                AccessScope(currentUserId, canViewAll, hotelAccessIds)),
            token);
        var items = result.Items.Select(ToDto).ToList();
        await LocalizeTravelAgentsAsync(items, token);
        return ToPagedResult(items, result.TotalCount, page, size);
        }
    }

    public async Task<TravelAgentDto> CreateTravelAgentAsync(
        Guid hotelId,
        UpsertTravelAgentRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        await ValidateHotelExistsAsync(hotelId, currentUserId, canViewAll, hotelAccessIds, cancellationToken);
        ValidateTravelAgent(request);
        var code = NormalizeCode(request.AgentCode);
        if (await _repo.TravelAgentCodeExistsAsync(hotelId, code, cancellationToken: cancellationToken))
        {
            throw SourceChannelConflictException.For("agentCode", $"Agent code '{code}' already exists for this hotel.");
        }

        var row = new TravelAgent
        {
            Id = Guid.NewGuid(),
            HotelId = hotelId,
            CreatedOnUtc = DateTime.UtcNow
        };
        Apply(row, request);

        await _repo.CreateTravelAgentAsync(row, cancellationToken);
        _logger.LogInformation("Travel agent {AgentCode} created for hotel {HotelId}", row.AgentCode, hotelId);
        await InvalidateSourceChannelAsync("travel-agent-created", cancellationToken);
        return await GetTravelAgentDtoAsync(
            hotelId,
            row.Id,
            AccessScope(currentUserId, canViewAll, hotelAccessIds),
            cancellationToken);
    }

    public async Task<bool> UpdateTravelAgentAsync(
        Guid hotelId,
        Guid id,
        UpsertTravelAgentRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        ValidateHotelId(hotelId);
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var existing = await _repo.GetTravelAgentAsync(hotelId, id, accessScope, cancellationToken);
        var row = existing is null ? null : ToEntity(existing);
        if (row is null) return false;

        ValidateTravelAgent(request);
        var code = NormalizeCode(request.AgentCode);
        if (await _repo.TravelAgentCodeExistsAsync(hotelId, code, id, cancellationToken))
        {
            throw SourceChannelConflictException.For("agentCode", $"Agent code '{code}' already exists for this hotel.");
        }

        Apply(row, request);
        row.ModifiedOnUtc = DateTime.UtcNow;
        if (!await _repo.UpdateTravelAgentAsync(row, cancellationToken))
        {
            return false;
        }

        _logger.LogInformation("Travel agent {AgentCode} updated for hotel {HotelId}", row.AgentCode, hotelId);
        await InvalidateSourceChannelAsync("travel-agent-updated", cancellationToken);
        return true;
    }

    public async Task<bool> DeleteTravelAgentAsync(
        Guid hotelId,
        Guid id,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        ValidateHotelId(hotelId);
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var row = await _repo.GetTravelAgentAsync(hotelId, id, accessScope, cancellationToken);
        if (row is null) return false;

        if (!await _repo.SoftDeleteTravelAgentAsync(hotelId, id, DateTime.UtcNow, accessScope, cancellationToken))
        {
            return false;
        }

        _logger.LogInformation("Travel agent {AgentCode} soft deleted for hotel {HotelId}", row.AgentCode, hotelId);
        await InvalidateSourceChannelAsync("travel-agent-deleted", cancellationToken);
        return true;
    }

    private async Task LocalizeBookingSourcesAsync(IEnumerable<BookingSourceDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.BookingSourceName = await _translations.TranslateOrDefaultAsync(
                "BookingSources",
                item.Id.ToString(CultureInfo.InvariantCulture),
                "BookingSourceName",
                item.BookingSourceName,
                languageCode,
                cancellationToken);
        }
    }

    private async Task LocalizeTravelAgentsAsync(IEnumerable<TravelAgentDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.HotelName = await _translations.TranslateOrDefaultAsync("Hotels", item.HotelId.ToString(), "DisplayName", item.HotelName, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeLookupNamesAsync(IEnumerable<SourceChannelLookupDto> items, string entityType, string fieldName, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.Name = await _translations.TranslateOrDefaultAsync(entityType, item.Id, fieldName, item.Name, languageCode, cancellationToken);
        }
    }

    private static string CurrentLanguageCode() =>
        LocalizationService.NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name);

    private async Task<TravelAgentDto> GetTravelAgentDtoAsync(
        Guid hotelId,
        Guid id,
        SourceChannelAccessScope accessScope,
        CancellationToken cancellationToken)
    {
        var row = await _repo.GetTravelAgentAsync(hotelId, id, accessScope, cancellationToken)
            ?? throw SourceChannelValidationException.For("travelAgent", "Travel agent is required.");
        var dto = ToDto(row);
        await LocalizeTravelAgentsAsync([dto], cancellationToken);
        return dto;
    }

    private async Task ValidateHotelExistsAsync(
        Guid hotelId,
        Guid? currentUserId,
        bool canViewAll,
        IReadOnlyCollection<Guid>? hotelAccessIds,
        CancellationToken cancellationToken)
    {
        ValidateHotelId(hotelId);
        if (!await _repo.HotelExistsAsync(hotelId, AccessScope(currentUserId, canViewAll, hotelAccessIds), cancellationToken))
        {
            throw SourceChannelValidationException.For("hotelId", "Hotel is required.");
        }
    }

    private static void ValidateBookingSource(UpsertBookingSourceRequest request)
    {
        ValidateRequired(request.BookingSourceCode, "Booking source code is required.", "bookingSourceCode");
        ValidateRequired(request.BookingSourceName, "Booking source name is required.", "bookingSourceName");
        NormalizeChoice(request.SourceType, SourceTypes, "sourceType");
        NormalizeChoice(request.Status, Statuses, "status");
        ValidateCommission(request.CommissionApplicable, request.DefaultCommissionType, request.DefaultCommissionValue, "defaultCommissionValue");
    }

    private static void ValidateTravelAgent(UpsertTravelAgentRequest request)
    {
        ValidateRequired(request.AgentCode, "Agent code is required.", "agentCode");
        ValidateRequired(request.AgentName, "Agent name is required.", "agentName");
        NormalizeChoice(request.AgentType, AgentTypes, "agentType");
        NormalizeChoice(request.Status, AgentStatuses, "status");
        ValidateEmail(request.ContactEmail);
        if (request.PaymentTermsDays is < 0)
        {
            throw SourceChannelValidationException.For("paymentTermsDays", "Payment terms days must be zero or greater.");
        }
        ValidateCommission(!string.Equals(request.CommissionType?.Trim(), "None", StringComparison.OrdinalIgnoreCase), request.CommissionType, request.CommissionValue, "commissionValue");
    }

    private static void ValidateCommission(bool applicable, string? type, decimal? value, string valueField)
    {
        var commissionType = NormalizeChoice(type, CommissionTypes, "commissionType");
        if (value is < 0)
        {
            throw SourceChannelValidationException.For(valueField, "Commission value must be zero or greater.");
        }
        if (commissionType == "Percentage" && value is > 100)
        {
            throw SourceChannelValidationException.For(valueField, "Percentage commission cannot exceed 100.");
        }
        if (applicable && commissionType != "None" && value is null)
        {
            throw SourceChannelValidationException.For(valueField, "Commission value is required for the selected commission type.");
        }
    }

    private static void ValidateEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        try
        {
            _ = new MailAddress(value.Trim());
        }
        catch (FormatException)
        {
            throw SourceChannelValidationException.For("contactEmail", "Contact email must be a valid email address.");
        }
    }

    private static void ValidateHotelId(Guid hotelId)
    {
        if (hotelId == Guid.Empty)
        {
            throw SourceChannelValidationException.For("hotelId", "Hotel is required.");
        }
    }

    private static void Apply(BookingSource row, UpsertBookingSourceRequest request)
    {
        var commissionType = NormalizeChoice(request.DefaultCommissionType, CommissionTypes, "commissionType");
        row.BookingSourceCode = NormalizeCode(request.BookingSourceCode);
        row.BookingSourceName = request.BookingSourceName!.Trim();
        row.SourceType = NormalizeChoice(request.SourceType, SourceTypes, "sourceType");
        row.CommissionApplicable = request.CommissionApplicable;
        row.DefaultCommissionType = commissionType;
        row.DefaultCommissionValue = commissionType == "None" && request.DefaultCommissionValue is null ? 0 : request.DefaultCommissionValue;
        row.ExternalSourceCode = TrimToNull(request.ExternalSourceCode);
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeChoice(request.Status, Statuses, "status");
    }

    private static void Apply(TravelAgent row, UpsertTravelAgentRequest request)
    {
        var commissionType = NormalizeChoice(request.CommissionType, CommissionTypes, "commissionType");
        row.AgentCode = NormalizeCode(request.AgentCode);
        row.AgentName = request.AgentName!.Trim();
        row.AgentType = NormalizeChoice(request.AgentType, AgentTypes, "agentType");
        row.ContactPersonName = TrimToNull(request.ContactPersonName);
        row.Email = TrimToNull(request.ContactEmail);
        row.Phone = TrimToNull(request.ContactPhone);
        row.CommissionType = commissionType;
        row.CommissionValue = commissionType == "None" && request.CommissionValue is null ? 0 : request.CommissionValue;
        row.PaymentTermsDays = request.PaymentTermsDays;
        row.ExternalAgentCode = TrimToNull(request.ExternalAgentCode);
        row.Status = NormalizeChoice(request.Status, AgentStatuses, "status");
        row.Remarks = TrimToNull(request.Remarks);
    }

    private static BookingSourceDto ToDto(BookingSource row) => new()
    {
        Id = row.Id,
        BookingSourceCode = row.BookingSourceCode,
        BookingSourceName = row.BookingSourceName,
        SourceType = row.SourceType,
        CommissionApplicable = row.CommissionApplicable,
        DefaultCommissionType = row.DefaultCommissionType,
        DefaultCommissionValue = row.DefaultCommissionValue,
        ExternalSourceCode = row.ExternalSourceCode,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static TravelAgentDto ToDto(TravelAgentRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        AgentCode = row.AgentCode,
        AgentName = row.AgentName,
        AgentType = row.AgentType,
        ContactPersonName = row.ContactPersonName,
        ContactEmail = row.Email,
        ContactPhone = row.Phone,
        CommissionType = row.CommissionType,
        CommissionValue = row.CommissionValue,
        PaymentTermsDays = row.PaymentTermsDays,
        ExternalAgentCode = row.ExternalAgentCode,
        Status = row.Status,
        Remarks = row.Remarks
    };

    private static TravelAgent ToEntity(TravelAgentRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        AgentCode = row.AgentCode,
        AgentName = row.AgentName,
        AgentType = row.AgentType,
        ContactPersonName = row.ContactPersonName,
        Email = row.Email,
        Phone = row.Phone,
        BillingAddress = row.BillingAddress,
        TaxRegistrationNumber = row.TaxRegistrationNumber,
        CommissionType = row.CommissionType,
        CommissionValue = row.CommissionValue,
        PaymentTermsDays = row.PaymentTermsDays,
        ExternalAgentCode = row.ExternalAgentCode,
        Status = row.Status,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedBy = row.ModifiedBy,
        ModifiedOnUtc = row.ModifiedOnUtc,
        IsDeleted = row.IsDeleted,
        Remarks = row.Remarks,
        RowVersion = row.RowVersion
    };

    private static (int Page, int Size) PageAndSize(SourceChannelListQuery listQuery)
    {
        var page = Math.Max(1, listQuery.Page);
        var requestedSize = listQuery.PageSize ?? listQuery.Size;
        var size = Math.Clamp(requestedSize <= 0 ? 20 : requestedSize, 1, 100);
        return (page, size);
    }

    private static SourceChannelPagedResult<T> ToPagedResult<T>(IReadOnlyList<T> items, int total, int page, int size) =>
        new()
        {
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };

    private static string NormalizeCode(string? value) => value?.Trim().ToUpperInvariant() ?? string.Empty;
    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeChoice(string? value, IReadOnlyCollection<string> allowed, string field)
    {
        var candidate = string.IsNullOrWhiteSpace(value) ? allowed.First() : value.Trim();
        var normalized = allowed.FirstOrDefault(x => x.Equals(candidate, StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw SourceChannelValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }

        return normalized;
    }

    private static void ValidateRequired(string? value, string message, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw SourceChannelValidationException.For(field, message);
        }
    }
}

public class SourceChannelValidationException : Exception
{
    public SourceChannelValidationException(Dictionary<string, string[]> errors, string message) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }

    public static SourceChannelValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}

public sealed class SourceChannelConflictException : SourceChannelValidationException
{
    private SourceChannelConflictException(Dictionary<string, string[]> errors, string message) : base(errors, message) { }

    public static new SourceChannelConflictException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}
