using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaModificationValidationService
{
    Task<OtaModificationValidationResult> ValidateAsync(
        OtaReservationImportRecord import,
        OtaBookingReferenceRecord? bookingReference,
        IReadOnlyList<OtaModificationChangeDto> changes,
        CancellationToken cancellationToken = default);
}

public sealed class OtaModificationValidationService : IOtaModificationValidationService
{
    private readonly IOtaRepository _repository;

    public OtaModificationValidationService(IOtaRepository repository) => _repository = repository;

    public async Task<OtaModificationValidationResult> ValidateAsync(
        OtaReservationImportRecord import,
        OtaBookingReferenceRecord? bookingReference,
        IReadOnlyList<OtaModificationChangeDto> changes,
        CancellationToken cancellationToken = default)
    {
        var errors = new List<OtaModificationValidationErrorDto>();

        if (bookingReference is null)
        {
            errors.Add(Error("BOOKING_NOT_FOUND", "No PMS booking reference was found for this OTA reservation.", "Critical"));
        }

        if (import.CheckInDate.HasValue && import.CheckoutDate.HasValue && import.CheckoutDate <= import.CheckInDate)
        {
            errors.Add(Error("BOOKING_STATUS_NOT_ALLOWED", "Checkout date must be after check-in date.", "High", "CheckoutDate"));
        }

        if (!string.IsNullOrWhiteSpace(import.ExternalRoomTypeCode))
        {
            var roomMappings = await _repository.ListRoomTypeMappingsAsync(import.OtaConnectionId, cancellationToken);
            if (!roomMappings.Any(mapping => mapping.IsActive && mapping.ExternalRoomTypeCode.Equals(import.ExternalRoomTypeCode, StringComparison.OrdinalIgnoreCase)))
            {
                errors.Add(Error("ROOM_MAPPING_MISSING", $"Room mapping is missing for OTA room type '{import.ExternalRoomTypeCode}'.", "Critical", "ExternalRoomTypeCode"));
            }
        }

        if (!string.IsNullOrWhiteSpace(import.ExternalRatePlanCode))
        {
            var rateMappings = await _repository.ListRatePlanMappingsAsync(import.OtaConnectionId, cancellationToken);
            if (!rateMappings.Any(mapping => mapping.IsActive && mapping.ExternalRatePlanCode.Equals(import.ExternalRatePlanCode, StringComparison.OrdinalIgnoreCase)))
            {
                errors.Add(Error("RATE_MAPPING_MISSING", $"Rate mapping is missing for OTA rate plan '{import.ExternalRatePlanCode}'.", "Critical", "ExternalRatePlanCode"));
            }
        }

        if (!string.IsNullOrWhiteSpace(import.CurrencyCode) && !import.CurrencyCode.Equals("INR", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(Error("CURRENCY_MISMATCH", "OTA currency differs from the configured hotel currency.", "High", "CurrencyCode"));
        }

        if (changes.Any(change => change.RequiresInventoryRecheck) && bookingReference is null)
        {
            errors.Add(Error("INVENTORY_NOT_AVAILABLE", "Inventory cannot be rechecked until the OTA booking is linked.", "Critical"));
        }

        return new OtaModificationValidationResult
        {
            ValidationStatus = errors.Count == 0 ? "Valid" : errors.Any(item => item.Severity is "Critical" or "High") ? "Invalid" : "Warning",
            Errors = errors
        };
    }

    private static OtaModificationValidationErrorDto Error(string code, string message, string severity, string? field = null) => new()
    {
        Code = code,
        Message = message,
        Severity = severity,
        FieldName = field
    };
}

public sealed class OtaModificationValidationResult
{
    public string ValidationStatus { get; set; } = "NotValidated";
    public IReadOnlyList<OtaModificationValidationErrorDto> Errors { get; set; } = Array.Empty<OtaModificationValidationErrorDto>();
}
