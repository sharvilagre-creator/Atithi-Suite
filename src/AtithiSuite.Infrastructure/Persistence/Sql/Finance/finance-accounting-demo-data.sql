/*
    Finance and Accounting demo data
    --------------------------------
    Repeatable seed data for manual Finance/Accounting functional testing.

    Target database: AtithiSuite_V1
    Suggested command:
      sqlcmd -S localhost -d AtithiSuite_V1 -E -b -i .\src\AtithiSuite.Infrastructure\Persistence\Sql\Finance\finance-accounting-demo-data.sql
*/

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.ChartOfAccounts', N'U') IS NULL
        THROW 51000, 'Finance ledger tables are missing. Run accounting-finance-ledger-module.sql first.', 1;

    DECLARE @HotelId UNIQUEIDENTIFIER = 'AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA';
    DECLARE @ActorId UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';
    DECLARE @StaffUserId UNIQUEIDENTIFIER = '44444444-4444-4444-4444-444444444444';
    DECLARE @PostingDate DATE = '2026-06-03';
    DECLARE @OlderPostingDate DATE = '2026-05-01';

    IF NOT EXISTS (SELECT 1 FROM dbo.Hotels WHERE HotelId = @HotelId)
    BEGIN
        SELECT TOP (1) @HotelId = HotelId
        FROM dbo.Hotels
        WHERE COALESCE(IsDeleted, 0) = 0
        ORDER BY HotelName;
    END

    IF @HotelId IS NULL
        THROW 51001, 'No active hotel is available for finance demo data.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @ActorId)
    BEGIN
        SELECT TOP (1) @ActorId = UserId
        FROM dbo.Users
        WHERE COALESCE(Status, 'Active') = 'Active'
        ORDER BY CreatedOnUtc;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @StaffUserId)
        SET @StaffUserId = @ActorId;

    IF @ActorId IS NULL
        THROW 51002, 'No active user is available for finance demo data.', 1;

    MERGE dbo.HotelStaffAssignments AS target
    USING (SELECT
        CAST('51000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS Id,
        @HotelId AS HotelId,
        @ActorId AS UserId,
        N'DEMO-FIN-ADMIN' AS EmployeeId,
        N'Finance Admin' AS Designation) AS source
    ON target.HotelId = source.HotelId AND target.UserId = source.UserId
    WHEN MATCHED THEN UPDATE SET
        CanAccessHotel = 1,
        IsPrimaryHotel = CASE WHEN target.IsPrimaryHotel = 1 THEN target.IsPrimaryHotel ELSE 1 END,
        Status = 'Active',
        ModifiedBy = @ActorId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT
        (Id, HotelId, UserId, EmployeeId, DepartmentId, Designation, CanAccessHotel, IsPrimaryHotel, Status, CreatedBy, CreatedOnUtc)
    VALUES
        (source.Id, source.HotelId, source.UserId, source.EmployeeId, NULL, source.Designation, 1, 1, 'Active', @ActorId, SYSUTCDATETIME());

    IF @StaffUserId <> @ActorId
    BEGIN
        MERGE dbo.HotelStaffAssignments AS target
        USING (SELECT
            CAST('51000000-0000-0000-0000-000000000002' AS UNIQUEIDENTIFIER) AS Id,
            @HotelId AS HotelId,
            @StaffUserId AS UserId,
            N'DEMO-FIN-CASHIER' AS EmployeeId,
            N'Demo Cashier' AS Designation) AS source
        ON target.HotelId = source.HotelId AND target.UserId = source.UserId
        WHEN MATCHED THEN UPDATE SET
            CanAccessHotel = 1,
            Status = 'Active',
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT
            (Id, HotelId, UserId, EmployeeId, DepartmentId, Designation, CanAccessHotel, IsPrimaryHotel, Status, CreatedBy, CreatedOnUtc)
        VALUES
            (source.Id, source.HotelId, source.UserId, source.EmployeeId, NULL, source.Designation, 1, 0, 'Active', @ActorId, SYSUTCDATETIME());
    END

    DECLARE @AssetsGroupId UNIQUEIDENTIFIER = '41000000-0000-0000-0000-000000000001';
    DECLARE @RevenueGroupId UNIQUEIDENTIFIER = '41000000-0000-0000-0000-000000000002';
    DECLARE @TaxGroupId UNIQUEIDENTIFIER = '41000000-0000-0000-0000-000000000003';
    DECLARE @BankGroupId UNIQUEIDENTIFIER = '41000000-0000-0000-0000-000000000004';
    DECLARE @ReceivablesGroupId UNIQUEIDENTIFIER = '41000000-0000-0000-0000-000000000005';
    DECLARE @AdvanceGroupId UNIQUEIDENTIFIER = '41000000-0000-0000-0000-000000000006';
    DECLARE @ExpensesGroupId UNIQUEIDENTIFIER = '41000000-0000-0000-0000-000000000007';

    SELECT @AssetsGroupId = AccountGroupId FROM dbo.AccountGroups WHERE GroupCode = N'DEMO_ASSETS';
    SELECT @RevenueGroupId = AccountGroupId FROM dbo.AccountGroups WHERE GroupCode = N'DEMO_REVENUE';
    SELECT @TaxGroupId = AccountGroupId FROM dbo.AccountGroups WHERE GroupCode = N'DEMO_TAX';
    SELECT @BankGroupId = AccountGroupId FROM dbo.AccountGroups WHERE GroupCode = N'DEMO_BANK';
    SELECT @ReceivablesGroupId = AccountGroupId FROM dbo.AccountGroups WHERE GroupCode = N'DEMO_RECEIVABLES';
    SELECT @AdvanceGroupId = AccountGroupId FROM dbo.AccountGroups WHERE GroupCode = N'DEMO_ADVANCE';
    SELECT @ExpensesGroupId = AccountGroupId FROM dbo.AccountGroups WHERE GroupCode = N'DEMO_EXPENSES';

    MERGE dbo.AccountGroups AS target
    USING (VALUES
        (@AssetsGroupId, N'DEMO_ASSETS', N'Assets', CAST(NULL AS UNIQUEIDENTIFIER), N'Asset', 10),
        (@RevenueGroupId, N'DEMO_REVENUE', N'Revenue', NULL, N'Income', 20),
        (@TaxGroupId, N'DEMO_TAX', N'Tax', NULL, N'Liability', 30),
        (@BankGroupId, N'DEMO_BANK', N'Bank', @AssetsGroupId, N'Asset', 40),
        (@ReceivablesGroupId, N'DEMO_RECEIVABLES', N'Receivables', @AssetsGroupId, N'Asset', 50),
        (@AdvanceGroupId, N'DEMO_ADVANCE', N'Advance Liabilities', NULL, N'Liability', 60),
        (@ExpensesGroupId, N'DEMO_EXPENSES', N'Expenses', NULL, N'Expense', 70)
    ) AS source (AccountGroupId, GroupCode, GroupName, ParentGroupId, AccountClass, DisplayOrder)
    ON target.AccountGroupId = source.AccountGroupId
    WHEN MATCHED THEN UPDATE SET
        GroupCode = source.GroupCode,
        GroupName = source.GroupName,
        ParentGroupId = source.ParentGroupId,
        AccountClass = source.AccountClass,
        DisplayOrder = source.DisplayOrder,
        Status = 'Active',
        ModifiedBy = @ActorId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT
        (AccountGroupId, GroupCode, GroupName, ParentGroupId, AccountClass, DisplayOrder, Status, CreatedBy, CreatedOnUtc)
    VALUES
        (source.AccountGroupId, source.GroupCode, source.GroupName, source.ParentGroupId, source.AccountClass, source.DisplayOrder, 'Active', @ActorId, SYSUTCDATETIME());

    DECLARE @CashAccountId UNIQUEIDENTIFIER = '42000000-0000-0000-0000-000000000001';
    DECLARE @BankAccountLedgerId UNIQUEIDENTIFIER = '42000000-0000-0000-0000-000000000002';
    DECLARE @ReceivableAccountId UNIQUEIDENTIFIER = '42000000-0000-0000-0000-000000000003';
    DECLARE @RevenueAccountId UNIQUEIDENTIFIER = '42000000-0000-0000-0000-000000000004';
    DECLARE @TaxPayableAccountId UNIQUEIDENTIFIER = '42000000-0000-0000-0000-000000000005';
    DECLARE @AdvanceLiabilityAccountId UNIQUEIDENTIFIER = '42000000-0000-0000-0000-000000000006';
    DECLARE @DiscountExpenseAccountId UNIQUEIDENTIFIER = '42000000-0000-0000-0000-000000000007';

    SELECT @CashAccountId = AccountId FROM dbo.ChartOfAccounts WHERE HotelId = @HotelId AND AccountCode = N'DEMO-CASH' AND IsDeleted = 0;
    SELECT @BankAccountLedgerId = AccountId FROM dbo.ChartOfAccounts WHERE HotelId = @HotelId AND AccountCode = N'DEMO-BANK' AND IsDeleted = 0;
    SELECT @ReceivableAccountId = AccountId FROM dbo.ChartOfAccounts WHERE HotelId = @HotelId AND AccountCode = N'DEMO-AR' AND IsDeleted = 0;
    SELECT @RevenueAccountId = AccountId FROM dbo.ChartOfAccounts WHERE HotelId = @HotelId AND AccountCode = N'DEMO-ROOM-REV' AND IsDeleted = 0;
    SELECT @TaxPayableAccountId = AccountId FROM dbo.ChartOfAccounts WHERE HotelId = @HotelId AND AccountCode = N'DEMO-GST-PAY' AND IsDeleted = 0;
    SELECT @AdvanceLiabilityAccountId = AccountId FROM dbo.ChartOfAccounts WHERE HotelId = @HotelId AND AccountCode = N'DEMO-ADV-LIAB' AND IsDeleted = 0;
    SELECT @DiscountExpenseAccountId = AccountId FROM dbo.ChartOfAccounts WHERE HotelId = @HotelId AND AccountCode = N'DEMO-DISC-EXP' AND IsDeleted = 0;

    MERGE dbo.ChartOfAccounts AS target
    USING (VALUES
        (@CashAccountId, @HotelId, @AssetsGroupId, N'DEMO-CASH', N'Cash on Hand', N'Cash', N'Debit', 0, 1, 0),
        (@BankAccountLedgerId, @HotelId, @BankGroupId, N'DEMO-BANK', N'HDFC Operating Bank', N'Bank', N'Debit', 0, 1, 0),
        (@ReceivableAccountId, @HotelId, @ReceivablesGroupId, N'DEMO-AR', N'Accounts Receivable - Guests', N'AccountsReceivable', N'Debit', 1, 0, 1),
        (@RevenueAccountId, @HotelId, @RevenueGroupId, N'DEMO-ROOM-REV', N'Room Revenue', N'Revenue', N'Credit', 0, 1, 0),
        (@TaxPayableAccountId, @HotelId, @TaxGroupId, N'DEMO-GST-PAY', N'GST Output Tax Payable', N'TaxPayable', N'Credit', 1, 0, 1),
        (@AdvanceLiabilityAccountId, @HotelId, @AdvanceGroupId, N'DEMO-ADV-LIAB', N'Guest Advance Liability', N'AdvanceLiability', N'Credit', 1, 0, 1),
        (@DiscountExpenseAccountId, @HotelId, @ExpensesGroupId, N'DEMO-DISC-EXP', N'Guest Discount Expense', N'Expense', N'Debit', 0, 1, 0)
    ) AS source (AccountId, HotelId, AccountGroupId, AccountCode, AccountName, AccountType, NormalBalance, IsControlAccount, AllowManualPosting, IsSystemAccount)
    ON target.AccountId = source.AccountId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        AccountGroupId = source.AccountGroupId,
        AccountCode = source.AccountCode,
        AccountName = source.AccountName,
        AccountType = source.AccountType,
        NormalBalance = source.NormalBalance,
        IsControlAccount = source.IsControlAccount,
        AllowManualPosting = source.AllowManualPosting,
        IsSystemAccount = source.IsSystemAccount,
        Status = 'Active',
        IsDeleted = 0,
        ModifiedBy = @ActorId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT
        (AccountId, HotelId, AccountGroupId, AccountCode, AccountName, AccountType, NormalBalance, IsControlAccount, AllowManualPosting, IsSystemAccount, Status, CreatedBy, CreatedOnUtc, IsDeleted)
    VALUES
        (source.AccountId, source.HotelId, source.AccountGroupId, source.AccountCode, source.AccountName, source.AccountType, source.NormalBalance, source.IsControlAccount, source.AllowManualPosting, source.IsSystemAccount, 'Active', @ActorId, SYSUTCDATETIME(), 0);

    DECLARE @FiscalYearId UNIQUEIDENTIFIER = '43000000-0000-0000-0000-000000000001';
    SELECT @FiscalYearId = FiscalYearId FROM dbo.FiscalYears WHERE HotelId = @HotelId AND FiscalYearCode = N'DEMO-FY2026-27';

    MERGE dbo.FiscalYears AS target
    USING (SELECT
        @FiscalYearId AS FiscalYearId,
        @HotelId AS HotelId,
        N'DEMO-FY2026-27' AS FiscalYearCode,
        N'Demo Fiscal Year 2026-27' AS FiscalYearName,
        CAST('2026-04-01' AS DATE) AS StartDate,
        CAST('2027-03-31' AS DATE) AS EndDate,
        CAST(1 AS BIT) AS IsCurrent,
        N'Open' AS FiscalYearStatus) AS source
    ON target.FiscalYearId = source.FiscalYearId
    WHEN MATCHED THEN UPDATE SET
        FiscalYearCode = source.FiscalYearCode,
        FiscalYearName = source.FiscalYearName,
        StartDate = source.StartDate,
        EndDate = source.EndDate,
        IsCurrent = source.IsCurrent,
        FiscalYearStatus = source.FiscalYearStatus,
        ClosedBy = CASE WHEN source.FiscalYearStatus IN ('Closed', 'Locked') THEN @ActorId ELSE NULL END,
        ClosedOnUtc = CASE WHEN source.FiscalYearStatus IN ('Closed', 'Locked') THEN SYSUTCDATETIME() ELSE NULL END
    WHEN NOT MATCHED THEN INSERT
        (FiscalYearId, HotelId, FiscalYearCode, FiscalYearName, StartDate, EndDate, IsCurrent, FiscalYearStatus, CreatedBy, CreatedOnUtc)
    VALUES
        (source.FiscalYearId, source.HotelId, source.FiscalYearCode, source.FiscalYearName, source.StartDate, source.EndDate, source.IsCurrent, source.FiscalYearStatus, @ActorId, SYSUTCDATETIME());

    DECLARE @AprilPeriodId UNIQUEIDENTIFIER = '44000000-0000-0000-0000-000000000001';
    DECLARE @MayPeriodId UNIQUEIDENTIFIER = '44000000-0000-0000-0000-000000000002';
    DECLARE @JunePeriodId UNIQUEIDENTIFIER = '44000000-0000-0000-0000-000000000003';

    SELECT @AprilPeriodId = AccountingPeriodId FROM dbo.AccountingPeriods WHERE FiscalYearId = @FiscalYearId AND PeriodCode = N'DEMO-2026-04';
    SELECT @MayPeriodId = AccountingPeriodId FROM dbo.AccountingPeriods WHERE FiscalYearId = @FiscalYearId AND PeriodCode = N'DEMO-2026-05';
    SELECT @JunePeriodId = AccountingPeriodId FROM dbo.AccountingPeriods WHERE FiscalYearId = @FiscalYearId AND PeriodCode = N'DEMO-2026-06';

    MERGE dbo.AccountingPeriods AS target
    USING (VALUES
        (@AprilPeriodId, @FiscalYearId, @HotelId, N'DEMO-2026-04', N'Demo April 2026', CAST('2026-04-01' AS DATE), CAST('2026-04-30' AS DATE), N'Locked'),
        (@MayPeriodId, @FiscalYearId, @HotelId, N'DEMO-2026-05', N'Demo May 2026', CAST('2026-05-01' AS DATE), CAST('2026-05-31' AS DATE), N'Locked'),
        (@JunePeriodId, @FiscalYearId, @HotelId, N'DEMO-2026-06', N'Demo June 2026', CAST('2026-06-01' AS DATE), CAST('2026-06-30' AS DATE), N'Open')
    ) AS source (AccountingPeriodId, FiscalYearId, HotelId, PeriodCode, PeriodName, StartDate, EndDate, PeriodStatus)
    ON target.AccountingPeriodId = source.AccountingPeriodId
    WHEN MATCHED THEN UPDATE SET
        FiscalYearId = source.FiscalYearId,
        HotelId = source.HotelId,
        PeriodCode = source.PeriodCode,
        PeriodName = source.PeriodName,
        StartDate = source.StartDate,
        EndDate = source.EndDate,
        PeriodStatus = source.PeriodStatus,
        LockedBy = CASE WHEN source.PeriodStatus = 'Locked' THEN @ActorId ELSE NULL END,
        LockedOnUtc = CASE WHEN source.PeriodStatus = 'Locked' THEN SYSUTCDATETIME() ELSE NULL END
    WHEN NOT MATCHED THEN INSERT
        (AccountingPeriodId, FiscalYearId, HotelId, PeriodCode, PeriodName, StartDate, EndDate, PeriodStatus, LockedBy, LockedOnUtc)
    VALUES
        (source.AccountingPeriodId, source.FiscalYearId, source.HotelId, source.PeriodCode, source.PeriodName, source.StartDate, source.EndDate, source.PeriodStatus,
         CASE WHEN source.PeriodStatus = 'Locked' THEN @ActorId ELSE NULL END,
         CASE WHEN source.PeriodStatus = 'Locked' THEN SYSUTCDATETIME() ELSE NULL END);

    DECLARE @MapRevenueRoomId UNIQUEIDENTIFIER = '45000000-0000-0000-0000-000000000001';
    DECLARE @MapRevenueRestaurantId UNIQUEIDENTIFIER = '45000000-0000-0000-0000-000000000002';
    DECLARE @MapTaxGstId UNIQUEIDENTIFIER = '45000000-0000-0000-0000-000000000003';
    DECLARE @MapPaymentCashId UNIQUEIDENTIFIER = '45000000-0000-0000-0000-000000000004';
    DECLARE @MapPaymentBankId UNIQUEIDENTIFIER = '45000000-0000-0000-0000-000000000005';
    DECLARE @MapReceivableGuestId UNIQUEIDENTIFIER = '45000000-0000-0000-0000-000000000006';
    DECLARE @MapAdvanceId UNIQUEIDENTIFIER = '45000000-0000-0000-0000-000000000007';
    DECLARE @MapDiscountId UNIQUEIDENTIFIER = '45000000-0000-0000-0000-000000000008';

    SELECT @MapRevenueRoomId = LedgerMappingId FROM dbo.LedgerMappings WHERE HotelId = @HotelId AND MappingType = N'Revenue' AND SourceKey = N'ROOM_RENT' AND Status = 'Active';
    SELECT @MapRevenueRestaurantId = LedgerMappingId FROM dbo.LedgerMappings WHERE HotelId = @HotelId AND MappingType = N'Revenue' AND SourceKey = N'RESTAURANT' AND Status = 'Active';
    SELECT @MapTaxGstId = LedgerMappingId FROM dbo.LedgerMappings WHERE HotelId = @HotelId AND MappingType = N'Tax' AND SourceKey = N'GST_12' AND Status = 'Active';
    SELECT @MapPaymentCashId = LedgerMappingId FROM dbo.LedgerMappings WHERE HotelId = @HotelId AND MappingType = N'Payment' AND SourceKey = N'CASH' AND Status = 'Active';
    SELECT @MapPaymentBankId = LedgerMappingId FROM dbo.LedgerMappings WHERE HotelId = @HotelId AND MappingType = N'Payment' AND SourceKey = N'BANK_TRANSFER' AND Status = 'Active';
    SELECT @MapReceivableGuestId = LedgerMappingId FROM dbo.LedgerMappings WHERE HotelId = @HotelId AND MappingType = N'Receivable' AND SourceKey = N'GUEST' AND Status = 'Active';
    SELECT @MapAdvanceId = LedgerMappingId FROM dbo.LedgerMappings WHERE HotelId = @HotelId AND MappingType = N'Advance' AND SourceKey = N'CUSTOMER_ADVANCE' AND Status = 'Active';
    SELECT @MapDiscountId = LedgerMappingId FROM dbo.LedgerMappings WHERE HotelId = @HotelId AND MappingType = N'Discount' AND SourceKey = N'PROMO_DISCOUNT' AND Status = 'Active';

    MERGE dbo.LedgerMappings AS target
    USING (VALUES
        (@MapRevenueRoomId, @HotelId, N'Revenue', N'ROOM_RENT', N'Room rent revenue', @RevenueAccountId),
        (@MapRevenueRestaurantId, @HotelId, N'Revenue', N'RESTAURANT', N'Restaurant revenue', @RevenueAccountId),
        (@MapTaxGstId, @HotelId, N'Tax', N'GST_12', N'GST 12 percent output tax', @TaxPayableAccountId),
        (@MapPaymentCashId, @HotelId, N'Payment', N'CASH', N'Cash payment', @CashAccountId),
        (@MapPaymentBankId, @HotelId, N'Payment', N'BANK_TRANSFER', N'Bank transfer payment', @BankAccountLedgerId),
        (@MapReceivableGuestId, @HotelId, N'Receivable', N'GUEST', N'Guest receivable', @ReceivableAccountId),
        (@MapAdvanceId, @HotelId, N'Advance', N'CUSTOMER_ADVANCE', N'Customer advance liability', @AdvanceLiabilityAccountId),
        (@MapDiscountId, @HotelId, N'Discount', N'PROMO_DISCOUNT', N'Promotional discount', @DiscountExpenseAccountId)
    ) AS source (LedgerMappingId, HotelId, MappingType, SourceKey, SourceName, AccountId)
    ON target.LedgerMappingId = source.LedgerMappingId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        MappingType = source.MappingType,
        SourceKey = source.SourceKey,
        SourceName = source.SourceName,
        AccountId = source.AccountId,
        EffectiveFrom = '2026-04-01',
        EffectiveTo = NULL,
        Status = 'Active',
        ModifiedBy = @ActorId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT
        (LedgerMappingId, HotelId, MappingType, SourceKey, SourceName, AccountId, EffectiveFrom, EffectiveTo, Status, CreatedBy, CreatedOnUtc)
    VALUES
        (source.LedgerMappingId, source.HotelId, source.MappingType, source.SourceKey, source.SourceName, source.AccountId, '2026-04-01', NULL, 'Active', @ActorId, SYSUTCDATETIME());

    DECLARE @InvoiceRuleId UNIQUEIDENTIFIER = '46000000-0000-0000-0000-000000000001';
    DECLARE @PaymentRuleId UNIQUEIDENTIFIER = '46000000-0000-0000-0000-000000000002';

    MERGE dbo.PostingRules AS target
    USING (VALUES
        (@InvoiceRuleId, @HotelId, N'INVOICE_POSTED', N'Demo invoice posting', N'Invoice', N'OnEvent', CAST(1 AS BIT), N'Active'),
        (@PaymentRuleId, @HotelId, N'PAYMENT_COLLECTED', N'Demo payment collection', N'Payment', N'OnEvent', CAST(1 AS BIT), N'Active')
    ) AS source (PostingRuleId, HotelId, EventCode, RuleName, SourceType, PostingTiming, IsDefault, Status)
    ON target.PostingRuleId = source.PostingRuleId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        EventCode = source.EventCode,
        RuleName = source.RuleName,
        SourceType = source.SourceType,
        PostingTiming = source.PostingTiming,
        IsDefault = source.IsDefault,
        Status = source.Status,
        EffectiveFrom = '2026-04-01',
        EffectiveTo = NULL,
        ModifiedBy = @ActorId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT
        (PostingRuleId, HotelId, EventCode, RuleName, SourceType, PostingTiming, IsDefault, Status, EffectiveFrom, EffectiveTo, CreatedBy, CreatedOnUtc)
    VALUES
        (source.PostingRuleId, source.HotelId, source.EventCode, source.RuleName, source.SourceType, source.PostingTiming, source.IsDefault, source.Status, '2026-04-01', NULL, @ActorId, SYSUTCDATETIME());

    DELETE FROM dbo.PostingRuleLines WHERE PostingRuleId IN (@InvoiceRuleId, @PaymentRuleId);

    INSERT INTO dbo.PostingRuleLines
        (PostingRuleLineId, PostingRuleId, LineNumber, DebitCredit, AccountId, AmountSource, DescriptionTemplate, DimensionSource, IsTaxLine, IsReceivableLine, IsCashBankLine, Status)
    VALUES
        ('46100000-0000-0000-0000-000000000001', @InvoiceRuleId, 1, N'Debit', @ReceivableAccountId, N'Amount', N'Invoice receivable {sourceDocumentNumber}', NULL, 0, 1, 0, N'Active'),
        ('46100000-0000-0000-0000-000000000002', @InvoiceRuleId, 2, N'Credit', @RevenueAccountId, N'TaxableAmount', N'Room revenue {sourceDocumentNumber}', NULL, 0, 0, 0, N'Active'),
        ('46100000-0000-0000-0000-000000000003', @InvoiceRuleId, 3, N'Credit', @TaxPayableAccountId, N'TaxAmount', N'GST output {sourceDocumentNumber}', NULL, 1, 0, 0, N'Active'),
        ('46100000-0000-0000-0000-000000000004', @PaymentRuleId, 1, N'Debit', @CashAccountId, N'CashBankAmount', N'Payment received {sourceDocumentNumber}', NULL, 0, 0, 1, N'Active'),
        ('46100000-0000-0000-0000-000000000005', @PaymentRuleId, 2, N'Credit', @ReceivableAccountId, N'Amount', N'Receivable settled {sourceDocumentNumber}', NULL, 0, 1, 0, N'Active');

    DECLARE @BankAccountId UNIQUEIDENTIFIER = '47000000-0000-0000-0000-000000000001';
    SELECT @BankAccountId = BankAccountId
    FROM dbo.BankAccounts
    WHERE HotelId = @HotelId AND AccountId = @BankAccountLedgerId AND AccountDisplayName = N'HDFC Operating - Demo';

    MERGE dbo.BankAccounts AS target
    USING (SELECT
        @BankAccountId AS BankAccountId,
        @HotelId AS HotelId,
        @BankAccountLedgerId AS AccountId,
        N'HDFC Bank' AS BankName,
        N'XXXX1234' AS AccountNumberMasked,
        N'HDFC0001234' AS IfscCode,
        N'HDFC Operating - Demo' AS AccountDisplayName,
        N'Active' AS Status) AS source
    ON target.BankAccountId = source.BankAccountId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        AccountId = source.AccountId,
        BankName = source.BankName,
        AccountNumberMasked = source.AccountNumberMasked,
        IfscCode = source.IfscCode,
        AccountDisplayName = source.AccountDisplayName,
        Status = source.Status
    WHEN NOT MATCHED THEN INSERT
        (BankAccountId, HotelId, AccountId, BankName, AccountNumberMasked, IfscCode, AccountDisplayName, Status)
    VALUES
        (source.BankAccountId, source.HotelId, source.AccountId, source.BankName, source.AccountNumberMasked, source.IfscCode, source.AccountDisplayName, source.Status);

    DECLARE @InvoiceSourceId UNIQUEIDENTIFIER = '70000000-0000-0000-0000-000000000001';
    DECLARE @PaymentSourceId UNIQUEIDENTIFIER = '70000000-0000-0000-0000-000000000002';
    DECLARE @OverdueInvoiceSourceId UNIQUEIDENTIFIER = '70000000-0000-0000-0000-000000000003';
    DECLARE @FailedInvoiceSourceId UNIQUEIDENTIFIER = '70000000-0000-0000-0000-000000000004';

    DECLARE @InvoiceJournalId UNIQUEIDENTIFIER = '48000000-0000-0000-0000-000000000001';
    DECLARE @PaymentJournalId UNIQUEIDENTIFIER = '48000000-0000-0000-0000-000000000002';
    DECLARE @OverdueJournalId UNIQUEIDENTIFIER = '48000000-0000-0000-0000-000000000003';

    SELECT @InvoiceJournalId = JournalEntryId FROM dbo.JournalEntries WHERE HotelId = @HotelId AND JournalNumber = N'DEMO-JRN-20260603-001';
    SELECT @PaymentJournalId = JournalEntryId FROM dbo.JournalEntries WHERE HotelId = @HotelId AND JournalNumber = N'DEMO-JRN-20260603-002';
    SELECT @OverdueJournalId = JournalEntryId FROM dbo.JournalEntries WHERE HotelId = @HotelId AND JournalNumber = N'DEMO-JRN-20260501-001';

    MERGE dbo.JournalEntries AS target
    USING (VALUES
        (@InvoiceJournalId, @HotelId, N'DEMO-JRN-20260603-001', N'System', @PostingDate, @JunePeriodId, N'Invoice', @InvoiceSourceId, N'INV-DEMO-0001', N'Demo invoice posting', CAST(11200.00 AS DECIMAL(18,2)), CAST(11200.00 AS DECIMAL(18,2)), N'Posted'),
        (@PaymentJournalId, @HotelId, N'DEMO-JRN-20260603-002', N'System', @PostingDate, @JunePeriodId, N'Payment', @PaymentSourceId, N'PAY-DEMO-0001', N'Demo payment collection', CAST(7500.00 AS DECIMAL(18,2)), CAST(7500.00 AS DECIMAL(18,2)), N'Posted'),
        (@OverdueJournalId, @HotelId, N'DEMO-JRN-20260501-001', N'System', @OlderPostingDate, @MayPeriodId, N'Invoice', @OverdueInvoiceSourceId, N'INV-DEMO-OVERDUE', N'Demo overdue receivable', CAST(3000.00 AS DECIMAL(18,2)), CAST(3000.00 AS DECIMAL(18,2)), N'Posted')
    ) AS source (JournalEntryId, HotelId, JournalNumber, JournalType, PostingDate, AccountingPeriodId, SourceType, SourceId, SourceDocumentNumber, Description, TotalDebit, TotalCredit, JournalStatus)
    ON target.JournalEntryId = source.JournalEntryId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        JournalNumber = source.JournalNumber,
        JournalType = source.JournalType,
        PostingDate = source.PostingDate,
        AccountingPeriodId = source.AccountingPeriodId,
        SourceType = source.SourceType,
        SourceId = source.SourceId,
        SourceDocumentNumber = source.SourceDocumentNumber,
        Description = source.Description,
        TotalDebit = source.TotalDebit,
        TotalCredit = source.TotalCredit,
        JournalStatus = source.JournalStatus,
        ReversalOfJournalEntryId = NULL,
        PostedBy = @ActorId,
        PostedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT
        (JournalEntryId, HotelId, JournalNumber, JournalType, PostingDate, AccountingPeriodId, SourceType, SourceId, SourceDocumentNumber, Description, TotalDebit, TotalCredit, JournalStatus, PostedBy, PostedOnUtc, CreatedBy, CreatedOnUtc)
    VALUES
        (source.JournalEntryId, source.HotelId, source.JournalNumber, source.JournalType, source.PostingDate, source.AccountingPeriodId, source.SourceType, source.SourceId, source.SourceDocumentNumber, source.Description, source.TotalDebit, source.TotalCredit, source.JournalStatus, @ActorId, SYSUTCDATETIME(), @ActorId, SYSUTCDATETIME());

    DELETE FROM dbo.GeneralLedgerEntries WHERE JournalEntryId IN (@InvoiceJournalId, @PaymentJournalId, @OverdueJournalId);
    DELETE FROM dbo.JournalEntryLines WHERE JournalEntryId IN (@InvoiceJournalId, @PaymentJournalId, @OverdueJournalId);

    INSERT INTO dbo.JournalEntryLines
        (JournalEntryLineId, JournalEntryId, HotelId, LineNumber, AccountId, DebitAmount, CreditAmount, Description, PartyType, PartyId, DimensionJson, SourceLineType, SourceLineId, IsReceivableLine, IsTaxLine, IsCashBankLine)
    VALUES
        ('48100000-0000-0000-0000-000000000001', @InvoiceJournalId, @HotelId, 1, @ReceivableAccountId, 11200.00, 0.00, N'Demo invoice receivable INV-DEMO-0001', N'Guest', NULL, NULL, N'RoomCharge', NULL, 1, 0, 0),
        ('48100000-0000-0000-0000-000000000002', @InvoiceJournalId, @HotelId, 2, @RevenueAccountId, 0.00, 10000.00, N'Demo room revenue INV-DEMO-0001', NULL, NULL, NULL, N'RoomCharge', NULL, 0, 0, 0),
        ('48100000-0000-0000-0000-000000000003', @InvoiceJournalId, @HotelId, 3, @TaxPayableAccountId, 0.00, 1200.00, N'Demo GST output INV-DEMO-0001', NULL, NULL, NULL, N'Tax', NULL, 0, 1, 0),
        ('48100000-0000-0000-0000-000000000004', @PaymentJournalId, @HotelId, 1, @BankAccountLedgerId, 5000.00, 0.00, N'Demo bank receipt PAY-DEMO-0001', NULL, NULL, NULL, N'BankTransfer', NULL, 0, 0, 1),
        ('48100000-0000-0000-0000-000000000005', @PaymentJournalId, @HotelId, 2, @CashAccountId, 2500.00, 0.00, N'Demo cash receipt PAY-DEMO-0001', NULL, NULL, NULL, N'Cash', NULL, 0, 0, 1),
        ('48100000-0000-0000-0000-000000000006', @PaymentJournalId, @HotelId, 3, @ReceivableAccountId, 0.00, 7500.00, N'Demo receivable settlement PAY-DEMO-0001', N'Guest', NULL, NULL, N'Payment', NULL, 1, 0, 0),
        ('48100000-0000-0000-0000-000000000007', @OverdueJournalId, @HotelId, 1, @ReceivableAccountId, 3000.00, 0.00, N'Demo overdue receivable INV-DEMO-OVERDUE', N'Guest', NULL, NULL, N'RoomCharge', NULL, 1, 0, 0),
        ('48100000-0000-0000-0000-000000000008', @OverdueJournalId, @HotelId, 2, @RevenueAccountId, 0.00, 3000.00, N'Demo overdue revenue INV-DEMO-OVERDUE', NULL, NULL, NULL, N'RoomCharge', NULL, 0, 0, 0);

    INSERT INTO dbo.GeneralLedgerEntries
        (GeneralLedgerEntryId, HotelId, JournalEntryId, JournalEntryLineId, AccountId, PostingDate, AccountingPeriodId, DebitAmount, CreditAmount, BalanceImpact, Description, SourceType, SourceId, SourceDocumentNumber, CreatedOnUtc)
    SELECT
        v.GeneralLedgerEntryId,
        @HotelId,
        v.JournalEntryId,
        v.JournalEntryLineId,
        v.AccountId,
        v.PostingDate,
        v.AccountingPeriodId,
        v.DebitAmount,
        v.CreditAmount,
        CASE WHEN coa.NormalBalance = 'Debit' THEN v.DebitAmount - v.CreditAmount ELSE v.CreditAmount - v.DebitAmount END,
        v.Description,
        v.SourceType,
        v.SourceId,
        v.SourceDocumentNumber,
        SYSUTCDATETIME()
    FROM (VALUES
        (CAST('48200000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER), @InvoiceJournalId, CAST('48100000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER), @ReceivableAccountId, @PostingDate, @JunePeriodId, CAST(11200.00 AS DECIMAL(18,2)), CAST(0.00 AS DECIMAL(18,2)), N'Demo invoice receivable INV-DEMO-0001', N'Invoice', @InvoiceSourceId, N'INV-DEMO-0001'),
        ('48200000-0000-0000-0000-000000000002', @InvoiceJournalId, '48100000-0000-0000-0000-000000000002', @RevenueAccountId, @PostingDate, @JunePeriodId, 0.00, 10000.00, N'Demo room revenue INV-DEMO-0001', N'Invoice', @InvoiceSourceId, N'INV-DEMO-0001'),
        ('48200000-0000-0000-0000-000000000003', @InvoiceJournalId, '48100000-0000-0000-0000-000000000003', @TaxPayableAccountId, @PostingDate, @JunePeriodId, 0.00, 1200.00, N'Demo GST output INV-DEMO-0001', N'Invoice', @InvoiceSourceId, N'INV-DEMO-0001'),
        ('48200000-0000-0000-0000-000000000004', @PaymentJournalId, '48100000-0000-0000-0000-000000000004', @BankAccountLedgerId, @PostingDate, @JunePeriodId, 5000.00, 0.00, N'Demo bank receipt PAY-DEMO-0001', N'Payment', @PaymentSourceId, N'PAY-DEMO-0001'),
        ('48200000-0000-0000-0000-000000000005', @PaymentJournalId, '48100000-0000-0000-0000-000000000005', @CashAccountId, @PostingDate, @JunePeriodId, 2500.00, 0.00, N'Demo cash receipt PAY-DEMO-0001', N'Payment', @PaymentSourceId, N'PAY-DEMO-0001'),
        ('48200000-0000-0000-0000-000000000006', @PaymentJournalId, '48100000-0000-0000-0000-000000000006', @ReceivableAccountId, @PostingDate, @JunePeriodId, 0.00, 7500.00, N'Demo receivable settlement PAY-DEMO-0001', N'Payment', @PaymentSourceId, N'PAY-DEMO-0001'),
        ('48200000-0000-0000-0000-000000000007', @OverdueJournalId, '48100000-0000-0000-0000-000000000007', @ReceivableAccountId, @OlderPostingDate, @MayPeriodId, 3000.00, 0.00, N'Demo overdue receivable INV-DEMO-OVERDUE', N'Invoice', @OverdueInvoiceSourceId, N'INV-DEMO-OVERDUE'),
        ('48200000-0000-0000-0000-000000000008', @OverdueJournalId, '48100000-0000-0000-0000-000000000008', @RevenueAccountId, @OlderPostingDate, @MayPeriodId, 0.00, 3000.00, N'Demo overdue revenue INV-DEMO-OVERDUE', N'Invoice', @OverdueInvoiceSourceId, N'INV-DEMO-OVERDUE')
    ) AS v (GeneralLedgerEntryId, JournalEntryId, JournalEntryLineId, AccountId, PostingDate, AccountingPeriodId, DebitAmount, CreditAmount, Description, SourceType, SourceId, SourceDocumentNumber)
    INNER JOIN dbo.ChartOfAccounts coa ON coa.AccountId = v.AccountId;

    MERGE dbo.ReceivableEntries AS target
    USING (VALUES
        (CAST('49000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER), @HotelId, N'Guest', CAST(NULL AS UNIQUEIDENTIFIER), N'Demo Guest - Ramesh Patil', @InvoiceSourceId, @InvoiceJournalId, @ReceivableAccountId, N'Invoice', N'INV-DEMO-0001', @PostingDate, CAST('2026-06-10' AS DATE), CAST(11200.00 AS DECIMAL(18,2)), CAST(7500.00 AS DECIMAL(18,2)), CAST(3700.00 AS DECIMAL(18,2)), N'Open'),
        ('49000000-0000-0000-0000-000000000002', @HotelId, N'Guest', NULL, N'Demo Guest - Priya Shah', @PaymentSourceId, @PaymentJournalId, @ReceivableAccountId, N'Invoice', N'INV-DEMO-PAID', CAST('2026-06-02' AS DATE), CAST('2026-06-02' AS DATE), 5000.00, 5000.00, 0.00, N'Settled'),
        ('49000000-0000-0000-0000-000000000003', @HotelId, N'Guest', NULL, N'Demo Guest - Overdue Balance', @OverdueInvoiceSourceId, @OverdueJournalId, @ReceivableAccountId, N'Invoice', N'INV-DEMO-OVERDUE', @OlderPostingDate, CAST('2026-05-15' AS DATE), 3000.00, 0.00, 3000.00, N'Open')
    ) AS source (ReceivableEntryId, HotelId, PartyType, PartyId, PartyNameSnapshot, InvoiceId, JournalEntryId, AccountId, DocumentType, DocumentNumber, DocumentDate, DueDate, DebitAmount, CreditAmount, BalanceAmount, ReceivableStatus)
    ON target.ReceivableEntryId = source.ReceivableEntryId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        PartyType = source.PartyType,
        PartyId = source.PartyId,
        PartyNameSnapshot = source.PartyNameSnapshot,
        InvoiceId = source.InvoiceId,
        JournalEntryId = source.JournalEntryId,
        AccountId = source.AccountId,
        DocumentType = source.DocumentType,
        DocumentNumber = source.DocumentNumber,
        DocumentDate = source.DocumentDate,
        DueDate = source.DueDate,
        DebitAmount = source.DebitAmount,
        CreditAmount = source.CreditAmount,
        BalanceAmount = source.BalanceAmount,
        ReceivableStatus = source.ReceivableStatus
    WHEN NOT MATCHED THEN INSERT
        (ReceivableEntryId, HotelId, PartyType, PartyId, PartyNameSnapshot, InvoiceId, JournalEntryId, AccountId, DocumentType, DocumentNumber, DocumentDate, DueDate, DebitAmount, CreditAmount, BalanceAmount, ReceivableStatus, CreatedOnUtc)
    VALUES
        (source.ReceivableEntryId, source.HotelId, source.PartyType, source.PartyId, source.PartyNameSnapshot, source.InvoiceId, source.JournalEntryId, source.AccountId, source.DocumentType, source.DocumentNumber, source.DocumentDate, source.DueDate, source.DebitAmount, source.CreditAmount, source.BalanceAmount, source.ReceivableStatus, SYSUTCDATETIME());

    MERGE dbo.TaxLedgerEntries AS target
    USING (SELECT
        CAST('4A000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS TaxLedgerEntryId,
        @HotelId AS HotelId,
        @InvoiceJournalId AS JournalEntryId,
        @InvoiceSourceId AS InvoiceId,
        N'Invoice' AS SourceType,
        @InvoiceSourceId AS SourceId,
        N'GST' AS TaxType,
        N'GST 12% Output' AS TaxName,
        N'27ABCDE1234F1Z5' AS GstinSnapshot,
        N'Maharashtra' AS PlaceOfSupply,
        N'996311' AS HsnSacCode,
        CAST(10000.00 AS DECIMAL(18,2)) AS TaxableAmount,
        CAST(12.0000 AS DECIMAL(9,4)) AS TaxRate,
        CAST(600.00 AS DECIMAL(18,2)) AS CgstAmount,
        CAST(600.00 AS DECIMAL(18,2)) AS SgstAmount,
        CAST(0.00 AS DECIMAL(18,2)) AS IgstAmount,
        CAST(0.00 AS DECIMAL(18,2)) AS CessAmount,
        CAST(1200.00 AS DECIMAL(18,2)) AS TotalTaxAmount,
        N'DEMO-IRN-INV-0001' AS Irn,
        N'DEMO-ACK-0001' AS AckNumber,
        N'Generated' AS EInvoiceStatus) AS source
    ON target.TaxLedgerEntryId = source.TaxLedgerEntryId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        JournalEntryId = source.JournalEntryId,
        InvoiceId = source.InvoiceId,
        SourceType = source.SourceType,
        SourceId = source.SourceId,
        TaxType = source.TaxType,
        TaxName = source.TaxName,
        GstinSnapshot = source.GstinSnapshot,
        PlaceOfSupply = source.PlaceOfSupply,
        HsnSacCode = source.HsnSacCode,
        TaxableAmount = source.TaxableAmount,
        TaxRate = source.TaxRate,
        CgstAmount = source.CgstAmount,
        SgstAmount = source.SgstAmount,
        IgstAmount = source.IgstAmount,
        CessAmount = source.CessAmount,
        TotalTaxAmount = source.TotalTaxAmount,
        Irn = source.Irn,
        AckNumber = source.AckNumber,
        AckDateUtc = SYSUTCDATETIME(),
        EInvoiceStatus = source.EInvoiceStatus,
        CreatedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT
        (TaxLedgerEntryId, HotelId, JournalEntryId, InvoiceId, SourceType, SourceId, TaxType, TaxName, GstinSnapshot, PlaceOfSupply, HsnSacCode, TaxableAmount, TaxRate, CgstAmount, SgstAmount, IgstAmount, CessAmount, TotalTaxAmount, Irn, AckNumber, AckDateUtc, EInvoiceStatus, CreatedOnUtc)
    VALUES
        (source.TaxLedgerEntryId, source.HotelId, source.JournalEntryId, source.InvoiceId, source.SourceType, source.SourceId, source.TaxType, source.TaxName, source.GstinSnapshot, source.PlaceOfSupply, source.HsnSacCode, source.TaxableAmount, source.TaxRate, source.CgstAmount, source.SgstAmount, source.IgstAmount, source.CessAmount, source.TotalTaxAmount, source.Irn, source.AckNumber, SYSUTCDATETIME(), source.EInvoiceStatus, SYSUTCDATETIME());

    MERGE dbo.CashBankLedgerEntries AS target
    USING (VALUES
        (CAST('4B000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER), @HotelId, @BankAccountLedgerId, @BankAccountId, @PaymentJournalId, @PaymentSourceId, N'BankTransfer', @PostingDate, N'BANK-DEMO-5000', N'Demo bank receipt for reconciliation', CAST(5000.00 AS DECIMAL(18,2)), CAST(0.00 AS DECIMAL(18,2)), N'Unreconciled'),
        ('4B000000-0000-0000-0000-000000000002', @HotelId, @CashAccountId, CAST(NULL AS UNIQUEIDENTIFIER), @PaymentJournalId, @PaymentSourceId, N'Cash', @PostingDate, N'CASH-DEMO-2500', N'Demo cash receipt for cashier closing', 2500.00, 0.00, N'Unreconciled')
    ) AS source (CashBankLedgerEntryId, HotelId, AccountId, BankAccountId, JournalEntryId, PaymentId, PaymentMethod, TransactionDate, ReferenceNumber, Description, DebitAmount, CreditAmount, ReconciliationStatus)
    ON target.CashBankLedgerEntryId = source.CashBankLedgerEntryId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        AccountId = source.AccountId,
        BankAccountId = source.BankAccountId,
        JournalEntryId = source.JournalEntryId,
        PaymentId = source.PaymentId,
        PaymentMethod = source.PaymentMethod,
        TransactionDate = source.TransactionDate,
        ReferenceNumber = source.ReferenceNumber,
        Description = source.Description,
        DebitAmount = source.DebitAmount,
        CreditAmount = source.CreditAmount,
        ReconciliationStatus = source.ReconciliationStatus,
        ReconciledOnUtc = NULL,
        ReconciledBy = NULL,
        CreatedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT
        (CashBankLedgerEntryId, HotelId, AccountId, BankAccountId, JournalEntryId, PaymentId, PaymentMethod, TransactionDate, ReferenceNumber, Description, DebitAmount, CreditAmount, ReconciliationStatus, CreatedOnUtc)
    VALUES
        (source.CashBankLedgerEntryId, source.HotelId, source.AccountId, source.BankAccountId, source.JournalEntryId, source.PaymentId, source.PaymentMethod, source.TransactionDate, source.ReferenceNumber, source.Description, source.DebitAmount, source.CreditAmount, source.ReconciliationStatus, SYSUTCDATETIME());

    MERGE dbo.BankReconciliationLines AS target
    USING (VALUES
        (CAST('4C000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER), @HotelId, @BankAccountId, CAST('2026-06-04' AS DATE), N'BANK-STMT-DEMO-5000', N'Demo statement credit to match with bank receipt', CAST(0.00 AS DECIMAL(18,2)), CAST(5000.00 AS DECIMAL(18,2)), N'Unmatched'),
        ('4C000000-0000-0000-0000-000000000002', @HotelId, @BankAccountId, CAST('2026-06-03' AS DATE), N'BANK-STMT-DEMO-FEE', N'Demo bank fee line available for ignore', 300.00, 0.00, N'Unmatched')
    ) AS source (BankReconciliationLineId, HotelId, BankAccountId, StatementDate, BankReferenceNumber, Description, DebitAmount, CreditAmount, MatchStatus)
    ON target.BankReconciliationLineId = source.BankReconciliationLineId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        BankAccountId = source.BankAccountId,
        StatementDate = source.StatementDate,
        BankReferenceNumber = source.BankReferenceNumber,
        Description = source.Description,
        DebitAmount = source.DebitAmount,
        CreditAmount = source.CreditAmount,
        MatchedCashBankLedgerEntryId = NULL,
        MatchStatus = source.MatchStatus,
        MatchReason = NULL,
        MatchedBy = NULL,
        MatchedOnUtc = NULL,
        CreatedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT
        (BankReconciliationLineId, HotelId, BankAccountId, StatementDate, BankReferenceNumber, Description, DebitAmount, CreditAmount, MatchedCashBankLedgerEntryId, MatchStatus, MatchReason, CreatedOnUtc, MatchedBy, MatchedOnUtc)
    VALUES
        (source.BankReconciliationLineId, source.HotelId, source.BankAccountId, source.StatementDate, source.BankReferenceNumber, source.Description, source.DebitAmount, source.CreditAmount, NULL, source.MatchStatus, NULL, SYSUTCDATETIME(), NULL, NULL);

    DECLARE @QueueInvoicePostedId UNIQUEIDENTIFIER = '4D000000-0000-0000-0000-000000000001';
    DECLARE @QueuePaymentPostedId UNIQUEIDENTIFIER = '4D000000-0000-0000-0000-000000000002';
    DECLARE @QueueFailedId UNIQUEIDENTIFIER = '4D000000-0000-0000-0000-000000000003';

    SELECT @QueueInvoicePostedId = AccountingPostingQueueId FROM dbo.AccountingPostingQueue WHERE HotelId = @HotelId AND EventCode = N'INVOICE_POSTED' AND SourceType = N'Invoice' AND SourceId = @InvoiceSourceId AND QueueStatus <> 'Cancelled';
    SELECT @QueuePaymentPostedId = AccountingPostingQueueId FROM dbo.AccountingPostingQueue WHERE HotelId = @HotelId AND EventCode = N'PAYMENT_COLLECTED' AND SourceType = N'Payment' AND SourceId = @PaymentSourceId AND QueueStatus <> 'Cancelled';
    SELECT @QueueFailedId = AccountingPostingQueueId FROM dbo.AccountingPostingQueue WHERE HotelId = @HotelId AND EventCode = N'INVOICE_POSTED' AND SourceType = N'Invoice' AND SourceId = @FailedInvoiceSourceId AND QueueStatus <> 'Cancelled';

    MERGE dbo.AccountingPostingQueue AS target
    USING (VALUES
        (@QueueInvoicePostedId, @HotelId, N'INVOICE_POSTED', N'Invoice', @InvoiceSourceId, N'INV-DEMO-0001', @PostingDate, N'{"hotelId":"AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA","sourceId":"70000000-0000-0000-0000-000000000001","sourceType":"Invoice","eventCode":"INVOICE_POSTED","sourceDocumentNumber":"INV-DEMO-0001","postingDate":"2026-06-03","amount":11200.00,"taxableAmount":10000.00,"taxAmount":1200.00,"cashBankAmount":11200.00,"partyType":"Guest","partyName":"Demo Guest - Ramesh Patil"}', N'Posted', 1, CAST(NULL AS NVARCHAR(100)), CAST(NULL AS NVARCHAR(2000)), @InvoiceJournalId),
        (@QueuePaymentPostedId, @HotelId, N'PAYMENT_COLLECTED', N'Payment', @PaymentSourceId, N'PAY-DEMO-0001', @PostingDate, N'{"hotelId":"AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA","sourceId":"70000000-0000-0000-0000-000000000002","sourceType":"Payment","eventCode":"PAYMENT_COLLECTED","sourceDocumentNumber":"PAY-DEMO-0001","postingDate":"2026-06-03","amount":7500.00,"taxableAmount":0.00,"taxAmount":0.00,"cashBankAmount":7500.00,"partyType":"Guest","partyName":"Demo Guest - Ramesh Patil","paymentMethod":"Cash","referenceNumber":"PAY-DEMO-0001"}', N'Posted', 1, NULL, NULL, @PaymentJournalId),
        (@QueueFailedId, @HotelId, N'INVOICE_POSTED', N'Invoice', @FailedInvoiceSourceId, N'INV-DEMO-FAILED', @PostingDate, N'{"hotelId":"AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA","sourceId":"70000000-0000-0000-0000-000000000004","sourceType":"Invoice","eventCode":"INVOICE_POSTED","sourceDocumentNumber":"INV-DEMO-FAILED","postingDate":"2026-06-03","amount":5000.00,"taxableAmount":4500.00,"taxAmount":500.00,"cashBankAmount":5000.00,"partyType":"Guest","partyName":"Demo Retry Guest"}', N'Failed', 1, N'DEMO_RETRY', N'Demo failed posting item. Use Retry to process it with the active demo invoice posting rule.', CAST(NULL AS UNIQUEIDENTIFIER))
    ) AS source (AccountingPostingQueueId, HotelId, EventCode, SourceType, SourceId, SourceDocumentNumber, PostingDate, PayloadJson, QueueStatus, AttemptCount, LastErrorCode, LastErrorMessage, JournalEntryId)
    ON target.AccountingPostingQueueId = source.AccountingPostingQueueId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        EventCode = source.EventCode,
        SourceType = source.SourceType,
        SourceId = source.SourceId,
        SourceDocumentNumber = source.SourceDocumentNumber,
        PostingDate = source.PostingDate,
        PayloadJson = source.PayloadJson,
        PayloadHash = HASHBYTES('SHA2_256', CONVERT(VARBINARY(MAX), source.PayloadJson)),
        QueueStatus = source.QueueStatus,
        AttemptCount = source.AttemptCount,
        LastAttemptOnUtc = CASE WHEN source.AttemptCount > 0 THEN SYSUTCDATETIME() ELSE NULL END,
        LastErrorCode = source.LastErrorCode,
        LastErrorMessage = source.LastErrorMessage,
        JournalEntryId = source.JournalEntryId,
        CreatedBy = @ActorId,
        LockedByWorkerId = NULL,
        LockedUntilUtc = NULL
    WHEN NOT MATCHED THEN INSERT
        (AccountingPostingQueueId, HotelId, EventCode, SourceType, SourceId, SourceDocumentNumber, PostingDate, PayloadJson, PayloadHash, QueueStatus, AttemptCount, LastAttemptOnUtc, LastErrorCode, LastErrorMessage, JournalEntryId, CreatedOnUtc, CreatedBy, LockedByWorkerId, LockedUntilUtc)
    VALUES
        (source.AccountingPostingQueueId, source.HotelId, source.EventCode, source.SourceType, source.SourceId, source.SourceDocumentNumber, source.PostingDate, source.PayloadJson, HASHBYTES('SHA2_256', CONVERT(VARBINARY(MAX), source.PayloadJson)), source.QueueStatus, source.AttemptCount, CASE WHEN source.AttemptCount > 0 THEN SYSUTCDATETIME() ELSE NULL END, source.LastErrorCode, source.LastErrorMessage, source.JournalEntryId, SYSUTCDATETIME(), @ActorId, NULL, NULL);

    MERGE dbo.CashierShiftSessions AS target
    USING (VALUES
        (CAST('4E000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER), @HotelId, @StaffUserId, CAST(NULL AS UNIQUEIDENTIFIER), N'DEMO-OPEN-20260604', CAST(1000.00 AS DECIMAL(18,2)), CAST(3500.00 AS DECIMAL(18,2)), CAST(NULL AS DECIMAL(18,2)), CAST(NULL AS DECIMAL(18,2)), CAST('09:00:00' AS TIME(0)), CAST('18:00:00' AS TIME(0)), DATEADD(MINUTE, 750, CAST(CONVERT(DATE, DATEADD(MINUTE, 330, SYSUTCDATETIME())) AS DATETIME2(7))), 30, DATEADD(HOUR, -4, SYSUTCDATETIME()), CAST(NULL AS DATETIME2(7)), N'Open', CAST(0 AS BIT), CAST(NULL AS DATETIME2(7)), CAST(NULL AS NVARCHAR(500)), CAST(NULL AS UNIQUEIDENTIFIER), CAST(NULL AS DATETIME2(7)), N'Demo open shift. Select this row and close with counted cash.'),
        ('4E000000-0000-0000-0000-000000000002', @HotelId, @StaffUserId, NULL, N'DEMO-CLOSED-20260603', 1000.00, 3500.00, 3450.00, -50.00, CAST('09:00:00' AS TIME(0)), CAST('18:00:00' AS TIME(0)), CAST('2026-06-03T12:30:00' AS DATETIME2(7)), 30, CAST('2026-06-03T03:00:00' AS DATETIME2(7)), CAST('2026-06-03T15:00:00' AS DATETIME2(7)), N'Closed', 0, NULL, NULL, NULL, NULL, N'Demo closed shift. Select this row and approve it.')
    ) AS source (CashierShiftSessionId, HotelId, UserId, OutletId, ShiftNumber, OpeningCashAmount, ExpectedCashAmount, CountedCashAmount, VarianceAmount, PlannedStartLocalTime, PlannedEndLocalTime, PlannedEndOnUtc, GraceMinutesAfterEnd, StartedOnUtc, ClosedOnUtc, ShiftStatus, IsOverdue, OverdueOnUtc, OverdueReason, ApprovedBy, ApprovedOnUtc, Remarks)
    ON target.CashierShiftSessionId = source.CashierShiftSessionId
    WHEN MATCHED THEN UPDATE SET
        HotelId = source.HotelId,
        UserId = source.UserId,
        OutletId = source.OutletId,
        ShiftNumber = source.ShiftNumber,
        OpeningCashAmount = source.OpeningCashAmount,
        ExpectedCashAmount = source.ExpectedCashAmount,
        CountedCashAmount = source.CountedCashAmount,
        VarianceAmount = source.VarianceAmount,
        PlannedStartLocalTime = source.PlannedStartLocalTime,
        PlannedEndLocalTime = source.PlannedEndLocalTime,
        PlannedEndOnUtc = source.PlannedEndOnUtc,
        GraceMinutesAfterEnd = source.GraceMinutesAfterEnd,
        StartedOnUtc = source.StartedOnUtc,
        ClosedOnUtc = source.ClosedOnUtc,
        ShiftStatus = source.ShiftStatus,
        IsOverdue = source.IsOverdue,
        OverdueOnUtc = source.OverdueOnUtc,
        OverdueReason = source.OverdueReason,
        ApprovedBy = source.ApprovedBy,
        ApprovedOnUtc = source.ApprovedOnUtc,
        Remarks = source.Remarks
    WHEN NOT MATCHED THEN INSERT
        (CashierShiftSessionId, HotelId, UserId, OutletId, ShiftNumber, OpeningCashAmount, ExpectedCashAmount, CountedCashAmount, VarianceAmount, PlannedStartLocalTime, PlannedEndLocalTime, PlannedEndOnUtc, GraceMinutesAfterEnd, StartedOnUtc, ClosedOnUtc, ShiftStatus, IsOverdue, OverdueOnUtc, OverdueReason, ApprovedBy, ApprovedOnUtc, Remarks)
    VALUES
        (source.CashierShiftSessionId, source.HotelId, source.UserId, source.OutletId, source.ShiftNumber, source.OpeningCashAmount, source.ExpectedCashAmount, source.CountedCashAmount, source.VarianceAmount, source.PlannedStartLocalTime, source.PlannedEndLocalTime, source.PlannedEndOnUtc, source.GraceMinutesAfterEnd, source.StartedOnUtc, source.ClosedOnUtc, source.ShiftStatus, source.IsOverdue, source.OverdueOnUtc, source.OverdueReason, source.ApprovedBy, source.ApprovedOnUtc, source.Remarks);

    COMMIT TRANSACTION;

    SELECT
        @HotelId AS DemoHotelId,
        @ActorId AS DemoActorUserId,
        @StaffUserId AS DemoCashierUserId,
        @BankAccountId AS DemoBankAccountId,
        @InvoiceRuleId AS DemoInvoicePostingRuleId,
        @QueueFailedId AS DemoRetryQueueItemId;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
