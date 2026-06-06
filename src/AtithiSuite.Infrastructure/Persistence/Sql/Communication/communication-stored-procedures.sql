CREATE OR ALTER PROCEDURE dbo.sp_Communication_Hotels_List
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        h.HotelId,
        h.OwnerId,
        h.HotelCode,
        h.Name,
        h.LegalName,
        h.PropertyTypeId,
        h.Description,
        h.StarRating,
        h.EstablishedYear,
        h.DefaultCurrencyCode,
        h.TimeZoneId,
        h.DefaultLanguageCode,
        h.Status,
        h.IsDefaultHotel,
        h.DisplayOrder,
        h.Remarks,
        h.IsActive,
        h.CreatedAt,
        h.CreatedBy,
        h.ModifiedBy,
        h.ModifiedOnUtc,
        h.IsDeleted,
        h.DeletedBy,
        h.DeletedOnUtc,
        h.RowVersion
    FROM dbo.Hotels h
    WHERE ISNULL(h.IsDeleted, 0) = 0
      AND
      (
          @CanViewAll = 1
          OR
          (
              @CurrentUserId IS NOT NULL
              AND
              (
                  h.OwnerId = @CurrentUserId
                  OR EXISTS
                  (
                      SELECT 1
                      FROM dbo.HotelStaffAssignments assignment
                      WHERE assignment.HotelId = h.HotelId
                        AND assignment.UserId = @CurrentUserId
                        AND assignment.CanAccessHotel = 1
                        AND assignment.Status = N'Active'
                  )
              )
          )
      )
    ORDER BY h.Name;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Communication_Hotels_Exists
    @HotelId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Hotels
        WHERE HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0
    )
    THEN 1 ELSE 0 END);
END;
GO
