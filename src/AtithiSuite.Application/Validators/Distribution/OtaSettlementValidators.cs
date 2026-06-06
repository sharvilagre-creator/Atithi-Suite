using AtithiSuite.Application.DTOs.Distribution;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Distribution;

public sealed class GoMmtSettlementReconcileRequestValidator : AbstractValidator<GoMmtSettlementReconcileRequest>
{
    private static readonly HashSet<string> Actions = new(StringComparer.OrdinalIgnoreCase)
    {
        "MarkReconciled", "MarkDisputed", "MarkProcessed", "MarkFailed"
    };

    public GoMmtSettlementReconcileRequestValidator()
    {
        RuleFor(x => x.Action).Must(value => Actions.Contains(value)).WithMessage("Invalid Go-MMT settlement action.");
        RuleFor(x => x.SettledAmount).GreaterThanOrEqualTo(0).When(x => x.SettledAmount.HasValue);
        RuleFor(x => x.BankReferenceNumber).MaximumLength(150);
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}

public sealed class GoMmtInvoiceUploadRequestValidator : AbstractValidator<GoMmtInvoiceUploadRequest>
{
    private static readonly HashSet<string> Actions = new(StringComparer.OrdinalIgnoreCase)
    {
        "Upload", "MarkUploaded", "MarkManual", "MarkNotRequired", "Retry"
    };

    public GoMmtInvoiceUploadRequestValidator()
    {
        RuleFor(x => x.Action).Must(value => Actions.Contains(value)).WithMessage("Invalid Go-MMT invoice upload action.");
        RuleFor(x => x.InvoiceFileReference).MaximumLength(1000);
        RuleFor(x => x.ProviderReferenceNumber).MaximumLength(150);
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}
