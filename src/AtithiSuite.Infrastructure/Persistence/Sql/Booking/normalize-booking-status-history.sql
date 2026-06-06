IF OBJECT_ID(N'dbo.BookingStatusHistories', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.BookingStatusHistories', 'FromStatus') IS NULL
        ALTER TABLE dbo.BookingStatusHistories ADD FromStatus NVARCHAR(30) NULL;

    IF COL_LENGTH('dbo.BookingStatusHistories', 'ToStatus') IS NULL
        ALTER TABLE dbo.BookingStatusHistories ADD ToStatus NVARCHAR(30) NULL;

    IF COL_LENGTH('dbo.BookingStatusHistories', 'OldStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingStatusHistories SET FromStatus = COALESCE(FromStatus, OldStatus) WHERE FromStatus IS NULL;');

    IF COL_LENGTH('dbo.BookingStatusHistories', 'NewStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingStatusHistories SET ToStatus = COALESCE(ToStatus, NewStatus) WHERE ToStatus IS NULL;');

    EXEC(N'UPDATE dbo.BookingStatusHistories SET ToStatus = COALESCE(ToStatus, N''Unknown'') WHERE ToStatus IS NULL;');

    ALTER TABLE dbo.BookingStatusHistories ALTER COLUMN FromStatus NVARCHAR(30) NULL;
    ALTER TABLE dbo.BookingStatusHistories ALTER COLUMN ToStatus NVARCHAR(30) NOT NULL;

    IF COL_LENGTH('dbo.BookingStatusHistories', 'OldStatus') IS NOT NULL
        ALTER TABLE dbo.BookingStatusHistories DROP COLUMN OldStatus;

    IF COL_LENGTH('dbo.BookingStatusHistories', 'NewStatus') IS NOT NULL
        ALTER TABLE dbo.BookingStatusHistories DROP COLUMN NewStatus;
END
GO
