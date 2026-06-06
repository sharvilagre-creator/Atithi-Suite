namespace AtithiSuite.Infrastructure.Distribution;

public sealed class ExpediaPaymentMapper
{
    public ExpediaPaymentMetadata Normalize(
        string? businessModel,
        decimal? grossAmount,
        decimal? netAmount,
        decimal? commissionAmount,
        decimal? taxOnCommissionAmount,
        string? virtualCardStatus,
        string? cardNumber,
        string? tokenReference)
    {
        var model = NormalizeBusinessModel(businessModel);
        return new ExpediaPaymentMetadata
        {
            ExpediaBusinessModel = model,
            PaymentCollectType = model switch
            {
                "HotelCollect" => "HotelCollect",
                "ExpediaCollect" => "ExpediaCollect",
                "PayNow" => "PayNow",
                _ => "Unknown"
            },
            GrossAmount = grossAmount,
            NetAmount = netAmount,
            CommissionAmount = commissionAmount ?? Commission(grossAmount, netAmount),
            TaxOnCommissionAmount = taxOnCommissionAmount,
            VirtualCardStatus = Normalize(virtualCardStatus) ?? (model is "ExpediaCollect" or "PayNow" ? "NotProvided" : null),
            VirtualCardTokenReference = string.IsNullOrWhiteSpace(tokenReference) ? null : tokenReference.Trim(),
            MaskedCardNumber = MaskCard(cardNumber)
        };
    }

    public static string? MaskCard(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits = new string(value.Where(char.IsDigit).ToArray());
        if (digits.Length < 4)
        {
            return null;
        }

        return $"************{digits[^4..]}";
    }

    private static decimal? Commission(decimal? grossAmount, decimal? netAmount) =>
        grossAmount.HasValue && netAmount.HasValue ? Math.Max(0, grossAmount.Value - netAmount.Value) : null;

    private static string NormalizeBusinessModel(string? value)
    {
        var candidate = Normalize(value);
        if (candidate is null) return "Unknown";
        if (candidate.Contains("hotel", StringComparison.OrdinalIgnoreCase)) return "HotelCollect";
        if (candidate.Contains("merchant", StringComparison.OrdinalIgnoreCase) ||
            candidate.Contains("expedia", StringComparison.OrdinalIgnoreCase)) return "ExpediaCollect";
        if (candidate.Contains("paynow", StringComparison.OrdinalIgnoreCase) ||
            candidate.Contains("pay now", StringComparison.OrdinalIgnoreCase)) return "PayNow";
        return candidate;
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class ExpediaPaymentMetadata
{
    public string ExpediaBusinessModel { get; set; } = "Unknown";
    public string PaymentCollectType { get; set; } = "Unknown";
    public decimal? GrossAmount { get; set; }
    public decimal? NetAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public decimal? TaxOnCommissionAmount { get; set; }
    public string? VirtualCardStatus { get; set; }
    public string? VirtualCardTokenReference { get; set; }
    public string? MaskedCardNumber { get; set; }
}
