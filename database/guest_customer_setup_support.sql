SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.CorporateCustomers', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.CorporateCustomers', N'Remarks') IS NULL
        ALTER TABLE dbo.CorporateCustomers ADD Remarks NVARCHAR(1000) NULL;
END;
