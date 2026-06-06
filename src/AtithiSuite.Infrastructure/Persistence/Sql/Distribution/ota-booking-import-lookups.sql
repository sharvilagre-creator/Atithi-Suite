CREATE OR ALTER PROCEDURE dbo.sp_Distribution_OtaBookingImport_BookingSourceResolve
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) Id
    FROM dbo.BookingSources
    WHERE ISNULL(IsDeleted, 0) = 0
      AND Status = N'Active'
    ORDER BY
        CASE
            WHEN UPPER(BookingSourceCode) = N'OTA' THEN 0
            WHEN UPPER(BookingSourceCode) = N'OTA_BOOKING' THEN 1
            WHEN UPPER(SourceType) = N'OTA' THEN 2
            ELSE 3
        END,
        Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Distribution_OtaBookingImport_CustomerTypeResolve
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) Id
    FROM dbo.CustomerTypes
    WHERE ISNULL(IsDeleted, 0) = 0
      AND Status = N'Active'
    ORDER BY
        CASE
            WHEN UPPER(CustomerTypeCode) = N'OTA' THEN 0
            WHEN UPPER(CustomerTypeCode) = N'INDIVIDUAL' THEN 1
            WHEN UPPER(CustomerTypeCode) = N'RETAIL' THEN 2
            ELSE 3
        END,
        Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Distribution_OtaBookingImport_GuestTypeResolve
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) Id
    FROM dbo.GuestTypes
    WHERE ISNULL(IsDeleted, 0) = 0
      AND Status = N'Active'
    ORDER BY
        CASE
            WHEN UPPER(GuestTypeCode) = N'ADULT' THEN 0
            WHEN UPPER(GuestTypeCode) = N'PRIMARY_ADULT' THEN 1
            ELSE 2
        END,
        Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Distribution_OtaBookingImport_TravelAgentResolve
    @HotelId UNIQUEIDENTIFIER,
    @ChannelCode NVARCHAR(100) = NULL,
    @ChannelName NVARCHAR(150) = NULL,
    @ExternalHotelCode NVARCHAR(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @NormalizedChannelCode NVARCHAR(150) = UPPER(COALESCE(@ChannelCode, N''));
    DECLARE @NormalizedChannelName NVARCHAR(150) = UPPER(COALESCE(@ChannelName, N''));
    DECLARE @NormalizedExternalHotelCode NVARCHAR(150) = UPPER(COALESCE(@ExternalHotelCode, N''));

    ;WITH agents AS
    (
        SELECT
            Id,
            ROW_NUMBER() OVER (ORDER BY Id) AS StableOrder,
            CASE
                WHEN UPPER(REPLACE(REPLACE(REPLACE(COALESCE(AgentCode, N''), N' ', N''), N'-', N''), N'_', N'')) = @NormalizedChannelCode THEN 0
                WHEN UPPER(REPLACE(REPLACE(REPLACE(COALESCE(ExternalAgentCode, N''), N' ', N''), N'-', N''), N'_', N'')) = @NormalizedChannelCode THEN 1
                WHEN UPPER(REPLACE(REPLACE(REPLACE(COALESCE(AgentName, N''), N' ', N''), N'-', N''), N'_', N'')) = @NormalizedChannelName THEN 2
                WHEN @NormalizedExternalHotelCode <> N''
                 AND UPPER(REPLACE(REPLACE(REPLACE(COALESCE(ExternalAgentCode, N''), N' ', N''), N'-', N''), N'_', N'')) = @NormalizedExternalHotelCode THEN 3
                ELSE 10
            END AS MatchRank,
            COUNT(1) OVER () AS AgentCount
        FROM dbo.TravelAgents
        WHERE HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0
          AND Status = N'Active'
          AND AgentType = N'OTA'
    )
    SELECT TOP (1) Id
    FROM agents
    WHERE MatchRank < 10 OR AgentCount = 1
    ORDER BY MatchRank, StableOrder;
END;
GO
