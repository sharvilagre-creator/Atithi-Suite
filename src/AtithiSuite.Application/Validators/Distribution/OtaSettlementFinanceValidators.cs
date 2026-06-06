using AtithiSuite.Application.DTOs.Distribution;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Distribution;

public sealed class OtaSettlementBatchRequestValidator : AbstractValidator<OtaSettlementBatchRequest>
{
    public OtaSettlementBatchRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.OtaConnectionId).NotEmpty();
        RuleFor(x => x.BatchNumber).NotEmpty().MaximumLength(80);
        RuleFor(x => x.ExternalSettlementId).MaximumLength(120);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.SettlementPeriodTo).GreaterThanOrEqualTo(x => x.SettlementPeriodFrom);
        RuleFor(x => x.GrossAmount).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.CommissionAmount).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.TaxAmount).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.TdsAmount).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.NetAmount).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.Note).MaximumLength(1000);
        RuleFor(x => x.RowVersion).MaximumLength(40);
    }
}

public sealed class OtaSettlementImportRequestValidator : AbstractValidator<OtaSettlementImportRequest>
{
    public OtaSettlementImportRequestValidator()
    {
        Include(new OtaSettlementBatchRequestValidator());
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(260);
        RuleFor(x => x.ContentType).NotEmpty().MaximumLength(120);
        RuleFor(x => x.FileSizeBytes).GreaterThan(0);
        RuleFor(x => x.FileHash).NotEmpty().MaximumLength(128);
        RuleFor(x => x.FileContent).NotEmpty();
    }
}

public sealed class OtaSettlementManualMatchRequestValidator : AbstractValidator<OtaSettlementManualMatchRequest>
{
    public OtaSettlementManualMatchRequestValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.PmsExpectedAmount).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false).When(x => x.PmsExpectedAmount.HasValue);
        RuleFor(x => x.RowVersion).MaximumLength(40);
    }
}

public sealed class OtaSettlementUnmatchRequestValidator : AbstractValidator<OtaSettlementUnmatchRequest>
{
    public OtaSettlementUnmatchRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.RowVersion).MaximumLength(40);
    }
}

public sealed class OtaSettlementAcceptDifferenceRequestValidator : AbstractValidator<OtaSettlementAcceptDifferenceRequest>
{
    public OtaSettlementAcceptDifferenceRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.AcceptedDifferenceAmount).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.RowVersion).MaximumLength(40);
    }
}

public sealed class OtaSettlementDisputeRequestValidator : AbstractValidator<OtaSettlementDisputeRequest>
{
    public OtaSettlementDisputeRequestValidator()
    {
        RuleFor(x => x.LineId).NotEmpty();
        RuleFor(x => x.DisputeType).NotEmpty().MaximumLength(60);
        RuleFor(x => x.DisputeAmount).GreaterThan(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.OtaTicketReference).MaximumLength(150);
        RuleFor(x => x.RowVersion).MaximumLength(40);
    }
}

public sealed class OtaSettlementDisputeUpdateRequestValidator : AbstractValidator<OtaSettlementDisputeUpdateRequest>
{
    public OtaSettlementDisputeUpdateRequestValidator()
    {
        RuleFor(x => x.DisputeStatus).Must(value => OtaSettlementValidationRules.Allowed(OtaSettlementStatuses.Dispute, value)).WithMessage("Dispute status is not supported.");
        RuleFor(x => x.ResolutionNote).MaximumLength(1000);
        RuleFor(x => x.OtaTicketReference).MaximumLength(150);
        RuleFor(x => x.RowVersion).MaximumLength(40);
    }
}

public sealed class OtaSettlementBankMatchRequestValidator : AbstractValidator<OtaSettlementBankMatchRequest>
{
    public OtaSettlementBankMatchRequestValidator()
    {
        RuleFor(x => x.CashBankLedgerEntryId).NotEmpty();
        RuleFor(x => x.BankDate).NotEmpty();
        RuleFor(x => x.BankAmount).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.BankReferenceNumber).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Reason).MaximumLength(1000);
        RuleFor(x => x.RowVersion).MaximumLength(40);
    }
}

public sealed class OtaSettlementManualBankMatchRequestValidator : AbstractValidator<OtaSettlementManualBankMatchRequest>
{
    public OtaSettlementManualBankMatchRequestValidator()
    {
        Include(new OtaSettlementBankMatchRequestValidator());
        RuleFor(x => x.DifferenceAmount).PrecisionScale(18, 2, false);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}

public sealed class OtaSettlementActionRequestValidator : AbstractValidator<OtaSettlementActionRequest>
{
    public OtaSettlementActionRequestValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(1000);
        RuleFor(x => x.Note).MaximumLength(1000);
        RuleFor(x => x.RowVersion).MaximumLength(40);
    }
}

public sealed class OtaSettlementPostAccountingRequestValidator : AbstractValidator<OtaSettlementPostAccountingRequest>
{
    public OtaSettlementPostAccountingRequestValidator()
    {
        Include(new OtaSettlementActionRequestValidator());
        RuleFor(x => x.PostingDate).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(1000);
    }
}

internal static class OtaSettlementValidationRules
{
    public static bool Allowed(IEnumerable<string> values, string? value) =>
        !string.IsNullOrWhiteSpace(value) && values.Contains(value, StringComparer.OrdinalIgnoreCase);
}
