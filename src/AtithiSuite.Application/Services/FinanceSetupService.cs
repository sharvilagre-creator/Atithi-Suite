using System.Text.Json;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IFinanceSetupService
{
    Task<IReadOnlyList<AccountGroupDto>> ListAccountGroupsAsync(CancellationToken cancellationToken = default);
    Task<AccountGroupDto> SaveAccountGroupAsync(SaveAccountGroupRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ChartOfAccountDto>> ListChartOfAccountsAsync(Guid? hotelId, string? accountType = null, string? status = null, CancellationToken cancellationToken = default);
    Task<ChartOfAccountDto> SaveChartOfAccountAsync(SaveChartOfAccountRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LedgerMappingDto>> ListLedgerMappingsAsync(Guid hotelId, string? mappingType = null, string? status = null, CancellationToken cancellationToken = default);
    Task<LedgerMappingDto> SaveLedgerMappingAsync(SaveLedgerMappingRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FiscalYearDto>> ListFiscalYearsAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<FiscalYearDto> SaveFiscalYearAsync(SaveFiscalYearRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AccountingPeriodDto>> ListAccountingPeriodsAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<AccountingPeriodDto> SaveAccountingPeriodAsync(SaveAccountingPeriodRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<AccountingPeriodDto> LockAccountingPeriodAsync(Guid accountingPeriodId, Guid actorId, string reason, CancellationToken cancellationToken = default);
    Task<AccountingPeriodDto> ReopenAccountingPeriodAsync(Guid accountingPeriodId, Guid actorId, string reason, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PostingRuleDto>> ListPostingRulesAsync(Guid? hotelId, string? eventCode, CancellationToken cancellationToken = default);
    Task<PostingRuleDto> SavePostingRuleAsync(SavePostingRuleRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<PostingRuleTestResponse> TestPostingRuleAsync(Guid postingRuleId, PostingRuleTestRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BankAccountDto>> ListBankAccountsAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<BankAccountDto> SaveBankAccountAsync(SaveBankAccountRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class FinanceSetupService : IFinanceSetupService
{
    private readonly IFinanceRepository _repository;
    private readonly IAuditLogService? _audit;

    public FinanceSetupService(IFinanceRepository repository, IAuditLogService? audit = null)
    {
        _repository = repository;
        _audit = audit;
    }

    public async Task<IReadOnlyList<AccountGroupDto>> ListAccountGroupsAsync(CancellationToken cancellationToken = default) =>
        (await _repository.ListAccountGroupsAsync(cancellationToken)).Select(Map).ToList();

    public async Task<AccountGroupDto> SaveAccountGroupAsync(SaveAccountGroupRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var saved = await _repository.SaveAccountGroupAsync(new AccountGroupRecord
        {
            AccountGroupId = request.AccountGroupId ?? Guid.Empty,
            GroupCode = request.GroupCode.Trim(),
            GroupName = request.GroupName.Trim(),
            ParentGroupId = request.ParentGroupId,
            AccountClass = request.AccountClass.Trim(),
            DisplayOrder = request.DisplayOrder,
            Status = request.Status.Trim()
        }, actorId, cancellationToken);
        await AuditAsync("AccountGroup", saved.AccountGroupId, "finance.account-group.save", null, saved, actorId, null, cancellationToken);
        return Map(saved);
    }

    public async Task<IReadOnlyList<ChartOfAccountDto>> ListChartOfAccountsAsync(Guid? hotelId, string? accountType = null, string? status = null, CancellationToken cancellationToken = default) =>
        (await _repository.ListChartOfAccountsAsync(hotelId, accountType, status, cancellationToken)).Select(Map).ToList();

    public async Task<ChartOfAccountDto> SaveChartOfAccountAsync(SaveChartOfAccountRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (request.AccountId.HasValue && request.Status.Equals("Inactive", StringComparison.OrdinalIgnoreCase) == false &&
            await _repository.AccountHasLedgerEntriesAsync(request.AccountId.Value, cancellationToken) &&
            request.Status.Equals("Deleted", StringComparison.OrdinalIgnoreCase))
        {
            throw new FinanceConflictException("Accounts with ledger entries cannot be deleted.");
        }

        var saved = await _repository.SaveChartOfAccountAsync(new ChartOfAccountRecord
        {
            AccountId = request.AccountId ?? Guid.Empty,
            HotelId = request.HotelId,
            AccountGroupId = request.AccountGroupId,
            AccountCode = request.AccountCode.Trim(),
            AccountName = request.AccountName.Trim(),
            AccountType = request.AccountType.Trim(),
            NormalBalance = request.NormalBalance.Trim(),
            IsControlAccount = request.IsControlAccount,
            AllowManualPosting = request.AllowManualPosting,
            Status = request.Status.Trim()
        }, actorId, cancellationToken);
        await AuditAsync("ChartOfAccount", saved.AccountId, "finance.coa.save", null, saved, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    public async Task<IReadOnlyList<LedgerMappingDto>> ListLedgerMappingsAsync(Guid hotelId, string? mappingType = null, string? status = null, CancellationToken cancellationToken = default) =>
        (await _repository.ListLedgerMappingsAsync(hotelId, mappingType, status, cancellationToken)).Select(Map).ToList();

    public async Task<LedgerMappingDto> SaveLedgerMappingAsync(SaveLedgerMappingRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (request.HotelId == Guid.Empty)
        {
            throw new FinanceValidationException("Hotel is required.", Error("hotelId", "Hotel is required."));
        }

        var mappingType = request.MappingType.Trim();
        var sourceKey = request.SourceKey.Trim();
        if (string.IsNullOrWhiteSpace(mappingType))
        {
            throw new FinanceValidationException("Mapping type is required.", Error("mappingType", "Mapping type is required."));
        }

        if (string.IsNullOrWhiteSpace(sourceKey))
        {
            throw new FinanceValidationException("Source key is required.", Error("sourceKey", "Source key is required."));
        }

        if (!IsSupportedMappingType(mappingType))
        {
            throw new FinanceValidationException("Mapping type is not supported.", Error("mappingType", "Mapping type is not supported."));
        }
        mappingType = NormalizeMappingType(mappingType);

        if (request.EffectiveFrom.HasValue && request.EffectiveTo.HasValue && request.EffectiveTo < request.EffectiveFrom)
        {
            throw new FinanceValidationException("Ledger mapping dates are invalid.", Error("effectiveTo", "Effective to must be after effective from."));
        }

        var account = await _repository.GetChartOfAccountAsync(request.AccountId, cancellationToken);
        if (account is null || !account.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            throw new FinanceValidationException("Ledger mapping account must be active.", Error("accountId", "Account must be active."));
        }

        if (account.HotelId.HasValue && account.HotelId.Value != request.HotelId)
        {
            throw new FinanceValidationException("Ledger mapping account belongs to a different hotel.", Error("accountId", "Account must be global or belong to the selected hotel."));
        }

        var accountTypeError = ValidateMappingAccountType(mappingType, account.AccountType);
        if (accountTypeError is not null)
        {
            throw new FinanceValidationException("Ledger mapping account type is not compatible.", Error("accountId", accountTypeError));
        }

        var status = string.IsNullOrWhiteSpace(request.Status) ? "Active" : request.Status.Trim();
        if (!status.Equals("Active", StringComparison.OrdinalIgnoreCase) && !status.Equals("Inactive", StringComparison.OrdinalIgnoreCase))
        {
            throw new FinanceValidationException("Ledger mapping status is not supported.", Error("status", "Status must be Active or Inactive."));
        }
        status = status.Equals("Active", StringComparison.OrdinalIgnoreCase) ? "Active" : "Inactive";

        if (status.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            var existing = await _repository.ListLedgerMappingsAsync(request.HotelId, mappingType, "Active", cancellationToken);
            if (existing.Any(item =>
                item.LedgerMappingId != (request.LedgerMappingId ?? Guid.Empty) &&
                item.SourceKey.Equals(sourceKey, StringComparison.OrdinalIgnoreCase)))
            {
                throw new FinanceConflictException("An active ledger mapping already exists for this type and source key.");
            }
        }

        var saved = await _repository.SaveLedgerMappingAsync(new LedgerMappingRecord
        {
            LedgerMappingId = request.LedgerMappingId ?? Guid.Empty,
            HotelId = request.HotelId,
            MappingType = mappingType,
            SourceKey = sourceKey,
            SourceName = string.IsNullOrWhiteSpace(request.SourceName) ? null : request.SourceName.Trim(),
            AccountId = request.AccountId,
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo,
            Status = status
        }, actorId, cancellationToken);
        await AuditAsync("LedgerMapping", saved.LedgerMappingId, "finance.ledger-mapping.save", null, saved, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    public async Task<IReadOnlyList<FiscalYearDto>> ListFiscalYearsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        (await _repository.ListFiscalYearsAsync(hotelId, cancellationToken)).Select(Map).ToList();

    public async Task<FiscalYearDto> SaveFiscalYearAsync(SaveFiscalYearRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (request.EndDate < request.StartDate)
        {
            throw new FinanceValidationException("Fiscal year dates are invalid.", Error("endDate", "End date must be after start date."));
        }

        var saved = await _repository.SaveFiscalYearAsync(new FiscalYearRecord
        {
            FiscalYearId = request.FiscalYearId ?? Guid.Empty,
            HotelId = request.HotelId,
            FiscalYearCode = request.FiscalYearCode.Trim(),
            FiscalYearName = request.FiscalYearName.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            IsCurrent = request.IsCurrent,
            FiscalYearStatus = "Open"
        }, actorId, cancellationToken);
        await AuditAsync("FiscalYear", saved.FiscalYearId, "finance.fiscal-year.save", null, saved, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    public async Task<IReadOnlyList<AccountingPeriodDto>> ListAccountingPeriodsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        (await _repository.ListAccountingPeriodsAsync(hotelId, cancellationToken)).Select(Map).ToList();

    public async Task<AccountingPeriodDto> SaveAccountingPeriodAsync(SaveAccountingPeriodRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (request.EndDate < request.StartDate)
        {
            throw new FinanceValidationException("Accounting period dates are invalid.", Error("endDate", "End date must be after start date."));
        }

        var existing = await _repository.ListAccountingPeriodsAsync(request.HotelId, cancellationToken);
        var overlaps = existing.Any(period =>
            period.AccountingPeriodId != (request.AccountingPeriodId ?? Guid.Empty) &&
            request.StartDate <= period.EndDate &&
            request.EndDate >= period.StartDate);
        if (overlaps)
        {
            throw new FinanceConflictException("Accounting period overlaps an existing period.");
        }

        var saved = await _repository.SaveAccountingPeriodAsync(new AccountingPeriodRecord
        {
            AccountingPeriodId = request.AccountingPeriodId ?? Guid.Empty,
            FiscalYearId = request.FiscalYearId,
            HotelId = request.HotelId,
            PeriodCode = request.PeriodCode.Trim(),
            PeriodName = request.PeriodName.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            PeriodStatus = request.PeriodStatus.Trim()
        }, actorId, cancellationToken);
        await AuditAsync("AccountingPeriod", saved.AccountingPeriodId, "finance.period.save", null, saved, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    public async Task<AccountingPeriodDto> LockAccountingPeriodAsync(Guid accountingPeriodId, Guid actorId, string reason, CancellationToken cancellationToken = default) =>
        await ChangePeriodStatusAsync(accountingPeriodId, "Locked", actorId, reason, cancellationToken);

    public async Task<AccountingPeriodDto> ReopenAccountingPeriodAsync(Guid accountingPeriodId, Guid actorId, string reason, CancellationToken cancellationToken = default) =>
        await ChangePeriodStatusAsync(accountingPeriodId, "Open", actorId, reason, cancellationToken);

    public async Task<IReadOnlyList<PostingRuleDto>> ListPostingRulesAsync(Guid? hotelId, string? eventCode, CancellationToken cancellationToken = default)
    {
        var rules = await _repository.ListPostingRulesAsync(hotelId, eventCode, cancellationToken);
        var result = new List<PostingRuleDto>();
        foreach (var rule in rules)
        {
            result.Add(await MapPostingRuleAsync(rule, cancellationToken));
        }
        return result;
    }

    public async Task<PostingRuleDto> SavePostingRuleAsync(SavePostingRuleRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (!request.Lines.Any(line => line.DebitCredit.Equals("Debit", StringComparison.OrdinalIgnoreCase)) ||
            !request.Lines.Any(line => line.DebitCredit.Equals("Credit", StringComparison.OrdinalIgnoreCase)))
        {
            throw new FinanceValidationException("Posting rule must contain debit and credit lines.", Error("lines", "At least one debit and one credit line are required."));
        }

        var accounts = await _repository.ListChartOfAccountsAsync(request.HotelId, cancellationToken: cancellationToken);
        foreach (var line in request.Lines)
        {
            var account = accounts.FirstOrDefault(item => item.AccountId == line.AccountId);
            if (account is null || !account.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
            {
                throw new FinanceValidationException("Posting rule references an inactive or missing account.", Error("accountId", "All posting rule accounts must be active."));
            }
        }

        var rule = new PostingRuleRecord
        {
            PostingRuleId = request.PostingRuleId ?? Guid.Empty,
            HotelId = request.HotelId,
            EventCode = request.EventCode.Trim(),
            RuleName = request.RuleName.Trim(),
            SourceType = request.SourceType.Trim(),
            PostingTiming = request.PostingTiming.Trim(),
            IsDefault = request.IsDefault,
            Status = request.Status.Trim()
        };

        var saved = await _repository.SavePostingRuleAsync(rule, request.Lines.Select((line, index) => new PostingRuleLineRecord
        {
            PostingRuleLineId = line.PostingRuleLineId,
            PostingRuleId = rule.PostingRuleId,
            LineNumber = line.LineNumber <= 0 ? index + 1 : line.LineNumber,
            DebitCredit = line.DebitCredit,
            AccountId = line.AccountId,
            AmountSource = line.AmountSource.Trim(),
            DescriptionTemplate = line.DescriptionTemplate,
            DimensionSource = line.DimensionSource,
            IsTaxLine = line.IsTaxLine,
            IsReceivableLine = line.IsReceivableLine,
            IsCashBankLine = line.IsCashBankLine,
            Status = line.Status
        }).ToList(), actorId, cancellationToken);
        await AuditAsync("PostingRule", saved.PostingRuleId, "finance.posting-rule.save", null, request, actorId, saved.HotelId, cancellationToken);
        return await MapPostingRuleAsync(saved, cancellationToken);
    }

    public async Task<PostingRuleTestResponse> TestPostingRuleAsync(Guid postingRuleId, PostingRuleTestRequest request, CancellationToken cancellationToken = default)
    {
        var rule = await _repository.GetPostingRuleAsync(postingRuleId, cancellationToken)
            ?? throw new FinanceNotFoundException("Posting rule was not found.");
        var errors = new List<string>();
        if (rule.HotelId.HasValue && await _repository.GetOpenPeriodAsync(rule.HotelId.Value, request.PostingDate, cancellationToken) is null)
        {
            errors.Add("Posting date is outside an open accounting period.");
        }

        var lines = await _repository.ListPostingRuleLinesAsync(postingRuleId, cancellationToken);
        var accounts = await _repository.ListChartOfAccountsAsync(rule.HotelId, cancellationToken: cancellationToken);
        var journalLines = new List<JournalEntryLineDto>();
        foreach (var line in lines)
        {
            var account = accounts.FirstOrDefault(item => item.AccountId == line.AccountId);
            if (account is null || !account.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"Account for line {line.LineNumber} is inactive or missing.");
                continue;
            }

            var amount = ResolveAmount(line.AmountSource, request.Amounts);
            journalLines.Add(new JournalEntryLineDto
            {
                JournalEntryLineId = line.PostingRuleLineId,
                LineNumber = line.LineNumber,
                AccountId = line.AccountId,
                AccountCode = account.AccountCode,
                AccountName = account.AccountName,
                DebitAmount = line.DebitCredit.Equals("Debit", StringComparison.OrdinalIgnoreCase) ? amount : 0,
                CreditAmount = line.DebitCredit.Equals("Credit", StringComparison.OrdinalIgnoreCase) ? amount : 0,
                Description = line.DescriptionTemplate
            });
        }

        var totalDebit = journalLines.Sum(line => line.DebitAmount);
        var totalCredit = journalLines.Sum(line => line.CreditAmount);
        if (totalDebit != totalCredit)
        {
            errors.Add("Posting rule does not produce a balanced journal for the sample payload.");
        }

        return new PostingRuleTestResponse
        {
            IsValid = errors.Count == 0,
            Balanced = totalDebit == totalCredit,
            TotalDebit = totalDebit,
            TotalCredit = totalCredit,
            Errors = errors,
            Lines = journalLines
        };
    }

    public async Task<IReadOnlyList<BankAccountDto>> ListBankAccountsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        (await _repository.ListBankAccountsAsync(hotelId, cancellationToken)).Select(Map).ToList();

    public async Task<BankAccountDto> SaveBankAccountAsync(SaveBankAccountRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var account = await _repository.GetChartOfAccountAsync(request.AccountId, cancellationToken);
        if (account is null || !account.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) || !account.AccountType.Equals("Bank", StringComparison.OrdinalIgnoreCase))
        {
            throw new FinanceValidationException("Bank account must be linked to an active bank ledger account.", Error("accountId", "Account must be active and type Bank."));
        }

        var saved = await _repository.SaveBankAccountAsync(new BankAccountRecord
        {
            BankAccountId = request.BankAccountId ?? Guid.Empty,
            HotelId = request.HotelId,
            AccountId = request.AccountId,
            BankName = request.BankName.Trim(),
            AccountNumberMasked = request.AccountNumberMasked?.Trim(),
            IfscCode = request.IfscCode?.Trim(),
            AccountDisplayName = request.AccountDisplayName.Trim(),
            Status = request.Status.Trim()
        }, cancellationToken);
        await AuditAsync("BankAccount", saved.BankAccountId, "finance.bank-account.save", null, saved, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    private async Task<AccountingPeriodDto> ChangePeriodStatusAsync(Guid accountingPeriodId, string status, Guid actorId, string reason, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new FinanceValidationException("Reason is required.", Error("reason", "Reason is required."));
        }

        var saved = await _repository.SetAccountingPeriodStatusAsync(accountingPeriodId, status, actorId, cancellationToken)
            ?? throw new FinanceNotFoundException("Accounting period was not found.");
        await AuditAsync("AccountingPeriod", saved.AccountingPeriodId, $"finance.period.{status.ToLowerInvariant()}", null, new { saved, reason }, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    private async Task<PostingRuleDto> MapPostingRuleAsync(PostingRuleRecord rule, CancellationToken cancellationToken)
    {
        var dto = Map(rule);
        dto.Lines = (await _repository.ListPostingRuleLinesAsync(rule.PostingRuleId, cancellationToken)).Select(Map).ToList();
        return dto;
    }

    private async Task AuditAsync(string entity, Guid entityId, string action, object? oldValue, object? newValue, Guid actorId, Guid? hotelId, CancellationToken cancellationToken)
    {
        if (_audit is null)
        {
            return;
        }

        await _audit.WriteAsync(new AuditLogWriteRequest
        {
            HotelId = hotelId,
            UserId = actorId,
            EntityName = entity,
            EntityId = entityId.ToString(),
            ActionType = action,
            OldValueJson = oldValue is null ? null : JsonSerializer.Serialize(oldValue),
            NewValueJson = newValue is null ? null : JsonSerializer.Serialize(newValue)
        }, cancellationToken);
    }

    private static AccountGroupDto Map(AccountGroupRecord record) => new()
    {
        AccountGroupId = record.AccountGroupId,
        GroupCode = record.GroupCode,
        GroupName = record.GroupName,
        ParentGroupId = record.ParentGroupId,
        AccountClass = record.AccountClass,
        DisplayOrder = record.DisplayOrder,
        Status = record.Status
    };

    private static ChartOfAccountDto Map(ChartOfAccountRecord record) => new()
    {
        AccountId = record.AccountId,
        HotelId = record.HotelId,
        AccountGroupId = record.AccountGroupId,
        AccountCode = record.AccountCode,
        AccountName = record.AccountName,
        AccountType = record.AccountType,
        NormalBalance = record.NormalBalance,
        IsControlAccount = record.IsControlAccount,
        AllowManualPosting = record.AllowManualPosting,
        IsSystemAccount = record.IsSystemAccount,
        Status = record.Status,
        RowVersion = record.RowVersion.Length == 0 ? null : Convert.ToBase64String(record.RowVersion)
    };

    private static LedgerMappingDto Map(LedgerMappingRecord record) => new()
    {
        LedgerMappingId = record.LedgerMappingId,
        HotelId = record.HotelId,
        MappingType = record.MappingType,
        SourceKey = record.SourceKey,
        SourceName = record.SourceName,
        AccountId = record.AccountId,
        AccountCode = record.AccountCode,
        AccountName = record.AccountName,
        EffectiveFrom = record.EffectiveFrom,
        EffectiveTo = record.EffectiveTo,
        Status = record.Status
    };

    private static FiscalYearDto Map(FiscalYearRecord record) => new()
    {
        FiscalYearId = record.FiscalYearId,
        HotelId = record.HotelId,
        FiscalYearCode = record.FiscalYearCode,
        FiscalYearName = record.FiscalYearName,
        StartDate = record.StartDate,
        EndDate = record.EndDate,
        IsCurrent = record.IsCurrent,
        FiscalYearStatus = record.FiscalYearStatus
    };

    private static AccountingPeriodDto Map(AccountingPeriodRecord record) => new()
    {
        AccountingPeriodId = record.AccountingPeriodId,
        FiscalYearId = record.FiscalYearId,
        HotelId = record.HotelId,
        PeriodCode = record.PeriodCode,
        PeriodName = record.PeriodName,
        StartDate = record.StartDate,
        EndDate = record.EndDate,
        PeriodStatus = record.PeriodStatus
    };

    private static PostingRuleDto Map(PostingRuleRecord record) => new()
    {
        PostingRuleId = record.PostingRuleId,
        HotelId = record.HotelId,
        EventCode = record.EventCode,
        RuleName = record.RuleName,
        SourceType = record.SourceType,
        PostingTiming = record.PostingTiming,
        IsDefault = record.IsDefault,
        Status = record.Status
    };

    private static PostingRuleLineDto Map(PostingRuleLineRecord record) => new()
    {
        PostingRuleLineId = record.PostingRuleLineId,
        LineNumber = record.LineNumber,
        DebitCredit = record.DebitCredit,
        AccountId = record.AccountId,
        AmountSource = record.AmountSource,
        DescriptionTemplate = record.DescriptionTemplate,
        DimensionSource = record.DimensionSource,
        IsTaxLine = record.IsTaxLine,
        IsReceivableLine = record.IsReceivableLine,
        IsCashBankLine = record.IsCashBankLine,
        Status = record.Status
    };

    private static BankAccountDto Map(BankAccountRecord record) => new()
    {
        BankAccountId = record.BankAccountId,
        HotelId = record.HotelId,
        AccountId = record.AccountId,
        BankName = record.BankName,
        AccountNumberMasked = record.AccountNumberMasked,
        IfscCode = record.IfscCode,
        AccountDisplayName = record.AccountDisplayName,
        Status = record.Status
    };

    private static decimal ResolveAmount(string amountSource, IReadOnlyDictionary<string, decimal> amounts)
    {
        if (amounts.TryGetValue(amountSource, out var exact))
        {
            return exact;
        }

        var match = amounts.FirstOrDefault(item => item.Key.Equals(amountSource, StringComparison.OrdinalIgnoreCase));
        return match.Key is null ? 0 : match.Value;
    }

    private static string? ValidateMappingAccountType(string mappingType, string accountType)
    {
        var allowed = mappingType.Trim().ToUpperInvariant() switch
        {
            "REVENUE" => ["Revenue"],
            "TAX" => ["TaxPayable", "TaxReceivable"],
            "PAYMENT" => ["Cash", "Bank", "Clearing"],
            "RECEIVABLE" => ["AccountsReceivable"],
            "DISCOUNT" => ["Expense", "Revenue"],
            "REFUND" => ["Cash", "Bank", "Clearing", "AccountsPayable", "Liability"],
            "ADVANCE" => ["AdvanceLiability"],
            "DEPOSIT" => ["DepositLiability"],
            "CLEARING" => ["Clearing", "Suspense"],
            _ => Array.Empty<string>()
        };

        return allowed.Length == 0 || allowed.Any(item => item.Equals(accountType, StringComparison.OrdinalIgnoreCase))
            ? null
            : $"{mappingType} mappings require one of these account types: {string.Join(", ", allowed)}.";
    }

    private static bool IsSupportedMappingType(string mappingType) =>
        mappingType.Trim().ToUpperInvariant() is "REVENUE" or "TAX" or "PAYMENT" or "RECEIVABLE" or "DISCOUNT" or "REFUND" or "ADVANCE" or "DEPOSIT" or "CLEARING";

    private static string NormalizeMappingType(string mappingType) =>
        mappingType.Trim().ToUpperInvariant() switch
        {
            "REVENUE" => "Revenue",
            "TAX" => "Tax",
            "PAYMENT" => "Payment",
            "RECEIVABLE" => "Receivable",
            "DISCOUNT" => "Discount",
            "REFUND" => "Refund",
            "ADVANCE" => "Advance",
            "DEPOSIT" => "Deposit",
            "CLEARING" => "Clearing",
            _ => mappingType.Trim()
        };

    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
}
