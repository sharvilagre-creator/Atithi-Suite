using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaModificationRiskService
{
    OtaModificationRiskDecision Classify(IReadOnlyList<OtaModificationChangeDto> changes, OtaHotelConnectionRecord connection);
}

public sealed class OtaModificationRiskService : IOtaModificationRiskService
{
    public OtaModificationRiskDecision Classify(IReadOnlyList<OtaModificationChangeDto> changes, OtaHotelConnectionRecord connection)
    {
        if (changes.Count == 0)
        {
            return new OtaModificationRiskDecision
            {
                RiskLevel = "Low",
                CanAutoApply = false,
                RequiresApproval = true
            };
        }

        var risk = changes.Any(change => change.ChangeSeverity.Equals("Critical", StringComparison.OrdinalIgnoreCase))
            ? "Critical"
            : changes.Any(change => change.ChangeSeverity.Equals("High", StringComparison.OrdinalIgnoreCase))
                ? "High"
                : changes.Any(change => change.ChangeSeverity.Equals("Medium", StringComparison.OrdinalIgnoreCase))
                    ? "Medium"
                    : "Low";

        var hasExpediaPaymentRisk = connection.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase) &&
            changes.Any(change =>
                change.ChangeGroup.Equals("Payment", StringComparison.OrdinalIgnoreCase) ||
                change.FieldName.Equals("VirtualCardStatus", StringComparison.OrdinalIgnoreCase) ||
                change.FieldName.Equals("ExpediaBusinessModel", StringComparison.OrdinalIgnoreCase));

        if (hasExpediaPaymentRisk)
        {
            risk = "Critical";
        }

        var hasGoMmtOperationalRisk = connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase) &&
            changes.Any(change =>
                change.ChangeGroup is "Stay" or "Room" or "Rate" or "Package" or "Price" or "Payment" or "Corporate" or "GST" or "Policy" ||
                change.FieldName.Contains("Invoice", StringComparison.OrdinalIgnoreCase) ||
                change.FieldName.Contains("Payment", StringComparison.OrdinalIgnoreCase) ||
                change.FieldName.Contains("Package", StringComparison.OrdinalIgnoreCase) ||
                change.FieldName.Contains("CancellationPolicy", StringComparison.OrdinalIgnoreCase));

        var hasGoMmtLifecycleBlocker = connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase) &&
            changes.Any(change =>
                ContainsLifecycleBlocker(change.OldValue) ||
                ContainsLifecycleBlocker(change.NewValue) ||
                change.FieldName.Contains("BookingStatus", StringComparison.OrdinalIgnoreCase));

        if (hasGoMmtLifecycleBlocker)
        {
            risk = "Critical";
        }
        else if (hasGoMmtOperationalRisk && risk is "Low" or "Medium")
        {
            risk = "High";
        }

        var canAutoApply = risk switch
        {
            "Low" => connection.AutoApplyLowRiskModifications,
            "Medium" => connection.AutoApplyMediumRiskModifications,
            "High" => connection.AutoApplyHighRiskModifications,
            _ => false
        };

        if (changes.Any(change =>
                connection.RequireApprovalForDateChange && change.ChangeGroup.Equals("Stay", StringComparison.OrdinalIgnoreCase) ||
                connection.RequireApprovalForRoomTypeChange && change.ChangeGroup.Equals("Room", StringComparison.OrdinalIgnoreCase) ||
                connection.RequireApprovalForPriceChange && change.ChangeGroup.Equals("Price", StringComparison.OrdinalIgnoreCase)))
        {
            canAutoApply = false;
        }

        if (hasExpediaPaymentRisk)
        {
            canAutoApply = false;
        }

        if (hasGoMmtOperationalRisk || hasGoMmtLifecycleBlocker)
        {
            canAutoApply = false;
        }

        return new OtaModificationRiskDecision
        {
            RiskLevel = risk,
            CanAutoApply = canAutoApply,
            RequiresApproval = !canAutoApply
        };
    }

    private static bool ContainsLifecycleBlocker(string? value) =>
        value?.Contains("checkedin", StringComparison.OrdinalIgnoreCase) == true ||
        value?.Contains("checked-in", StringComparison.OrdinalIgnoreCase) == true ||
        value?.Contains("checkedout", StringComparison.OrdinalIgnoreCase) == true ||
        value?.Contains("checked-out", StringComparison.OrdinalIgnoreCase) == true ||
        value?.Contains("no-show", StringComparison.OrdinalIgnoreCase) == true ||
        value?.Contains("noshow", StringComparison.OrdinalIgnoreCase) == true ||
        value?.Contains("invoiced", StringComparison.OrdinalIgnoreCase) == true ||
        value?.Contains("disputed", StringComparison.OrdinalIgnoreCase) == true;
}

public sealed class OtaModificationRiskDecision
{
    public string RiskLevel { get; set; } = "Low";
    public bool CanAutoApply { get; set; }
    public bool RequiresApproval { get; set; } = true;
}
