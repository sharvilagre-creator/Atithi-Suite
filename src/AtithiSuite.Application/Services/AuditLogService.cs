using System.Text.Json;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using ProductionAuditLogQuery = AtithiSuite.Core.Entities.AuditLogQuery;
using ProductionAuditLogRecord = AtithiSuite.Core.Entities.AuditLogRecord;

namespace AtithiSuite.Application.Services;

public interface IAuditLogService
{
    Task<Guid> WriteAsync(AuditLogWriteRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<AuditLogDto>> ListAsync(AuditLogListQuery query, CancellationToken cancellationToken = default);
    Task<AuditLogDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class AuditLogService : IAuditLogService
{
    private static readonly string[] SensitiveKeyFragments =
    [
        "password",
        "token",
        "secret",
        "otp",
        "apikey",
        "api_key",
        "authorization",
        "cardnumber",
        "cvv"
    ];

    private readonly IAuditLogRepository _repository;

    public AuditLogService(IAuditLogRepository repository) => _repository = repository;

    public Task<Guid> WriteAsync(AuditLogWriteRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.EntityName))
        {
            throw new ProductionReadinessValidationException("Audit entity name is required.", Error("entityName", "Entity name is required."));
        }

        if (string.IsNullOrWhiteSpace(request.ActionType))
        {
            throw new ProductionReadinessValidationException("Audit action type is required.", Error("actionType", "Action type is required."));
        }

        return _repository.InsertAsync(new ProductionAuditLogRecord
        {
            HotelId = request.HotelId,
            UserId = request.UserId,
            CustomerAccountId = request.CustomerAccountId,
            EntityName = request.EntityName.Trim(),
            EntityId = request.EntityId?.Trim(),
            ActionType = request.ActionType.Trim(),
            OldValueJson = MaskJson(request.OldValueJson),
            NewValueJson = MaskJson(request.NewValueJson),
            IpAddress = request.IpAddress,
            UserAgent = request.UserAgent,
            TraceId = request.TraceId
        }, cancellationToken);
    }

    public async Task<PagedResponse<AuditLogDto>> ListAsync(AuditLogListQuery query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListAsync(new ProductionAuditLogQuery
        {
            HotelId = query.HotelId,
            UserId = query.UserId,
            CustomerAccountId = query.CustomerAccountId,
            EntityName = Normalize(query.EntityName),
            EntityId = Normalize(query.EntityId),
            ActionType = Normalize(query.ActionType),
            FromUtc = query.FromUtc,
            ToUtc = query.ToUtc,
            Search = Normalize(query.Search),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new PagedResponse<AuditLogDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<AuditLogDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("Audit log id is required.", Error("id", "Audit log id is required."));
        }

        var record = await _repository.GetAsync(id, cancellationToken);
        return record is null ? null : Map(record);
    }

    private static AuditLogDto Map(ProductionAuditLogRecord record) => new()
    {
        Id = record.Id,
        HotelId = record.HotelId,
        HotelName = record.HotelName,
        UserId = record.UserId,
        ActorName = record.ActorName,
        CustomerAccountId = record.CustomerAccountId,
        EntityName = record.EntityName,
        EntityId = record.EntityId,
        ActionType = record.ActionType,
        OldValueJson = record.OldValueJson,
        NewValueJson = record.NewValueJson,
        IpAddress = record.IpAddress,
        UserAgent = record.UserAgent,
        TraceId = record.TraceId,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static string? MaskJson(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        try
        {
            using var document = JsonDocument.Parse(value);
            var masked = MaskElement(document.RootElement);
            return JsonSerializer.Serialize(masked);
        }
        catch (JsonException)
        {
            return value;
        }
    }

    private static object? MaskElement(JsonElement element) =>
        element.ValueKind switch
        {
            JsonValueKind.Object => element.EnumerateObject()
                .ToDictionary(
                    property => property.Name,
                    property => IsSensitive(property.Name) ? "***" : MaskElement(property.Value)),
            JsonValueKind.Array => element.EnumerateArray().Select(MaskElement).ToList(),
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.TryGetInt64(out var longValue) ? longValue : element.GetDecimal(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };

    private static bool IsSensitive(string name) =>
        SensitiveKeyFragments.Any(fragment => name.Replace("-", string.Empty, StringComparison.Ordinal).Contains(fragment, StringComparison.OrdinalIgnoreCase));

    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}

public sealed class AuditLogWriteRequest
{
    public Guid? HotelId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string? OldValueJson { get; set; }
    public string? NewValueJson { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? TraceId { get; set; }
}
