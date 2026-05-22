using System.Text.Json;
using System.Text.Json.Serialization;

namespace AtithiSuite.Application.Services;

internal static class AuditLogWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public const string Create = "Create";
    public const string Update = "Update";
    public const string Delete = "Delete";
    public const string StatusChange = "StatusChange";
    public const string Payment = "Payment";
    public const string Refund = "Refund";
    public const string Print = "Print";
    public const string Download = "Download";

    public static Task WriteAsync(
        IAuditLogService? auditLogService,
        string entityName,
        string actionType,
        Guid? userId = null,
        Guid? hotelId = null,
        object? entityId = null,
        object? oldValue = null,
        object? newValue = null,
        CancellationToken cancellationToken = default)
    {
        if (auditLogService is null)
        {
            return Task.CompletedTask;
        }

        return auditLogService.WriteAsync(new AuditLogWriteRequest
        {
            HotelId = hotelId,
            UserId = userId,
            EntityName = entityName,
            EntityId = entityId?.ToString(),
            ActionType = actionType,
            OldValueJson = Serialize(oldValue),
            NewValueJson = Serialize(newValue)
        }, cancellationToken);
    }

    private static string? Serialize(object? value) =>
        value is null ? null : JsonSerializer.Serialize(value, JsonOptions);
}
