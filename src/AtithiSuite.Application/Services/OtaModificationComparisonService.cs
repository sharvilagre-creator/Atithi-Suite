using System.Globalization;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaModificationComparisonService
{
    OtaModificationComparisonResult Compare(
        OtaReservationImportRecord import,
        OtaBookingReferenceRecord? bookingReference,
        OtaCurrentBookingSnapshotRecord? currentBookingSnapshot = null);
}

public sealed class OtaModificationComparisonService : IOtaModificationComparisonService
{
    public OtaModificationComparisonResult Compare(
        OtaReservationImportRecord import,
        OtaBookingReferenceRecord? bookingReference,
        OtaCurrentBookingSnapshotRecord? currentBookingSnapshot = null)
    {
        var current = BuildCurrentSnapshot(import, bookingReference, currentBookingSnapshot);
        var modified = BuildModifiedSnapshot(import, current);
        var changes = new List<OtaModificationChangeDto>();

        AddChange(changes, "Stay", "CheckInDate", current.CheckInDate, modified.CheckInDate, "High", inventory: true, rate: true, payment: true);
        AddChange(changes, "Stay", "CheckoutDate", current.CheckoutDate, modified.CheckoutDate, "High", inventory: true, rate: true, payment: true);
        AddChange(changes, "Room", "ExternalRoomTypeCode", current.ExternalRoomTypeCode, modified.ExternalRoomTypeCode, "High", inventory: true, rate: true);
        AddChange(changes, "Rate", "ExternalRatePlanCode", current.ExternalRatePlanCode, modified.ExternalRatePlanCode, "High", rate: true);
        AddChange(changes, "Package", "ExternalPackageCode", current.ExternalPackageCode, modified.ExternalPackageCode, "High", rate: true);
        AddChange(changes, "Guest", "Adults", current.Adults, modified.Adults, "Medium", rate: true);
        AddChange(changes, "Guest", "Children", current.Children, modified.Children, "Medium", rate: true);
        AddChange(changes, "Guest", "GuestName", current.GuestName, modified.GuestName, "Low");
        AddChange(changes, "Guest", "GuestEmail", current.GuestEmail, modified.GuestEmail, "Low");
        AddChange(changes, "Guest", "GuestMobile", current.GuestMobile, modified.GuestMobile, "Low");
        AddChange(changes, "Price", "TotalAmount", current.TotalAmount, modified.TotalAmount, "High", payment: true);
        AddChange(changes, "Payment", "PaymentCollectType", current.PaymentCollectType, modified.PaymentCollectType, "High", payment: true);
        AddChange(changes, "Payment", "ExpediaBusinessModel", current.ExpediaBusinessModel, modified.ExpediaBusinessModel, "High", payment: true);
        AddChange(changes, "Payment", "VirtualCardStatus", current.VirtualCardStatus, modified.VirtualCardStatus, "Critical", payment: true);
        AddChange(changes, "Payment", "GoMmtPaymentStatus", current.GoMmtPaymentStatus, modified.GoMmtPaymentStatus, "High", payment: true);
        AddChange(changes, "GST", "GoMmtInvoiceStatus", current.GoMmtInvoiceStatus, modified.GoMmtInvoiceStatus, "High", payment: true);
        AddChange(changes, "Corporate", "IsMyBizBooking", current.IsMyBizBooking, modified.IsMyBizBooking, "High", payment: true);
        AddChange(changes, "Corporate", "IsMyPartnerBooking", current.IsMyPartnerBooking, modified.IsMyPartnerBooking, "High", payment: true);
        AddChange(changes, "Policy", "CancellationPolicyCode", current.CancellationPolicyCode, modified.CancellationPolicyCode, "High");
        AddChange(changes, "Confirmation", "ProviderConfirmationStatus", current.ProviderConfirmationStatus, modified.ProviderConfirmationStatus, "Medium");
        AddChange(changes, "Request", "SpecialRequest", current.SpecialRequest, modified.SpecialRequest, "Low");

        var type = DetermineModificationType(changes);
        var impact = BuildImpact(current, modified, changes);

        return new OtaModificationComparisonResult
        {
            CurrentSnapshot = current,
            ModifiedSnapshot = modified,
            Changes = changes,
            ModificationType = type,
            ImpactSummary = impact
        };
    }

