using System.Linq.Expressions;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface ICommunicationService
{
    Task<CommunicationLookupsDto> GetLookupsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        CancellationToken cancellationToken = default);
    Task<CommunicationPagedResult<NotificationTemplateDto>> GetNotificationTemplatesAsync(NotificationTemplateListQuery query, CancellationToken cancellationToken = default);
    Task<NotificationTemplateDto> CreateNotificationTemplateAsync(UpsertNotificationTemplateRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateNotificationTemplateAsync(Guid id, UpsertNotificationTemplateRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteNotificationTemplateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<NotificationTemplatePreviewResponse> PreviewNotificationTemplateAsync(Guid id, NotificationTemplatePreviewRequest request, CancellationToken cancellationToken = default);
    Task<NotificationOperationResponse> TestSendNotificationTemplateAsync(Guid id, NotificationTemplateTestSendRequest request, Guid actorId, CancellationToken cancellationToken = default);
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
        "PaymentDueReminder",
        "HoldExpiryReminder",
        "NoShowNotification",
        "HousekeepingAlert",
        "MaintenanceAlert",
        "DailyManagerSummary",
        "RefundProcessed",
        "InvoiceGenerated",
        "InAppNotification"
    ];

    private static readonly string[] Channels = ["Email", "SMS", "WhatsApp", "Push", "InApp"];
    private static readonly string[] Statuses = ["Active", "Inactive"];
    private static readonly string[] ExampleVariables =
    [
        "{{GuestName}}",
        "{{BookingNumber}}",
        "{{HotelName}}",
        "{{CheckInDate}}",
        "{{CheckoutDate}}",
        "{{Amount}}",
        "{{PaymentAmount}}",
        "{{InvoiceNumber}}",
        "{{RoomNumber}}",
        "{{TaskNumber}}",
        "{{DashboardLink}}",
        "{{PaymentStatus}}",
        "{{HotelPhone}}"
    ];

    private readonly ICommunicationRepository _repo;
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationRenderingService _renderer;
    private readonly INotificationEventPublisher _eventPublisher;
    private readonly ILogger<CommunicationService> _logger;
    private readonly IAuditLogService? _auditLogService;

    public CommunicationService(
        ICommunicationRepository repo,
        INotificationRepository notificationRepository,
        INotificationRenderingService renderer,
        INotificationEventPublisher eventPublisher,
        ILogger<CommunicationService> logger,
        IAuditLogService? auditLogService = null)
    {
        _repo = repo;
        _notificationRepository = notificationRepository;
        _renderer = renderer;
        _eventPublisher = eventPublisher;
        _logger = logger;
        _auditLogService = auditLogService;
    }

    public async Task<CommunicationLookupsDto> GetLookupsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        CancellationToken cancellationToken = default)
    {
        var hotels = await ScopedHotels(currentUserId, canViewAll)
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

    public async Task<CommunicationPagedResult<NotificationTemplateDto>> GetNotificationTemplatesAsync(NotificationTemplateListQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var requestedSize = query.PageSize ?? query.Size;
        var size = Math.Clamp(requestedSize <= 0 ? 20 : requestedSize, 1, 100);
        var variables = await GetVariablesByTemplateTypeAsync(null, cancellationToken);
        var result = await _notificationRepository.GetTemplatesAsync(new NotificationTemplateListCommand
        {
            Page = page,
            PageSize = size,
            HotelId = query.HotelId,
            TemplateType = NormalizeOptionalChoice(query.TemplateType, TemplateTypes, "templateType"),
            Channel = NormalizeOptionalChoice(query.Channel, Channels, "channel"),
            Status = NormalizeOptionalChoice(query.Status, Statuses, "status"),
            Search = TrimToNull(query.Search),
            Sort = TrimToNull(query.Sort)
        }, cancellationToken);

        return new CommunicationPagedResult<NotificationTemplateDto>
        {
            Items = result.Items.Select(row => ToDto(row, variables)).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            Size = size,
            PageSize = size
        };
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

        var saved = await _notificationRepository.SaveTemplateAsync(ToSaveCommand(null, request), cancellationToken)
            ?? throw CommunicationValidationException.For("templateCode", "Notification template could not be saved.");

        _logger.LogInformation("Notification template {TemplateCode} created", saved.TemplateCode);
        await AuditLogWriter.WriteAsync(_auditLogService, "NotificationTemplate", AuditLogWriter.Create, hotelId: saved.HotelId, entityId: saved.Id, newValue: new
        {
            saved.Id,
            saved.HotelId,
            saved.TemplateCode,
            saved.TemplateType,
            saved.Channel,
            saved.LanguageCode,
            saved.Status
        }, cancellationToken: cancellationToken);
        return ToDto(saved, await GetVariablesByTemplateTypeAsync(saved.TemplateType, cancellationToken));
    }

    public async Task<bool> UpdateNotificationTemplateAsync(Guid id, UpsertNotificationTemplateRequest request, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) return false;

        await ValidateNotificationTemplateAsync(request, cancellationToken);
        var code = NormalizeCode(request.TemplateCode);
        var channel = NormalizeChoice(request.Channel, Channels, "channel");
        var languageCode = NormalizeLanguageCode(request.LanguageCode);
        if (await DuplicateExistsAsync(id, request.HotelId, code, channel, languageCode, cancellationToken))
        {
            throw CommunicationConflictException.For("templateCode", $"Template code '{code}' already exists for this hotel, channel, and language.");
        }

        var saved = await _notificationRepository.SaveTemplateAsync(ToSaveCommand(id, request), cancellationToken);
        if (saved is null) return false;

        _logger.LogInformation("Notification template {TemplateCode} updated", saved.TemplateCode);
        await AuditLogWriter.WriteAsync(_auditLogService, "NotificationTemplate", AuditLogWriter.Update, hotelId: saved.HotelId, entityId: saved.Id, newValue: new
        {
            saved.Id,
            saved.HotelId,
            saved.TemplateCode,
            saved.TemplateType,
            saved.Channel,
            saved.LanguageCode,
            saved.Status
        }, cancellationToken: cancellationToken);
        return true;
    }

    public async Task<bool> DeleteNotificationTemplateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) return false;
        var deleted = await _notificationRepository.DeleteTemplateAsync(id, actorId: null, cancellationToken);
        if (deleted)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "NotificationTemplate", AuditLogWriter.Delete, entityId: id, cancellationToken: cancellationToken);
        }

        return deleted;
    }

    public async Task<NotificationTemplatePreviewResponse> PreviewNotificationTemplateAsync(Guid id, NotificationTemplatePreviewRequest request, CancellationToken cancellationToken = default)
    {
        var template = await GetLocalizedNotificationTemplateRecordAsync(id, request.LanguageCode, cancellationToken);
        return template is null
            ? throw new NotificationNotFoundException("Notification template was not found.")
            : _renderer.RenderPreview(template, request.Variables);
    }

    public async Task<NotificationOperationResponse> TestSendNotificationTemplateAsync(Guid id, NotificationTemplateTestSendRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var template = await GetLocalizedNotificationTemplateRecordAsync(id, request.LanguageCode, cancellationToken)
            ?? throw new NotificationNotFoundException("Notification template was not found.");

        ValidateRequired(request.RecipientAddress, "Recipient address is required.", "recipientAddress");
        if (template.Channel.Equals("Email", StringComparison.OrdinalIgnoreCase) && !request.RecipientAddress.Contains('@', StringComparison.Ordinal))
        {
            throw CommunicationValidationException.For("recipientAddress", "Recipient email address is invalid.");
        }

        var rendered = _renderer.RenderProduction(template, request.Variables);
        await _eventPublisher.PublishAsync(new NotificationEventPayload
        {
            HotelId = template.HotelId,
            EventCode = template.TemplateCode,
            Channel = template.Channel,
            RecipientType = "User",
            RecipientName = request.RecipientName,
            RecipientAddress = request.RecipientAddress.Trim(),
            Subject = rendered.Subject,
            Body = rendered.Body,
            TemplateId = template.Id,
            LanguageCode = rendered.LanguageCode,
            RelatedEntityType = "NotificationTemplate",
            RelatedEntityId = template.Id,
            Priority = "Normal",
            ActorId = actorId
        }, cancellationToken);

        return new NotificationOperationResponse
        {
            QueueStatus = "Pending",
            Message = "Test notification queued."
        };
    }

    private async Task<NotificationTemplateDto> GetNotificationTemplateDtoAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await _notificationRepository.GetTemplateAsync(id, cancellationToken)
            ?? throw new NotificationNotFoundException("Notification template was not found.");
        return ToDto(row, await GetVariablesByTemplateTypeAsync(row.TemplateType, cancellationToken));
    }

    private async Task<NotificationTemplateRecord?> GetNotificationTemplateRecordAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) return null;
        return await _notificationRepository.GetTemplateAsync(id, cancellationToken);
    }

    private async Task<NotificationTemplateRecord?> GetLocalizedNotificationTemplateRecordAsync(Guid id, string? languageCode, CancellationToken cancellationToken)
    {
        var template = await GetNotificationTemplateRecordAsync(id, cancellationToken);
        if (template is null)
        {
            return null;
        }

        var requestedLanguage = LocalizationService.NormalizeLanguageCode(languageCode ?? template.LanguageCode);
        if (template.LanguageCode?.Equals(requestedLanguage, StringComparison.OrdinalIgnoreCase) == true)
        {
            return template;
        }

        return await _notificationRepository.FindTemplateAsync(new NotificationTemplateLookupCommand
        {
            HotelId = template.HotelId,
            TemplateCode = template.TemplateCode,
            Channel = template.Channel,
            LanguageCode = requestedLanguage
        }, cancellationToken) ?? template;
    }

    private async Task ValidateNotificationTemplateAsync(UpsertNotificationTemplateRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.TemplateCode, "Template code is required.", "templateCode");
        ValidateRequired(request.TemplateName, "Template name is required.", "templateName");
        NormalizeChoice(request.TemplateType, TemplateTypes, "templateType");
        var channel = NormalizeChoice(request.Channel, Channels, "channel");
        ValidateRequired(request.Body, "Body is required.", "body");
        NormalizeChoice(request.Status, Statuses, "status");
        NormalizeLanguageCode(request.LanguageCode);
        NormalizeVariables(request.AvailableVariables);
        if (channel.Equals("Email", StringComparison.OrdinalIgnoreCase))
        {
            ValidateRequired(request.Subject, "Subject is required for Email templates.", "subject");
        }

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

    private static NotificationTemplateSaveCommand ToSaveCommand(Guid? id, UpsertNotificationTemplateRequest request) => new()
    {
        Id = id ?? Guid.Empty,
        HotelId = request.HotelId,
        TemplateCode = NormalizeCode(request.TemplateCode),
        TemplateName = request.TemplateName!.Trim(),
        TemplateType = NormalizeChoice(request.TemplateType, TemplateTypes, "templateType"),
        Channel = NormalizeChoice(request.Channel, Channels, "channel"),
        LanguageCode = NormalizeLanguageCode(request.LanguageCode),
        SubjectTemplate = TrimToNull(request.Subject),
        BodyTemplate = request.Body!.Trim(),
        IsHtml = request.IsHtml,
        IsDefault = request.IsDefault,
        Status = NormalizeChoice(request.Status, Statuses, "status"),
        RowVersion = DecodeRowVersion(request.RowVersion)
    };

    private async Task<Dictionary<string, string[]>> GetVariablesByTemplateTypeAsync(string? templateType, CancellationToken cancellationToken)
    {
        var rows = await _notificationRepository.GetTemplateVariablesAsync(templateType, cancellationToken);
        return rows
            .GroupBy(row => row.TemplateType, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => $"{{{{{row.VariableName}}}}}").Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                StringComparer.OrdinalIgnoreCase);
    }

    private async Task<bool> DuplicateExistsAsync(Guid? currentId, Guid? hotelId, string code, string channel, string? languageCode, CancellationToken cancellationToken)
    {
        var result = await _notificationRepository.GetTemplatesAsync(new NotificationTemplateListCommand
        {
            Page = 1,
            PageSize = 100,
            HotelId = hotelId,
            TemplateCode = code,
            Channel = channel,
            LanguageCode = languageCode,
            Status = "Active"
        }, cancellationToken);

        return result.Items.Any(row =>
            row.Id != currentId &&
            row.HotelId == hotelId &&
            row.TemplateCode.Equals(code, StringComparison.OrdinalIgnoreCase) &&
            row.Channel.Equals(channel, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(row.LanguageCode ?? string.Empty, languageCode ?? string.Empty, StringComparison.OrdinalIgnoreCase));
    }

    private static NotificationTemplateDto ToDto(NotificationTemplateRecord row, IReadOnlyDictionary<string, string[]> variablesByType) => new()
        {
            Id = row.Id,
            HotelId = row.HotelId,
            HotelName = row.HotelName,
            TemplateCode = row.TemplateCode,
            TemplateName = row.TemplateName,
            TemplateType = row.TemplateType,
            Channel = row.Channel,
            Subject = row.SubjectTemplate,
            Body = row.BodyTemplate,
            AvailableVariables = variablesByType.TryGetValue(row.TemplateType, out var variables) ? variables : [],
            LanguageCode = row.LanguageCode,
            IsHtml = row.IsHtml,
            IsDefault = row.IsDefault,
            Status = row.Status,
            RowVersion = row.RowVersion.Length == 0 ? null : Convert.ToBase64String(row.RowVersion)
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

    private static string? NormalizeOptionalChoice(string? value, IReadOnlyCollection<string> allowed, string field) =>
        string.IsNullOrWhiteSpace(value) ? null : NormalizeChoice(value, allowed, field);

    private static byte[] DecodeRowVersion(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return [];
        try
        {
            return Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            throw CommunicationValidationException.For("rowVersion", "Row version is invalid.");
        }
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
