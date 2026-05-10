SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.BookingSources', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.BookingSources', N'DefaultCommissionType') IS NULL
        ALTER TABLE dbo.BookingSources ADD DefaultCommissionType NVARCHAR(20) NULL;

    IF COL_LENGTH(N'dbo.BookingSources', N'DefaultCommissionValue') IS NULL
        ALTER TABLE dbo.BookingSources ADD DefaultCommissionValue DECIMAL(18,2) NULL;

    IF COL_LENGTH(N'dbo.BookingSources', N'ExternalSourceCode') IS NULL
        ALTER TABLE dbo.BookingSources ADD ExternalSourceCode NVARCHAR(100) NULL;

    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingSources_SourceType' AND parent_object_id = OBJECT_ID(N'dbo.BookingSources'))
        ALTER TABLE dbo.BookingSources DROP CONSTRAINT CK_BookingSources_SourceType;

    ALTER TABLE dbo.BookingSources WITH CHECK ADD CONSTRAINT CK_BookingSources_SourceType
        CHECK (SourceType IN ('Direct','OTA','Agent','Corporate','Internal','Mobile','Website'));

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingSources_DefaultCommissionType' AND parent_object_id = OBJECT_ID(N'dbo.BookingSources'))
        ALTER TABLE dbo.BookingSources WITH CHECK ADD CONSTRAINT CK_BookingSources_DefaultCommissionType
            CHECK (DefaultCommissionType IS NULL OR DefaultCommissionType IN ('None','Percentage','FixedAmount','PerBooking','PerNight'));

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingSources_DefaultCommissionValue' AND parent_object_id = OBJECT_ID(N'dbo.BookingSources'))
        ALTER TABLE dbo.BookingSources WITH CHECK ADD CONSTRAINT CK_BookingSources_DefaultCommissionValue
            CHECK (DefaultCommissionValue IS NULL OR DefaultCommissionValue >= 0);

    EXEC sp_executesql N'
        MERGE dbo.BookingSources WITH (HOLDLOCK) AS target
        USING (VALUES
            (N''WEBSITE'', N''Website'', N''Website'', CONVERT(BIT, 0), N''None'', CONVERT(DECIMAL(18,2), 0.00), N''WEB'', 1, N''Active''),
            (N''MOBILE_APP'', N''Mobile App'', N''Mobile'', CONVERT(BIT, 0), N''None'', CONVERT(DECIMAL(18,2), 0.00), N''MOBILE'', 2, N''Active''),
            (N''FRONT_DESK'', N''Front Desk'', N''Direct'', CONVERT(BIT, 0), N''None'', CONVERT(DECIMAL(18,2), 0.00), N''FD'', 3, N''Active''),
            (N''PHONE'', N''Phone Booking'', N''Direct'', CONVERT(BIT, 0), N''None'', CONVERT(DECIMAL(18,2), 0.00), N''PHONE'', 4, N''Active''),
            (N''WALK_IN'', N''Walk-in'', N''Direct'', CONVERT(BIT, 0), N''None'', CONVERT(DECIMAL(18,2), 0.00), N''WALKIN'', 5, N''Active''),
            (N''OTA'', N''OTA'', N''OTA'', CONVERT(BIT, 1), N''Percentage'', CONVERT(DECIMAL(18,2), 15.00), N''OTA'', 6, N''Active''),
            (N''TRAVEL_AGENT'', N''Travel Agent'', N''Agent'', CONVERT(BIT, 1), N''Percentage'', CONVERT(DECIMAL(18,2), 10.00), N''AGENT'', 7, N''Active''),
            (N''CORPORATE'', N''Corporate'', N''Corporate'', CONVERT(BIT, 0), N''None'', CONVERT(DECIMAL(18,2), 0.00), N''CORP'', 8, N''Active'')
        ) AS source
            (BookingSourceCode, BookingSourceName, SourceType, CommissionApplicable, DefaultCommissionType,
             DefaultCommissionValue, ExternalSourceCode, DisplayOrder, Status)
        ON target.BookingSourceCode = source.BookingSourceCode
           AND target.IsDeleted = 0
        WHEN MATCHED THEN
            UPDATE SET
                BookingSourceName = source.BookingSourceName,
                SourceType = source.SourceType,
                CommissionApplicable = source.CommissionApplicable,
                DefaultCommissionType = source.DefaultCommissionType,
                DefaultCommissionValue = source.DefaultCommissionValue,
                ExternalSourceCode = source.ExternalSourceCode,
                DisplayOrder = source.DisplayOrder,
                Status = source.Status,
                IsDeleted = 0
        WHEN NOT MATCHED THEN
            INSERT
                (BookingSourceCode, BookingSourceName, SourceType, CommissionApplicable, DefaultCommissionType,
                 DefaultCommissionValue, ExternalSourceCode, DisplayOrder, Status)
            VALUES
                (source.BookingSourceCode, source.BookingSourceName, source.SourceType, source.CommissionApplicable,
                 source.DefaultCommissionType, source.DefaultCommissionValue, source.ExternalSourceCode,
                 source.DisplayOrder, source.Status);';
END;

IF OBJECT_ID(N'dbo.TravelAgents', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.TravelAgents', N'Remarks') IS NULL
        ALTER TABLE dbo.TravelAgents ADD Remarks NVARCHAR(1000) NULL;

    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TravelAgents_AgentType' AND parent_object_id = OBJECT_ID(N'dbo.TravelAgents'))
        ALTER TABLE dbo.TravelAgents DROP CONSTRAINT CK_TravelAgents_AgentType;

    ALTER TABLE dbo.TravelAgents WITH CHECK ADD CONSTRAINT CK_TravelAgents_AgentType
        CHECK (AgentType IN ('TravelAgent','OTA','CorporateAgent','LocalAgent','ChannelManager'));

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TravelAgents_CommissionType' AND parent_object_id = OBJECT_ID(N'dbo.TravelAgents'))
        ALTER TABLE dbo.TravelAgents WITH CHECK ADD CONSTRAINT CK_TravelAgents_CommissionType
            CHECK (CommissionType IS NULL OR CommissionType IN ('None','Percentage','FixedAmount','PerBooking','PerNight'));

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TravelAgents_CommissionValue' AND parent_object_id = OBJECT_ID(N'dbo.TravelAgents'))
        ALTER TABLE dbo.TravelAgents WITH CHECK ADD CONSTRAINT CK_TravelAgents_CommissionValue
            CHECK (CommissionValue IS NULL OR CommissionValue >= 0);

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TravelAgents_PaymentTermsDays' AND parent_object_id = OBJECT_ID(N'dbo.TravelAgents'))
        ALTER TABLE dbo.TravelAgents WITH CHECK ADD CONSTRAINT CK_TravelAgents_PaymentTermsDays
            CHECK (PaymentTermsDays IS NULL OR PaymentTermsDays >= 0);
END;