    private static OtaModificationBookingSnapshotDto BuildCurrentSnapshot(
        OtaReservationImportRecord import,
        OtaBookingReferenceRecord? bookingReference,
        OtaCurrentBookingSnapshotRecord? currentBookingSnapshot)
    {
        if (currentBookingSnapshot is not null)
        {
            return new OtaModificationBookingSnapshotDto
            {
                CheckInDate = currentBookingSnapshot.CheckInDate,
                CheckoutDate = currentBookingSnapshot.CheckoutDate,
                RoomTypeId = currentBookingSnapshot.RoomTypeId,
                RoomTypeName = currentBookingSnapshot.RoomTypeName,
                RatePlanId = currentBookingSnapshot.RatePlanId,
                RatePlanName = currentBookingSnapshot.RatePlanName,
                ExternalRoomTypeCode = currentBookingSnapshot.ExternalRoomTypeCode,
                ExternalRatePlanCode = currentBookingSnapshot.ExternalRatePlanCode,
                ExternalPackageCode = ExtractString(import.NormalizedPayloadJson ?? string.Empty, "currentExternalPackageCode") ?? ExtractString(import.RawPayloadJson ?? string.Empty, "currentPackageCode"),
                Adults = currentBookingSnapshot.Adults,
                Children = currentBookingSnapshot.Children,
                GuestName = currentBookingSnapshot.GuestName,
                GuestEmail = currentBookingSnapshot.GuestEmail,
                GuestMobile = currentBookingSnapshot.GuestMobile,
                TotalAmount = currentBookingSnapshot.TotalAmount,
                TaxAmount = currentBookingSnapshot.TaxAmount,
                CurrencyCode = currentBookingSnapshot.CurrencyCode,
                PaymentCollectType = NormalizePmsPaymentCollectType(currentBookingSnapshot.PaymentCollectType),
                CancellationPolicyCode = currentBookingSnapshot.CancellationPolicyCode,
                SpecialRequest = currentBookingSnapshot.SpecialRequest,
                BookingStatus = string.IsNullOrWhiteSpace(currentBookingSnapshot.BookingStatus) ? "Confirmed" : currentBookingSnapshot.BookingStatus
            };
        }

        return new OtaModificationBookingSnapshotDto
        {
            CheckInDate = import.CheckInDate,
            CheckoutDate = import.CheckoutDate,
            ExternalRoomTypeCode = import.ExternalRoomTypeCode,
            ExternalRatePlanCode = import.ExternalRatePlanCode,
            ExternalPackageCode = ExtractString(import.NormalizedPayloadJson ?? string.Empty, "currentExternalPackageCode") ?? ExtractString(import.RawPayloadJson ?? string.Empty, "currentPackageCode"),
            Adults = import.Adults,
            Children = import.Children,
            GuestName = import.GuestName,
            GuestEmail = import.GuestEmail,
            GuestMobile = import.GuestMobile,
            TotalAmount = import.TotalAmount,
            CommissionAmount = import.CommissionAmount,
            CurrencyCode = import.CurrencyCode,
            PaymentCollectType = import.PaymentCollectType,
            ExpediaBusinessModel = import.ExpediaBusinessModel,
            VirtualCardStatus = import.VirtualCardStatus,
            ProviderConfirmationStatus = import.ProviderConfirmationStatus,
            GoMmtPaymentStatus = import.GoMmtPaymentStatus,
            GoMmtInvoiceStatus = import.GoMmtInvoiceStatus,
            IsMyBizBooking = import.IsMyBizBooking,
            IsMyPartnerBooking = import.IsMyPartnerBooking,
            CancellationPolicyCode = ExtractString(import.NormalizedPayloadJson ?? string.Empty, "currentCancellationPolicyCode") ?? ExtractString(import.RawPayloadJson ?? string.Empty, "currentCancellationPolicyCode"),
            BookingStatus = bookingReference is null ? "Unknown" : "Confirmed"
        };
    }

