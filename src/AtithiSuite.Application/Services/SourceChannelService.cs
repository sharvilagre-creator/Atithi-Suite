using System.Globalization;
using System.Linq.Expressions;
using System.Net.Mail;
using AtithiSuite.Application.DTOs.SourceChannels;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface ISourceChannelService
{
    Task<SourceChannelLookupsDto> GetLookupsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        CancellationToken cancellationToken = default);
    Task<SourceChannelPagedResult<BookingSourceDto>> GetBookingSourcesAsync(SourceChannelListQuery query, CancellationToken cancellationToken = default);
    Task<BookingSourceDto> CreateBookingSourceAsync(UpsertBookingSourceRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateBookingSourceAsync(int id, UpsertBookingSourceRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteBookingSourceAsync(int id, CancellationToken cancellationToken = default);
    Task<SourceChannelPagedResult<TravelAgentDto>> GetTravelAgentsAsync(Guid hotelId, SourceChannelListQuery query, CancellationToken cancellationToken = default);
    Task<TravelAgentDto> CreateTravelAgentAsync(Guid hotelId, UpsertTravelAgentRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateTravelAgentAsync(Guid hotelId, Guid id, UpsertTravelAgentRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteTravelAgentAsync(Guid hotelId, Guid id, CancellationToken cancellationToken = default);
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

    public SourceChannelService(
        ISourceChannelRepository repo,
        IMasterDataTranslationService translations,
        ILogger<SourceChannelService> logger)
    {
        _repo = repo;
        _translations = translations;
        _logger = logger;
    }

    public async Task<SourceChannelLookupsDto> GetLookupsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        CancellationToken cancellationToken = default)
    {
        var hotels = await ScopedHotels(currentUserId, canViewAll)
            .OrderBy(x => x.Name)
            .Select(x => new SourceChannelLookupDto
            {
                Id = x.HotelId.ToString(),
                Code = x.HotelCode ?? string.Empty,
                Name = x.Name,
                Status = x.Status
            })
            .ToListAsync(cancellationToken);

        await LocalizeLookupNamesAsync(hotels, "Hotels", "DisplayName", cancellationToken);

        return new SourceChannelLookupsDto
        {
            SourceTypes = SourceTypes,
            AgentTypes = AgentTypes,
            CommissionTypes = CommissionTypes,
            Statuses = Statuses,
            Hotels = hotels
        };
    }

    private IQueryable<Hotel> ScopedHotels(Guid? currentUserId, bool canViewAll)
    {
        var hotels = _repo.Hotels.Where(x => !x.IsDeleted);
        if (canViewAll)
        {
            return hotels;
        }

        return currentUserId is { } userId && userId != Guid.Empty
            ? hotels.Where(AccessibleToUser(userId))
            : hotels.Where(_ => false);
    }

    private static Expression<Func<Hotel, bool>> AccessibleToUser(Guid userId) => hotel =>
        hotel.OwnerId == userId ||
        hotel.StaffAssignments.Any(assignment =>
            assignment.UserId == userId &&
            assignment.CanAccessHotel &&
            assignment.Status == "Active");

    public async Task<SourceChannelPagedResult<BookingSourceDto>> GetBookingSourcesAsync(SourceChannelListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _repo.BookingSources.Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            rows = rows.Where(x =>
                x.BookingSourceCode.ToLower().Contains(search) ||
                x.BookingSourceName.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.SourceType))
        {
            var sourceType = NormalizeChoice(query.SourceType, SourceTypes, "sourceType");
            rows = rows.Where(x => x.SourceType == sourceType);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeChoice(query.Status, Statuses, "status");
            rows = rows.Where(x => x.Status == status);
        }

        rows = ApplyBookingSourceSort(rows, query.Sort);
        var result = await ToPagedResultAsync(rows.Select(x => new BookingSourceDto
        {
            Id = x.Id,
            BookingSourceCode = x.BookingSourceCode,
            BookingSourceName = x.BookingSourceName,
            SourceType = x.SourceType,
            CommissionApplicable = x.CommissionApplicable,
            DefaultCommissionType = x.DefaultCommissionType,
            DefaultCommissionValue = x.DefaultCommissionValue,
            ExternalSourceCode = x.ExternalSourceCode,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        }), query, cancellationToken);
        await LocalizeBookingSourcesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<BookingSourceDto> CreateBookingSourceAsync(UpsertBookingSourceRequest request, CancellationToken cancellationToken = default)
    {
        ValidateBookingSource(request);
        var code = NormalizeCode(request.BookingSourceCode);
        if (await _repo.BookingSources.AnyAsync(x => !x.IsDeleted && x.BookingSourceCode == code, cancellationToken))
        {
            throw SourceChannelConflictException.For("bookingSourceCode", $"Booking source code '{code}' already exists.");
        }

        var row = new BookingSource
        {
            CreatedOnUtc = DateTime.UtcNow
        };
        Apply(row, request);

        _repo.AddBookingSource(row);
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Booking source {BookingSourceCode} created", row.BookingSourceCode);
        return ToDto(row);
    }

    public async Task<bool> UpdateBookingSourceAsync(int id, UpsertBookingSourceRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.BookingSources.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;

        ValidateBookingSource(request);
        var code = NormalizeCode(request.BookingSourceCode);
        if (await _repo.BookingSources.AnyAsync(x => x.Id != id && !x.IsDeleted && x.BookingSourceCode == code, cancellationToken))
        {
            throw SourceChannelConflictException.For("bookingSourceCode", $"Booking source code '{code}' already exists.");
        }

        Apply(row, request);
        row.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Booking source {BookingSourceCode} updated", row.BookingSourceCode);
        return true;
    }

    public async Task<bool> DeleteBookingSourceAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.BookingSources.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;

        row.IsDeleted = true;
        row.Status = "Inactive";
        row.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Booking source {BookingSourceCode} soft deleted", row.BookingSourceCode);
        return true;
    }

    public async Task<SourceChannelPagedResult<TravelAgentDto>> GetTravelAgentsAsync(Guid hotelId, SourceChannelListQuery query, CancellationToken cancellationToken = default)
    {
        ValidateHotelId(hotelId);
        var rows = _repo.TravelAgents.Where(x => !x.IsDeleted && x.HotelId == hotelId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            rows = rows.Where(x =>
                x.AgentCode.ToLower().Contains(search) ||
                x.AgentName.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.AgentType))
        {
            var agentType = NormalizeChoice(query.AgentType, AgentTypes, "agentType");
            rows = rows.Where(x => x.AgentType == agentType);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeChoice(query.Status, AgentStatuses, "status");
            rows = rows.Where(x => x.Status == status);
        }

        rows = ApplyTravelAgentSort(rows, query.Sort);
        var result = await ToPagedResultAsync(rows.Select(x => new TravelAgentDto
        {
            Id = x.Id,
            HotelId = x.HotelId,
            HotelName = x.Hotel.Name,
            AgentCode = x.AgentCode,
            AgentName = x.AgentName,
            AgentType = x.AgentType,
            ContactPersonName = x.ContactPersonName,
            ContactEmail = x.Email,
            ContactPhone = x.Phone,
            CommissionType = x.CommissionType,
            CommissionValue = x.CommissionValue,
            PaymentTermsDays = x.PaymentTermsDays,
            ExternalAgentCode = x.ExternalAgentCode,
            Status = x.Status,
            Remarks = x.Remarks
        }), query, cancellationToken);
        await LocalizeTravelAgentsAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<TravelAgentDto> CreateTravelAgentAsync(Guid hotelId, UpsertTravelAgentRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateHotelExistsAsync(hotelId, cancellationToken);
        ValidateTravelAgent(request);
        var code = NormalizeCode(request.AgentCode);
        if (await _repo.TravelAgents.AnyAsync(x => x.HotelId == hotelId && !x.IsDeleted && x.AgentCode == code, cancellationToken))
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

        _repo.AddTravelAgent(row);
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Travel agent {AgentCode} created for hotel {HotelId}", row.AgentCode, hotelId);
        return await GetTravelAgentDtoAsync(hotelId, row.Id, cancellationToken);
    }

    public async Task<bool> UpdateTravelAgentAsync(Guid hotelId, Guid id, UpsertTravelAgentRequest request, CancellationToken cancellationToken = default)
    {
        ValidateHotelId(hotelId);
        var row = await _repo.TravelAgents.FirstOrDefaultAsync(x => x.Id == id && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (row is null) return false;

        ValidateTravelAgent(request);
        var code = NormalizeCode(request.AgentCode);
        if (await _repo.TravelAgents.AnyAsync(x => x.Id != id && x.HotelId == hotelId && !x.IsDeleted && x.AgentCode == code, cancellationToken))
        {
            throw SourceChannelConflictException.For("agentCode", $"Agent code '{code}' already exists for this hotel.");
        }

        Apply(row, request);
        row.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Travel agent {AgentCode} updated for hotel {HotelId}", row.AgentCode, hotelId);
        return true;
    }

    public async Task<bool> DeleteTravelAgentAsync(Guid hotelId, Guid id, CancellationToken cancellationToken = default)
    {
        ValidateHotelId(hotelId);
        var row = await _repo.TravelAgents.FirstOrDefaultAsync(x => x.Id == id && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (row is null) return false;

        row.IsDeleted = true;
        row.Status = "Inactive";
        row.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Travel agent {AgentCode} soft deleted for hotel {HotelId}", row.AgentCode, hotelId);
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

    private async Task<TravelAgentDto> GetTravelAgentDtoAsync(Guid hotelId, Guid id, CancellationToken cancellationToken) =>
        await _repo.TravelAgents
            .Where(x => x.Id == id && x.HotelId == hotelId)
            .Select(x => new TravelAgentDto
            {
                Id = x.Id,
                HotelId = x.HotelId,
                HotelName = x.Hotel.Name,
                AgentCode = x.AgentCode,
                AgentName = x.AgentName,
                AgentType = x.AgentType,
                ContactPersonName = x.ContactPersonName,
                ContactEmail = x.Email,
                ContactPhone = x.Phone,
                CommissionType = x.CommissionType,
                CommissionValue = x.CommissionValue,
                PaymentTermsDays = x.PaymentTermsDays,
                ExternalAgentCode = x.ExternalAgentCode,
                Status = x.Status,
                Remarks = x.Remarks
            })
            .SingleAsync(cancellationToken);

    private async Task ValidateHotelExistsAsync(Guid hotelId, CancellationToken cancellationToken)
    {
        ValidateHotelId(hotelId);
        if (!await _repo.Hotels.AnyAsync(x => x.HotelId == hotelId && !x.IsDeleted, cancellationToken))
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

    private static IQueryable<BookingSource> ApplyBookingSourceSort(IQueryable<BookingSource> rows, string? sort) =>
        (sort?.Trim().ToLowerInvariant()) switch
        {
            "code" or "bookingsourcecode" => rows.OrderBy(x => x.BookingSourceCode),
            "name" or "bookingsourcename" => rows.OrderBy(x => x.BookingSourceName),
            "sourcetype" => rows.OrderBy(x => x.SourceType).ThenBy(x => x.DisplayOrder),
            "status" => rows.OrderBy(x => x.Status).ThenBy(x => x.DisplayOrder),
            _ => rows.OrderBy(x => x.DisplayOrder).ThenBy(x => x.BookingSourceCode)
        };

    private static IQueryable<TravelAgent> ApplyTravelAgentSort(IQueryable<TravelAgent> rows, string? sort) =>
        (sort?.Trim().ToLowerInvariant()) switch
        {
            "code" or "agentcode" => rows.OrderBy(x => x.AgentCode),
            "name" or "agentname" => rows.OrderBy(x => x.AgentName),
            "agenttype" => rows.OrderBy(x => x.AgentType).ThenBy(x => x.AgentCode),
            "status" => rows.OrderBy(x => x.Status).ThenBy(x => x.AgentCode),
            _ => rows.OrderBy(x => x.AgentCode)
        };

    private static async Task<SourceChannelPagedResult<T>> ToPagedResultAsync<T>(IQueryable<T> query, SourceChannelListQuery listQuery, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, listQuery.Page);
        var requestedSize = listQuery.PageSize ?? listQuery.Size;
        var size = Math.Clamp(requestedSize <= 0 ? 20 : requestedSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);
        return new SourceChannelPagedResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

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
