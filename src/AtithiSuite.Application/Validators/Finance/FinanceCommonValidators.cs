using AtithiSuite.Application.DTOs.Finance;
using FluentValidation;

namespace AtithiSuite.Application.Validators.Finance;

public sealed class SaveAccountGroupRequestValidator : AbstractValidator<SaveAccountGroupRequest>
{
    public SaveAccountGroupRequestValidator()
    {
        RuleFor(x => x.GroupCode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.GroupName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.AccountClass).Must(Allowed.AccountClass).WithMessage("Account class is not supported.");
        RuleFor(x => x.Status).Must(Allowed.ActiveStatus).WithMessage("Status must be Active or Inactive.");
    }
}

public sealed class SaveChartOfAccountRequestValidator : AbstractValidator<SaveChartOfAccountRequest>
{
    public SaveChartOfAccountRequestValidator()
    {
        RuleFor(x => x.AccountGroupId).NotEmpty();
        RuleFor(x => x.AccountCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.AccountName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AccountType).Must(Allowed.AccountType).WithMessage("Account type is not supported.");
        RuleFor(x => x.NormalBalance).Must(Allowed.NormalBalance).WithMessage("Normal balance must be Debit or Credit.");
        RuleFor(x => x.Status).Must(Allowed.ActiveStatus).WithMessage("Status must be Active or Inactive.");
    }
}

public sealed class SaveFiscalYearRequestValidator : AbstractValidator<SaveFiscalYearRequest>
{
    public SaveFiscalYearRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.FiscalYearCode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.FiscalYearName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
    }
}

public sealed class SavePostingRuleRequestValidator : AbstractValidator<SavePostingRuleRequest>
{
    public SavePostingRuleRequestValidator()
    {
        RuleFor(x => x.EventCode).NotEmpty().MaximumLength(100);
        RuleFor(x => x.RuleName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.SourceType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Lines).NotNull().Must(lines => lines.Count > 1).WithMessage("Posting rule needs at least two lines.");
        RuleFor(x => x.Lines).Must(lines => lines.Any(line => line.DebitCredit == "Debit") && lines.Any(line => line.DebitCredit == "Credit"))
            .WithMessage("Posting rule needs at least one debit and one credit line.");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(x => x.AccountId).NotEmpty();
            line.RuleFor(x => x.AmountSource).NotEmpty().MaximumLength(100);
            line.RuleFor(x => x.DebitCredit).Must(Allowed.DebitCredit).WithMessage("Line must be Debit or Credit.");
        });
    }
}

public sealed class SaveAccountingPeriodRequestValidator : AbstractValidator<SaveAccountingPeriodRequest>
{
    public SaveAccountingPeriodRequestValidator()
    {
        RuleFor(x => x.FiscalYearId).NotEmpty();
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.PeriodCode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.PeriodName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.PeriodStatus).Must(Allowed.PeriodStatus).WithMessage("Period status is not supported.");
    }
}

public sealed class ManualJournalRequestValidator : AbstractValidator<ManualJournalRequest>
{
    public ManualJournalRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Lines).NotNull().Must(lines => lines.Count > 1).WithMessage("Manual journal needs at least two lines.");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(x => x.AccountId).NotEmpty();
            line.RuleFor(x => x).Must(x => (x.DebitAmount > 0 && x.CreditAmount == 0) || (x.CreditAmount > 0 && x.DebitAmount == 0))
                .WithMessage("Manual journal line must have either debit or credit.");
        });
    }
}

public sealed class SourcePostingRequestValidator : AbstractValidator<SourcePostingRequest>
{
    public SourcePostingRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.SourceId).NotEmpty();
        RuleFor(x => x.EventCode).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SourceType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TaxableAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TaxAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CashBankAmount).GreaterThanOrEqualTo(0);
    }
}

public sealed class OpenCashierShiftRequestValidator : AbstractValidator<OpenCashierShiftRequest>
{
    public OpenCashierShiftRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.OpeningCashAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.GraceMinutesAfterEnd).InclusiveBetween(0, 1440).When(x => x.GraceMinutesAfterEnd.HasValue);
        RuleFor(x => x.PlannedStartLocalTime).Must(BeTimeValue).WithMessage("Planned start time must be a valid local time.").When(x => !string.IsNullOrWhiteSpace(x.PlannedStartLocalTime));
        RuleFor(x => x.PlannedEndLocalTime).Must(BeTimeValue).WithMessage("Planned end time must be a valid local time.").When(x => !string.IsNullOrWhiteSpace(x.PlannedEndLocalTime));
        RuleFor(x => x).Must(x => string.IsNullOrWhiteSpace(x.PlannedStartLocalTime) == string.IsNullOrWhiteSpace(x.PlannedEndLocalTime))
            .WithMessage("Planned start and end times must be provided together.");
    }

    private static bool BeTimeValue(string? value) =>
        TimeSpan.TryParse(value, out var parsed) && parsed >= TimeSpan.Zero && parsed < TimeSpan.FromDays(1);
}

public sealed class CloseCashierShiftRequestValidator : AbstractValidator<CloseCashierShiftRequest>
{
    public CloseCashierShiftRequestValidator() => RuleFor(x => x.CountedCashAmount).GreaterThanOrEqualTo(0);
}

public sealed class SaveBankAccountRequestValidator : AbstractValidator<SaveBankAccountRequest>
{
    public SaveBankAccountRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.BankName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.AccountDisplayName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Status).Must(Allowed.ActiveStatus).WithMessage("Status must be Active or Inactive.");
    }
}

public sealed class BankReconciliationImportRequestValidator : AbstractValidator<BankReconciliationImportRequest>
{
    public BankReconciliationImportRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.BankAccountId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(x => x).Must(x => (x.DebitAmount > 0 && x.CreditAmount == 0) || (x.CreditAmount > 0 && x.DebitAmount == 0))
                .WithMessage("Statement line must have either debit or credit.");
        });
    }
}

public sealed class BankMatchRequestValidator : AbstractValidator<BankMatchRequest>
{
    public BankMatchRequestValidator()
    {
        RuleFor(x => x.CashBankLedgerEntryId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(3).MaximumLength(1000);
    }
}

public sealed class ReasonRequestValidator : AbstractValidator<ReasonRequest>
{
    public ReasonRequestValidator() => RuleFor(x => x.Reason).NotEmpty().MinimumLength(3).MaximumLength(1000);
}

internal static class Allowed
{
    private static readonly HashSet<string> AccountClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Asset", "Liability", "Equity", "Income", "Expense"
    };

    private static readonly HashSet<string> AccountTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Cash", "Bank", "AccountsReceivable", "AccountsPayable", "Revenue", "TaxPayable", "TaxReceivable",
        "AdvanceLiability", "DepositLiability", "Expense", "Asset", "Liability", "Equity", "Clearing", "Suspense"
    };

    public static bool AccountClass(string value) => AccountClasses.Contains(value ?? string.Empty);
    public static bool AccountType(string value) => AccountTypes.Contains(value ?? string.Empty);
    public static bool NormalBalance(string value) => value is "Debit" or "Credit";
    public static bool DebitCredit(string value) => value is "Debit" or "Credit";
    public static bool ActiveStatus(string value) => value is "Active" or "Inactive";
    public static bool PeriodStatus(string value) => value is "Open" or "Closed" or "Locked";
}