    private static OtaModificationBookingSnapshotDto BuildModifiedSnapshot(
        OtaReservationImportRecord import,
        OtaModificationBookingSnapshotDto current)
    {
        var normalized = Deserialize(import.NormalizedPayloadJson);
        return new OtaModificationBookingSnapshotDto
        {
            CheckInDate = normalized?.CheckInDate ?? import.CheckInDate ?? current.CheckInDate,
            CheckoutDate = normalized?.CheckoutDate ?? import.CheckoutDate ?? current.CheckoutDate,
            ExternalRoomTypeCode = normalized?.ExternalRoomTypeCode ?? import.ExternalRoomTypeCode ?? current.ExternalRoomTypeCode,
            ExternalRatePlanCode = normalized?.ExternalRatePlanCode ?? import.ExternalRatePlanCode ?? current.ExternalRatePlanCode,
            ExternalPackageCode = normalized?.ExternalPackageCode ?? ExtractString(import.NormalizedPayloadJson ?? string.Empty, "externalPackageCode") ?? current.ExternalPackageCode,
            Adults = normalized?.Adults ?? current.Adults ?? import.Adults,
            Children = normalized?.Children ?? current.Children ?? import.Children,
            GuestName = normalized?.GuestName ?? import.GuestName ?? current.GuestName,
            GuestEmail = normalized?.GuestEmail ?? import.GuestEmail ?? current.GuestEmail,
            GuestMobile = normalized?.GuestMobile ?? import.GuestMobile ?? current.GuestMobile,
            TotalAmount = normalized?.TotalAmount ?? import.TotalAmount ?? current.TotalAmount,
            TaxAmount = normalized?.TaxAmount ?? current.TaxAmount,
            CommissionAmount = normalized?.CommissionAmount ?? import.CommissionAmount ?? current.CommissionAmount,
            CurrencyCode = normalized?.CurrencyCode ?? import.CurrencyCode ?? current.CurrencyCode,
            PaymentCollectType = normalized?.PaymentCollectType ?? import.PaymentCollectType ?? current.PaymentCollectType,
            ExpediaBusinessModel = normalized?.ExpediaBusinessModel ?? import.ExpediaBusinessModel ?? current.ExpediaBusinessModel,
            VirtualCardStatus = normalized?.VirtualCardStatus ?? import.VirtualCardStatus ?? current.VirtualCardStatus,
            ProviderConfirmationStatus = normalized?.ProviderConfirmationStatus ?? current.ProviderConfirmationStatus,
            GoMmtPaymentStatus = normalized?.GoMmtPaymentStatus ?? import.GoMmtPaymentStatus ?? current.GoMmtPaymentStatus,
            GoMmtInvoiceStatus = normalized?.GoMmtInvoiceStatus ?? import.GoMmtInvoiceStatus ?? current.GoMmtInvoiceStatus,
            IsMyBizBooking = normalized?.IsMyBizBooking ?? current.IsMyBizBooking,
            IsMyPartnerBooking = normalized?.IsMyPartnerBooking ?? current.IsMyPartnerBooking,
            SpecialRequest = normalized?.SpecialRequest ?? current.SpecialRequest,
            CancellationPolicyCode = normalized?.CancellationPolicyCode ?? current.CancellationPolicyCode,
            BookingStatus = "Confirmed"
        };
    }

