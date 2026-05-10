/*
    Billing & Promotions master support.
    Run after hotel_booking_master_tables.sql on existing databases.
*/

IF OBJECT_ID(N'dbo.PaymentMethods', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.PaymentMethods', N'RequiresReferenceNumber') IS NULL
        ALTER TABLE dbo.PaymentMethods ADD RequiresReferenceNumber BIT NOT NULL CONSTRAINT DF_PaymentMethods_RequiresReferenceNumber DEFAULT 0;

    IF COL_LENGTH(N'dbo.PaymentMethods', N'IsOnline') IS NULL
        ALTER TABLE dbo.PaymentMethods ADD IsOnline BIT NOT NULL CONSTRAINT DF_PaymentMethods_IsOnline DEFAULT 0;

    IF COL_LENGTH(N'dbo.PaymentMethods', N'DisplayOrder') IS NULL
        ALTER TABLE dbo.PaymentMethods ADD DisplayOrder INT NOT NULL CONSTRAINT DF_PaymentMethods_DisplayOrder DEFAULT 0;

    IF COL_LENGTH(N'dbo.PaymentMethods', N'Status') IS NULL
        ALTER TABLE dbo.PaymentMethods ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PaymentMethods_Status DEFAULT 'Active';

    IF COL_LENGTH(N'dbo.PaymentMethods', N'CreatedOnUtc') IS NULL
        ALTER TABLE dbo.PaymentMethods ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PaymentMethods_CreatedOnUtc DEFAULT SYSUTCDATETIME();

    IF COL_LENGTH(N'dbo.PaymentMethods', N'IsDeleted') IS NULL
        ALTER TABLE dbo.PaymentMethods ADD IsDeleted BIT NOT NULL CONSTRAINT DF_PaymentMethods_IsDeleted DEFAULT 0;

    EXEC sp_executesql N'
        UPDATE dbo.PaymentMethods
        SET RequiresReferenceNumber = ISNULL(RequiresReferenceNumber, 0),
            IsOnline = ISNULL(IsOnline, 0),
            DisplayOrder = ISNULL(DisplayOrder, 0),
            Status = COALESCE(NULLIF(LTRIM(RTRIM(Status)), N''''), N''Active''),
            CreatedOnUtc = ISNULL(CreatedOnUtc, SYSUTCDATETIME()),
            IsDeleted = ISNULL(IsDeleted, 0);';
END;
GO

IF OBJECT_ID(N'dbo.PromoCodeBookingSources', N'U') IS NOT NULL
    DROP TABLE dbo.PromoCodeBookingSources;
GO

IF OBJECT_ID(N'dbo.PromoCodes', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.PromoCodes', N'UsedCount') IS NULL
        ALTER TABLE dbo.PromoCodes ADD UsedCount INT NOT NULL CONSTRAINT DF_PromoCodes_UsedCount DEFAULT 0;

    IF COL_LENGTH(N'dbo.PromoCodes', N'IsPublic') IS NULL
        ALTER TABLE dbo.PromoCodes ADD IsPublic BIT NOT NULL CONSTRAINT DF_PromoCodes_IsPublic DEFAULT 1;

    IF COL_LENGTH(N'dbo.PromoCodes', N'Status') IS NULL
        ALTER TABLE dbo.PromoCodes ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PromoCodes_Status DEFAULT 'Active';

    IF COL_LENGTH(N'dbo.PromoCodes', N'CreatedOnUtc') IS NULL
        ALTER TABLE dbo.PromoCodes ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PromoCodes_CreatedOnUtc DEFAULT SYSUTCDATETIME();

    IF COL_LENGTH(N'dbo.PromoCodes', N'IsDeleted') IS NULL
        ALTER TABLE dbo.PromoCodes ADD IsDeleted BIT NOT NULL CONSTRAINT DF_PromoCodes_IsDeleted DEFAULT 0;

    EXEC sp_executesql N'
        UPDATE dbo.PromoCodes
        SET DiscountType = CASE
                WHEN LTRIM(RTRIM(ISNULL(DiscountType, N''''))) IN (N''Percentage'', N''FixedAmount'', N''FreeNight'', N''PackageDiscount'')
                    THEN LTRIM(RTRIM(DiscountType))
                ELSE N''Percentage''
            END,
            DiscountValue = ISNULL(DiscountValue, 0),
            ValidFrom = ISNULL(ValidFrom, SYSUTCDATETIME()),
            ValidTo = CASE
                WHEN ValidTo IS NULL OR ValidTo < ISNULL(ValidFrom, SYSUTCDATETIME())
                    THEN ISNULL(ValidFrom, SYSUTCDATETIME())
                ELSE ValidTo
            END,
            UsedCount = ISNULL(UsedCount, 0),
            IsPublic = ISNULL(IsPublic, 1),
            Status = COALESCE(NULLIF(LTRIM(RTRIM(Status)), N''''), N''Active''),
            CreatedOnUtc = ISNULL(CreatedOnUtc, SYSUTCDATETIME()),
            IsDeleted = ISNULL(IsDeleted, 0);';

    DECLARE @promoDiscountCheckName sysname;
    SELECT @promoDiscountCheckName = cc.name
    FROM sys.check_constraints cc
    WHERE cc.parent_object_id = OBJECT_ID(N'dbo.PromoCodes')
      AND cc.name = N'CK_PromoCodes_DiscountType';

    IF @promoDiscountCheckName IS NOT NULL
        ALTER TABLE dbo.PromoCodes DROP CONSTRAINT CK_PromoCodes_DiscountType;

    ALTER TABLE dbo.PromoCodes WITH CHECK ADD CONSTRAINT CK_PromoCodes_DiscountType
        CHECK (DiscountType IN ('Percentage','FixedAmount','FreeNight','PackageDiscount'));
END;
GO
