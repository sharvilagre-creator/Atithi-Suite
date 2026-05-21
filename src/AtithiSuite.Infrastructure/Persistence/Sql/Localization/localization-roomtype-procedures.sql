CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_List
    @HotelId UNIQUEIDENTIFIER,
    @LanguageCode NVARCHAR(10) = N'en-IN',
    @Search NVARCHAR(200) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Sort NVARCHAR(100) = NULL,
    @Page INT = 1,
    @PageSize INT = 100
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @Status = NULLIF(LTRIM(RTRIM(@Status)), N'');
    SET @Sort = LOWER(NULLIF(LTRIM(RTRIM(@Sort)), N''));
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 100 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    WITH LocalizedRows AS
    (
        SELECT
            rt.RoomTypeId,
            rt.HotelId,
            rt.RoomTypeCode,
            COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName,
            COALESCE(NULLIF(rtt.Description, N''), rt.Description) AS Description,
            rt.BaseOccupancy,
            rt.MaxOccupancy,
            CAST(rt.MaxAdults AS INT) AS MaxAdults,
            CAST(rt.MaxChildren AS INT) AS MaxChildren,
            COALESCE(rt.BaseRate, rt.BasePrice) AS BaseRate,
            rt.DisplayOrder,
            rt.Status,
            CAST(CASE WHEN rtt.RoomTypeId IS NULL THEN 1 ELSE 0 END AS BIT) AS TranslationFallbackUsed
        FROM dbo.RoomTypes rt
        LEFT JOIN dbo.RoomTypeTranslations rtt
            ON rtt.RoomTypeId = rt.RoomTypeId
           AND rtt.LanguageCode = @LanguageCode
        WHERE rt.HotelId = @HotelId
          AND ISNULL(rt.IsDeleted, 0) = 0
          AND (@Status IS NULL OR rt.Status = @Status)
          AND
          (
              @Search IS NULL
              OR rt.RoomTypeCode LIKE N'%' + @Search + N'%'
              OR rt.RoomTypeName LIKE N'%' + @Search + N'%'
              OR rt.Name LIKE N'%' + @Search + N'%'
              OR rt.Description LIKE N'%' + @Search + N'%'
              OR rtt.RoomTypeName LIKE N'%' + @Search + N'%'
              OR rtt.Description LIKE N'%' + @Search + N'%'
          )
    ),
    NumberedRows AS
    (
        SELECT *, COUNT(1) OVER() AS TotalCount
        FROM LocalizedRows
    )
    SELECT
        RoomTypeId,
        HotelId,
        RoomTypeCode,
        RoomTypeName,
        Description,
        BaseOccupancy,
        MaxOccupancy,
        MaxAdults,
        MaxChildren,
        BaseRate,
        DisplayOrder,
        Status,
        TranslationFallbackUsed,
        TotalCount
    FROM NumberedRows
    ORDER BY
        CASE WHEN @Sort IN (N'roomtypename:desc', N'name:desc') THEN RoomTypeName END DESC,
        CASE WHEN @Sort IN (N'roomtypename:asc', N'name:asc') THEN RoomTypeName END ASC,
        CASE WHEN @Sort IN (N'roomtypecode:desc', N'code:desc') THEN RoomTypeCode END DESC,
        CASE WHEN @Sort IN (N'roomtypecode:asc', N'code:asc') THEN RoomTypeCode END ASC,
        CASE WHEN @Sort = N'displayorder:desc' THEN DisplayOrder END DESC,
        DisplayOrder ASC,
        RoomTypeName ASC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

;WITH SeedTranslations AS
(
    SELECT
        rt.RoomTypeId,
        N'mr-IN' AS LanguageCode,
        CASE
            WHEN UPPER(rt.RoomTypeCode) = N'DLX' OR rt.RoomTypeName = N'Deluxe Room' THEN N'डिलक्स रूम'
            WHEN UPPER(rt.RoomTypeCode) = N'PRM' OR rt.RoomTypeName = N'Premier Room' THEN N'प्रिमियर रूम'
            WHEN UPPER(rt.RoomTypeCode) = N'OVS' OR rt.RoomTypeName = N'Ocean View Suite' THEN N'समुद्र दृश्य सूट'
            WHEN UPPER(rt.RoomTypeCode) = N'PRS' OR rt.RoomTypeName = N'Presidential Suite' THEN N'प्रेसिडेन्शियल सूट'
            WHEN UPPER(rt.RoomTypeCode) = N'STE' OR rt.RoomTypeName = N'Suite Room' THEN N'सूट रूम'
            WHEN UPPER(rt.RoomTypeCode) = N'STD' OR rt.RoomTypeName = N'Standard Room' THEN N'स्टँडर्ड रूम'
        END AS RoomTypeName,
        CASE
            WHEN UPPER(rt.RoomTypeCode) = N'DLX' OR rt.RoomTypeName = N'Deluxe Room' THEN N'आरामदायक आणि प्रशस्त खोली.'
            WHEN UPPER(rt.RoomTypeCode) = N'PRM' OR rt.RoomTypeName = N'Premier Room' THEN N'उत्तम सुविधांसह आरामदायक प्रिमियर खोली.'
            WHEN UPPER(rt.RoomTypeCode) = N'OVS' OR rt.RoomTypeName = N'Ocean View Suite' THEN N'सुंदर दृश्यासह प्रशस्त सूट.'
            WHEN UPPER(rt.RoomTypeCode) = N'PRS' OR rt.RoomTypeName = N'Presidential Suite' THEN N'विशेष सुविधांसह प्रशस्त प्रेसिडेन्शियल सूट.'
            WHEN UPPER(rt.RoomTypeCode) = N'STE' OR rt.RoomTypeName = N'Suite Room' THEN N'बसण्यासाठी स्वतंत्र जागेसह मोठी सूट.'
            WHEN UPPER(rt.RoomTypeCode) = N'STD' OR rt.RoomTypeName = N'Standard Room' THEN N'आवश्यक सुविधांसह स्टँडर्ड खोली.'
        END AS Description
    FROM dbo.RoomTypes rt
    WHERE ISNULL(rt.IsDeleted, 0) = 0
)
MERGE dbo.RoomTypeTranslations AS target
USING
(
    SELECT RoomTypeId, LanguageCode, RoomTypeName, Description
    FROM SeedTranslations
    WHERE RoomTypeName IS NOT NULL
) AS source
ON target.RoomTypeId = source.RoomTypeId
   AND target.LanguageCode = source.LanguageCode
WHEN MATCHED THEN
    UPDATE SET
        RoomTypeName = source.RoomTypeName,
        Description = source.Description,
        ModifiedOnUtc = SYSUTCDATETIME()
WHEN NOT MATCHED THEN
    INSERT (RoomTypeId, LanguageCode, RoomTypeName, Description)
    VALUES (source.RoomTypeId, source.LanguageCode, source.RoomTypeName, source.Description);
GO