    private static void AddChange<T>(
        ICollection<OtaModificationChangeDto> changes,
        string group,
        string field,
        T? oldValue,
        T? newValue,
        string severity,
        bool inventory = false,
        bool rate = false,
        bool payment = false)
    {
        var oldText = ToText(oldValue);
        var newText = ToText(newValue);
        if (string.Equals(oldText, newText, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        changes.Add(new OtaModificationChangeDto
        {
            ChangeGroup = group,
            FieldName = field,
            OldValue = oldText,
            NewValue = newText,
            ChangeSeverity = severity,
            RequiresInventoryRecheck = inventory,
            RequiresRateRecalculation = rate,
            RequiresPaymentUpdate = payment,
            RequiresGuestReview = group.Equals("Guest", StringComparison.OrdinalIgnoreCase),
            ApplyStatus = "Pending",
            CreatedOnUtc = DateTime.UtcNow
        });
    }

    private static OtaModificationImpactSummaryDto BuildImpact(
        OtaModificationBookingSnapshotDto current,
        OtaModificationBookingSnapshotDto modified,
        IReadOnlyCollection<OtaModificationChangeDto> changes)
    {
        var inventory = changes.Any(change => change.RequiresInventoryRecheck);
        var rate = changes.Any(change => change.RequiresRateRecalculation);
        var payment = changes.Any(change => change.RequiresPaymentUpdate);
        return new OtaModificationImpactSummaryDto
        {
            InventoryImpact = inventory,
            RateImpact = rate,
            PaymentImpact = payment,
            AriImpact = inventory,
            OldRoomTypeId = current.RoomTypeId,
            NewRoomTypeId = modified.RoomTypeId,
            OldFromDate = current.CheckInDate,
            OldToDate = current.CheckoutDate,
            NewFromDate = modified.CheckInDate,
            NewToDate = modified.CheckoutDate,
            AmountDifference = modified.TotalAmount - current.TotalAmount,
            SummaryText = inventory ? "Inventory and ARI availability must be rechecked." : "No inventory impact detected."
        };
    }

    private static string DetermineModificationType(IReadOnlyCollection<OtaModificationChangeDto> changes)
    {
        if (changes.Count == 0) return "Unknown";
        var groups = changes.Select(change => change.ChangeGroup).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (groups.Count > 1) return "Mixed";
        return groups[0] switch
        {
            "Guest" => "GuestDetails",
            "Stay" => "StayDates",
            "Room" => "RoomType",
            "Rate" => "RatePlan",
            "Package" => "Package",
            "Price" => "Price",
            "Payment" => "PaymentCollectType",
            "Corporate" => "Corporate",
            "GST" => "GSTInvoice",
            "Policy" => "Policy",
            _ => "Unknown"
        };
    }

    private static string? ToText<T>(T? value) => value switch
    {
        null => null,
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        decimal amount => amount.ToString("0.##", CultureInfo.InvariantCulture),
        _ => value.ToString()
    };

    private static OtaModificationNormalizedPayload? Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<OtaModificationNormalizedPayload>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
        catch (JsonException) { return null; }
    }

    private static string? ExtractString(string json, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.TryGetProperty(propertyName, out var value) && value.ValueKind is JsonValueKind.String or JsonValueKind.Number
                ? value.ToString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? NormalizePmsPaymentCollectType(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        return normalized.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant() switch
        {
            "PAYATHOTEL" => "HotelCollect",
            "PAYNOW" => "OTACollect",
            "CORPORATECREDIT" => "CorporateCollect",
            "TRAVELAGENTCREDIT" => "TravelAgentCollect",
            "NOPAYMENT" => "NoPayment",
            _ => normalized
        };
    }
}

public sealed class OtaModificationComparisonResult
{
    public OtaModificationBookingSnapshotDto CurrentSnapshot { get; set; } = new();
    public OtaModificationBookingSnapshotDto ModifiedSnapshot { get; set; } = new();
    public IReadOnlyList<OtaModificationChangeDto> Changes { get; set; } = Array.Empty<OtaModificationChangeDto>();
    public string ModificationType { get; set; } = "Unknown";
    public OtaModificationImpactSummaryDto ImpactSummary { get; set; } = new();
}

internal sealed class OtaModificationNormalizedPayload
{
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public string? ExternalPackageCode { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public int? Adults { get; set; }
    public int? Children { get; set; }
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string? GuestMobile { get; set; }
    public decimal? TotalAmount { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public string? PaymentCollectType { get; set; }
    public string? ExpediaBusinessModel { get; set; }
    public string? VirtualCardStatus { get; set; }
    public string? ProviderConfirmationStatus { get; set; }
    public string? GoMmtPaymentStatus { get; set; }
    public string? GoMmtInvoiceStatus { get; set; }
    public bool? IsMyBizBooking { get; set; }
    public bool? IsMyPartnerBooking { get; set; }
    public string? SpecialRequest { get; set; }
    public string? CancellationPolicyCode { get; set; }
}
