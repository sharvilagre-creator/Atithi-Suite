using System.Text.Json;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface ICommunicationService
{
    Task<CommunicationLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<CommunicationPagedResult<NotificationTemplateDto>> GetNotificationTemplatesAsync(NotificationTemplateListQuery query, CancellationToken cancellationToken = default);
    Task<NotificationTemplateDto> CreateNotificationTemplateAsync(UpsertNotificationTemplateRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateNotificationTemplateAsync(Guid id, UpsertNotificationTemplateRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteNotificationTemplateAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class CommunicationService : ICommunicationService
{
    private static readonly string[] TemplateTypes =
    [
        "BookingConfirmation",
        "BookingCancellation",
        "PaymentReceipt",
        "CheckInReminder",
        "CheckoutReminder",
        "NoShowNotification",
        "RefundProcessed",
        "InvoiceGenerated"
    ];

    private static readonly string[] Channels = ["Email", "SMS", "WhatsApp", "Push"];
    private static readonly string[] Statuses = ["Active", "Inactive"];
    private static readonly string[] ExampleVariables =
    [
        "{{GuestName}}",
        "{{BookingNumber}}",
        "{{HotelName}}",
        "{{CheckInDate}}",
        "{{CheckoutDate}}",
        "{{Amount}}",
        "{{PaymentStatus}}",
        "{{HotelPhone}}"
    ];

    private readonly ICommunicationRepository _repo;
    private readonly ILogger<CommunicationService> _logger;

    public CommunicationService(ICommunicationRepository repo, ILogger<CommunicationService> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    public async Task<CommunicationLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default)
    {
        var hotels = await _repo.Hotels
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.Name)
            .Select(x => new CommunicationLookupDto
            {
                Id = x.HotelId.ToString(),
                Code = x.HotelCode ?? string.Empty,
                Name = x.Name,
                Status = x.Status
            })
            .ToListAsync(cancellationToken);

        return new CommunicationLookupsDto
        {
            TemplateTypes = TemplateTypes,
            Channels = Channels,
            Statuses = Statuses,
            ExampleVariables = ExampleVariables,
            Hotels = hotels
        };
    }

    public async Task<CommunicationPagedResult<NotificationTemplateDto>> GetNotificationTemplatesAsync(NotificationTemplateListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _repo.NotificationTemplates.Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            rows = rows.Where(x =>
                x.TemplateCode.ToLower().Contains(search) ||
                x.TemplateName.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.TemplateType))
        {
            var templateType = NormalizeChoice(query.TemplateType, TemplateTypes, "templateType");
            rows = rows.Where(x => x.TemplateType == templateType);
        }

        if (!string.IsNullOrWhiteSpace(query.Channel))
        {
            var channel = NormalizeChoice(query.Channel, Channels, "channel");
            rows = rows.Where(x => x.Channel == channel);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeChoice(query.Status, Statuses, "status");
            rows = rows.Where(x => x.Status == status);
        }

        if (query.HotelId.HasValue)
        {
            var hotelId = query.HotelId.Value;
            if (hotelId == Guid.Empty)
            {
                throw CommunicationValidationException.For("hotelId", "Hotel is required.");
            }
            rows = rows.Where(x => x.HotelId == hotelId);
        }

        rows = ApplySort(rows, query.Sort);
        return await ToPagedResultAsync(rows, query, cancellationToken);
    }

    public async Task<NotificationTemplateDto> CreateNotificationTemplateAsync(UpsertNotificationTemplateRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateNotificationTemplateAsync(request, cancellationToken);
        var code = NormalizeCode(request.TemplateCode);
        var channel = NormalizeChoice(request.Channel, Channels, "channel");
        var languageCode = NormalizeLanguageCode(request.LanguageCode);
        if (await DuplicateExistsAsync(null, request.HotelId, code, channel, languageCode, cancellationToken))
        {
            throw CommunicationConflictException.For("templateCode", $"Template code '{code}' already exists for this hotel, channel, and language.");
        }

        var row = new NotificationTemplate
        {
            Id = Guid.NewGuid(),
            CreatedOnUtc = DateTime.UtcNow
        };
        Apply(row, request);
        _repo.AddNotificationTemplate(row);

        if (row.IsDefault)
        {
            await ClearOtherDefaultsAsync(row, cancellationToken);
        }

        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Notification template {TemplateCode} created", row.TemplateCode);
        return await GetNotificationTemplateDtoAsync(row.Id, cancellationToken);
    }

    public async Task<bool> UpdateNotificationTemplateAsync(Guid id, UpsertNotificationTemplateRequest request, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) return false;
        var row = await _repo.NotificationTemplates.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;

        await ValidateNotificationTemplateAsync(request, cancellationToken);
        var code = NormalizeCode(request.TemplateCode);
        var channel = NormalizeChoice(request.Channel, Channels, "channel");
        var languageCode = NormalizeLanguageCode(request.LanguageCode);
        if (await DuplicateExistsAsync(id, request.HotelId, code, channel, languageCode, cancellationToken))
        {
            throw CommunicationConflictException.For("templateCode", $"Template code '{code}' already exists for this hotel, channel, and language.");
        }

        Apply(row, request);
        row.ModifiedOnUtc = DateTime.UtcNow;

        if (row.IsDefault)
        {
            await ClearOtherDefaultsAsync(row, cancellationToken);
        }

        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Notification template {TemplateCode} updated", row.TemplateCode);
        return true;
    }

    public async Task<bool> DeleteNotificationTemplateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) return false;
        var row = await _repo.NotificationTemplates.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;

        row.IsDeleted = true;
        row.Status = "Inactive";
        row.IsDefault = false;
        row.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Notification template {TemplateCode} soft deleted", row.TemplateCode);
        return true;
    }

    private async Task<NotificationTemplateDto> GetNotificationTemplateDtoAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await _repo.NotificationTemplates
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.HotelId,
                HotelName = x.Hotel == null ? null : x.Hotel.Name,
                x.TemplateCode,
                x.TemplateName,
                x.TemplateType,
                x.Channel,
                x.Subject,
                x.Body,
                x.VariablesJson,
                x.LanguageCode,
                x.IsDefault,
                x.Status
            })
            .SingleAsync(cancellationToken);

        return ToDto(row.Id, row.HotelId, row.HotelName, row.TemplateCode, row.TemplateName, row.TemplateType, row.Channel, row.Subject, row.Body, row.VariablesJson, row.LanguageCode, row.IsDefault, row.Status);
    }

    private async Task ValidateNotificationTemplateAsync(UpsertNotificationTemplateRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.TemplateCode, "Template code is required.", "templateCode");
        ValidateRequired(request.TemplateName, "Template name is required.", "templateName");
        NormalizeChoice(request.TemplateType, TemplateTypes, "templateType");
        NormalizeChoice(request.Channel, Channels, "channel");
        ValidateRequired(request.Body, "Body is required.", "body");
        NormalizeChoice(request.Status, Statuses, "status");
        NormalizeLanguageCode(request.LanguageCode);
        NormalizeVariables(request.AvailableVariables);

        if (request.HotelId.HasValue)
        {
            if (request.HotelId.Value == Guid.Empty)
            {
                throw CommunicationValidationException.For("hotelId", "Hotel is required.");
            }
            if (!await _repo.Hotels.AnyAsync(x => x.HotelId == request.HotelId.Value && !x.IsDeleted, cancellationToken))
            {
                throw CommunicationValidationException.For("hotelId", "Hotel is required.");
            }
        }
    }

    private async Task<bool> DuplicateExistsAsync(Guid? currentId, Guid? hotelId, string code, string channel, string? languageCode, CancellationToken cancellationToken) =>
        await _repo.NotificationTemplates.AnyAsync(x =>
            !x.IsDeleted &&
            (!currentId.HasValue || x.Id != currentId.Value) &&
            x.HotelId == hotelId &&
            x.TemplateCode == code &&
            x.Channel == channel &&
            (x.LanguageCode ?? string.Empty) == (languageCode ?? string.Empty),
            cancellationToken);

    private async Task ClearOtherDefaultsAsync(NotificationTemplate row, CancellationToken cancellationToken)
    {
        var languageCode = row.LanguageCode ?? string.Empty;
        var rows = await _repo.NotificationTemplates
            .Where(x =>
                !x.IsDeleted &&
                x.Id != row.Id &&
                x.IsDefault &&
                x.HotelId == row.HotelId &&
                x.TemplateType == row.TemplateType &&
                x.Channel == row.Channel &&
                (x.LanguageCode ?? string.Empty) == languageCode)
            .ToListAsync(cancellationToken);

        foreach (var other in rows)
        {
            other.IsDefault = false;
            other.ModifiedOnUtc = DateTime.UtcNow;
        }
    }

    private static void Apply(NotificationTemplate row, UpsertNotificationTemplateRequest request)
    {
        row.HotelId = request.HotelId;
        row.TemplateCode = NormalizeCode(request.TemplateCode);
        row.TemplateName = request.TemplateName!.Trim();
        row.TemplateType = NormalizeChoice(request.TemplateType, TemplateTypes, "templateType");
        row.Channel = NormalizeChoice(request.Channel, Channels, "channel");
        row.Subject = TrimToNull(request.Subject);
        row.Body = request.Body!.Trim();
        row.VariablesJson = JsonSerializer.Serialize(NormalizeVariables(request.AvailableVariables));
        row.LanguageCode = NormalizeLanguageCode(request.LanguageCode);
        row.IsDefault = request.IsDefault;
        row.Status = NormalizeChoice(request.Status, Statuses, "status");
    }

    private static IQueryable<NotificationTemplate> ApplySort(IQueryable<NotificationTemplate> rows, string? sort) =>
        (sort?.Trim().ToLowerInvariant()) switch
        {
            "code" or "templatecode" => rows.OrderBy(x => x.TemplateCode),
            "name" or "templatename" => rows.OrderBy(x => x.TemplateName),
            "templatetype" => rows.OrderBy(x => x.TemplateType).ThenBy(x => x.TemplateCode),
            "channel" => rows.OrderBy(x => x.Channel).ThenBy(x => x.TemplateCode),
            "language" or "languagecode" => rows.OrderBy(x => x.LanguageCode).ThenBy(x => x.TemplateCode),
            "status" => rows.OrderBy(x => x.Status).ThenBy(x => x.TemplateCode),
            _ => rows.OrderBy(x => x.TemplateCode)
        };

    private static async Task<CommunicationPagedResult<NotificationTemplateDto>> ToPagedResultAsync(IQueryable<NotificationTemplate> query, NotificationTemplateListQuery listQuery, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, listQuery.Page);
        var requestedSize = listQuery.PageSize ?? listQuery.Size;
        var size = Math.Clamp(requestedSize <= 0 ? 20 : requestedSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new
            {
                x.Id,
                x.HotelId,
                HotelName = x.Hotel == null ? null : x.Hotel.Name,
                x.TemplateCode,
                x.TemplateName,
                x.TemplateType,
                x.Channel,
                x.Subject,
                x.Body,
                x.VariablesJson,
                x.LanguageCode,
                x.IsDefault,
                x.Status
            })
            .ToListAsync(cancellationToken);

        return new CommunicationPagedResult<NotificationTemplateDto>
        {
            Items = rows.Select(x => ToDto(x.Id, x.HotelId, x.HotelName, x.TemplateCode, x.TemplateName, x.TemplateType, x.Channel, x.Subject, x.Body, x.VariablesJson, x.LanguageCode, x.IsDefault, x.Status)).ToList(),
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    private static NotificationTemplateDto ToDto(
        Guid id,
        Guid? hotelId,
        string? hotelName,
        string templateCode,
        string templateName,
        string templateType,
        string channel,
        string? subject,
        string body,
        string? variablesJson,
        string? languageCode,
        bool isDefault,
        string status) => new()
        {
            Id = id,
            HotelId = hotelId,
            HotelName = hotelName,
            TemplateCode = templateCode,
            TemplateName = templateName,
            TemplateType = templateType,
            Channel = channel,
            Subject = subject,
            Body = body,
            AvailableVariables = DeserializeVariables(variablesJson),
            LanguageCode = languageCode,
            IsDefault = isDefault,
            Status = status
        };

    private static string NormalizeCode(string? value) => value?.Trim().ToUpperInvariant() ?? string.Empty;
    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeLanguageCode(string? value)
    {
        var normalized = TrimToNull(value);
        if (normalized?.Length > 10)
        {
            throw CommunicationValidationException.For("languageCode", "Language code must be 10 characters or fewer.");
        }

        return normalized;
    }

    private static string[] NormalizeVariables(IEnumerable<string>? values) =>
        values?
            .Select(value => value.Trim())
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray()
        ?? [];

    private static string[] DeserializeVariables(string? variablesJson)
    {
        if (string.IsNullOrWhiteSpace(variablesJson)) return [];
        try
        {
            return JsonSerializer.Deserialize<string[]>(variablesJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string NormalizeChoice(string? value, IReadOnlyCollection<string> allowed, string field)
    {
        var candidate = string.IsNullOrWhiteSpace(value) ? allowed.First() : value.Trim();
        var normalized = allowed.FirstOrDefault(x => x.Equals(candidate, StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw CommunicationValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }

        return normalized;
    }

    private static void ValidateRequired(string? value, string message, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw CommunicationValidationException.For(field, message);
        }
    }
}

public class CommunicationValidationException : Exception
{
    public CommunicationValidationException(Dictionary<string, string[]> errors, string message) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }

    public static CommunicationValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}

public sealed class CommunicationConflictException : CommunicationValidationException
{
    private CommunicationConflictException(Dictionary<string, string[]> errors, string message) : base(errors, message) { }

    public static new CommunicationConflictException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}
