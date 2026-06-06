IF OBJECT_ID(N'dbo.BookingSources', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.BookingSources', N'ModifiedOnUtc') IS NULL
BEGIN
    ALTER TABLE dbo.BookingSources ADD ModifiedOnUtc DATETIME2 NULL;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_Hotels_List
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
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
          OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = h.HotelId)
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

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_Hotels_Exists
    @HotelId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Hotels h
        WHERE h.HotelId = @HotelId
          AND ISNULL(h.IsDeleted, 0) = 0
          AND
          (
              @CanViewAll = 1
              OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = h.HotelId)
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
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_BookingSources_List
    @Search NVARCHAR(100) = NULL,
    @SourceType NVARCHAR(40) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Sort NVARCHAR(50) = NULL,
    @Page INT = 1,
    @Size INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    SET @Page = CASE WHEN ISNULL(@Page, 1) < 1 THEN 1 ELSE @Page END;
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 WHEN @Size > 100 THEN 100 ELSE @Size END;

    DECLARE @Offset INT = (@Page - 1) * @Size;
    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
    BEGIN
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';
    END;

    ;WITH filtered AS
    (
        SELECT
            Id,
            BookingSourceCode,
            BookingSourceName,
            SourceType,
            CommissionApplicable,
            DefaultCommissionType,
            DefaultCommissionValue,
            ExternalSourceCode,
            DisplayOrder,
            Status,
            CreatedOnUtc,
            ModifiedOnUtc,
            IsDeleted
        FROM dbo.BookingSources
        WHERE ISNULL(IsDeleted, 0) = 0
          AND (@SourceType IS NULL OR SourceType = @SourceType)
          AND (@Status IS NULL OR Status = @Status)
          AND
          (
              @SearchPattern IS NULL
              OR LOWER(BookingSourceCode) LIKE @SearchPattern
              OR LOWER(BookingSourceName) LIKE @SearchPattern
          )
    )
    SELECT *
    FROM filtered
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'code', N'bookingsourcecode') THEN BookingSourceCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name', N'bookingsourcename') THEN BookingSourceName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'sourcetype') THEN SourceType END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'sourcetype') THEN DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'status') THEN Status END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'status') THEN DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code', N'bookingsourcecode', N'name', N'bookingsourcename', N'sourcetype', N'status') THEN DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code', N'bookingsourcecode', N'name', N'bookingsourcename', N'sourcetype', N'status') THEN BookingSourceCode END ASC
    OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM dbo.BookingSources
    WHERE ISNULL(IsDeleted, 0) = 0
      AND (@SourceType IS NULL OR SourceType = @SourceType)
      AND (@Status IS NULL OR Status = @Status)
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(BookingSourceCode) LIKE @SearchPattern
          OR LOWER(BookingSourceName) LIKE @SearchPattern
      );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_BookingSources_Get
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Id,
        BookingSourceCode,
        BookingSourceName,
        SourceType,
        CommissionApplicable,
        DefaultCommissionType,
        DefaultCommissionValue,
        ExternalSourceCode,
        DisplayOrder,
        Status,
        CreatedOnUtc,
        ModifiedOnUtc,
        IsDeleted
    FROM dbo.BookingSources
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_BookingSources_CodeExists
    @BookingSourceCode NVARCHAR(50),
    @ExcludeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.BookingSources
        WHERE ISNULL(IsDeleted, 0) = 0
          AND BookingSourceCode = @BookingSourceCode
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_BookingSources_Create
    @Id INT = 0,
    @BookingSourceCode NVARCHAR(50),
    @BookingSourceName NVARCHAR(150),
    @SourceType NVARCHAR(40),
    @CommissionApplicable BIT,
    @DefaultCommissionType NVARCHAR(40) = NULL,
    @DefaultCommissionValue DECIMAL(18, 2) = NULL,
    @ExternalSourceCode NVARCHAR(80) = NULL,
    @DisplayOrder INT,
    @Status NVARCHAR(30),
    @CreatedOnUtc DATETIME2,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.BookingSources
    (
        BookingSourceCode,
        BookingSourceName,
        SourceType,
        CommissionApplicable,
        DefaultCommissionType,
        DefaultCommissionValue,
        ExternalSourceCode,
        DisplayOrder,
        Status,
        CreatedOnUtc,
        ModifiedOnUtc,
        IsDeleted
    )
    VALUES
    (
        @BookingSourceCode,
        @BookingSourceName,
        @SourceType,
        @CommissionApplicable,
        @DefaultCommissionType,
        @DefaultCommissionValue,
        @ExternalSourceCode,
        @DisplayOrder,
        @Status,
        @CreatedOnUtc,
        @ModifiedOnUtc,
        @IsDeleted
    );

    SELECT CONVERT(INT, SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_BookingSources_Update
    @Id INT,
    @BookingSourceCode NVARCHAR(50),
    @BookingSourceName NVARCHAR(150),
    @SourceType NVARCHAR(40),
    @CommissionApplicable BIT,
    @DefaultCommissionType NVARCHAR(40) = NULL,
    @DefaultCommissionValue DECIMAL(18, 2) = NULL,
    @ExternalSourceCode NVARCHAR(80) = NULL,
    @DisplayOrder INT,
    @Status NVARCHAR(30),
    @CreatedOnUtc DATETIME2,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.BookingSources
    SET BookingSourceCode = @BookingSourceCode,
        BookingSourceName = @BookingSourceName,
        SourceType = @SourceType,
        CommissionApplicable = @CommissionApplicable,
        DefaultCommissionType = @DefaultCommissionType,
        DefaultCommissionValue = @DefaultCommissionValue,
        ExternalSourceCode = @ExternalSourceCode,
        DisplayOrder = @DisplayOrder,
        Status = @Status,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = @IsDeleted
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_BookingSources_Delete
    @Id INT,
    @ModifiedOnUtc DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.BookingSources
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_TravelAgents_List
    @HotelId UNIQUEIDENTIFIER,
    @Search NVARCHAR(100) = NULL,
    @AgentType NVARCHAR(40) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Sort NVARCHAR(50) = NULL,
    @Page INT = 1,
    @Size INT = 20,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @Page = CASE WHEN ISNULL(@Page, 1) < 1 THEN 1 ELSE @Page END;
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 WHEN @Size > 100 THEN 100 ELSE @Size END;

    DECLARE @Offset INT = (@Page - 1) * @Size;
    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
    BEGIN
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';
    END;

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    ),
    accessibleHotels AS
    (
        SELECT h.HotelId
        FROM dbo.Hotels h
        WHERE ISNULL(h.IsDeleted, 0) = 0
          AND
          (
              @CanViewAll = 1
              OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = h.HotelId)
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
    ),
    filtered AS
    (
        SELECT
            ta.Id,
            ta.HotelId,
            h.Name AS HotelName,
            ta.AgentCode,
            ta.AgentName,
            ta.AgentType,
            ta.ContactPersonName,
            ta.Email,
            ta.Phone,
            ta.BillingAddress,
            ta.TaxRegistrationNumber,
            ta.CommissionType,
            ta.CommissionValue,
            ta.PaymentTermsDays,
            ta.ExternalAgentCode,
            ta.Status,
            ta.CreatedBy,
            ta.CreatedOnUtc,
            ta.ModifiedBy,
            ta.ModifiedOnUtc,
            ta.IsDeleted,
            ta.Remarks,
            ta.RowVersion
        FROM dbo.TravelAgents ta
        INNER JOIN dbo.Hotels h ON h.HotelId = ta.HotelId
        INNER JOIN accessibleHotels access ON access.HotelId = ta.HotelId
        WHERE ta.HotelId = @HotelId
          AND ISNULL(ta.IsDeleted, 0) = 0
          AND (@AgentType IS NULL OR ta.AgentType = @AgentType)
          AND (@Status IS NULL OR ta.Status = @Status)
          AND
          (
              @SearchPattern IS NULL
              OR LOWER(ta.AgentCode) LIKE @SearchPattern
              OR LOWER(ta.AgentName) LIKE @SearchPattern
          )
    )
    SELECT *
    FROM filtered
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'code', N'agentcode') THEN AgentCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name', N'agentname') THEN AgentName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'agenttype') THEN AgentType END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'agenttype') THEN AgentCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'status') THEN Status END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'status') THEN AgentCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code', N'agentcode', N'name', N'agentname', N'agenttype', N'status') THEN AgentCode END ASC
    OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY;

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    ),
    accessibleHotels AS
    (
        SELECT h.HotelId
        FROM dbo.Hotels h
        WHERE ISNULL(h.IsDeleted, 0) = 0
          AND
          (
              @CanViewAll = 1
              OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = h.HotelId)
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
    )
    SELECT COUNT(1)
    FROM dbo.TravelAgents ta
    INNER JOIN accessibleHotels access ON access.HotelId = ta.HotelId
    WHERE ta.HotelId = @HotelId
      AND ISNULL(ta.IsDeleted, 0) = 0
      AND (@AgentType IS NULL OR ta.AgentType = @AgentType)
      AND (@Status IS NULL OR ta.Status = @Status)
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(ta.AgentCode) LIKE @SearchPattern
          OR LOWER(ta.AgentName) LIKE @SearchPattern
      );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_TravelAgents_Get
    @HotelId UNIQUEIDENTIFIER,
    @Id UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT
        ta.Id,
        ta.HotelId,
        h.Name AS HotelName,
        ta.AgentCode,
        ta.AgentName,
        ta.AgentType,
        ta.ContactPersonName,
        ta.Email,
        ta.Phone,
        ta.BillingAddress,
        ta.TaxRegistrationNumber,
        ta.CommissionType,
        ta.CommissionValue,
        ta.PaymentTermsDays,
        ta.ExternalAgentCode,
        ta.Status,
        ta.CreatedBy,
        ta.CreatedOnUtc,
        ta.ModifiedBy,
        ta.ModifiedOnUtc,
        ta.IsDeleted,
        ta.Remarks,
        ta.RowVersion
    FROM dbo.TravelAgents ta
    INNER JOIN dbo.Hotels h ON h.HotelId = ta.HotelId
    WHERE ta.Id = @Id
      AND ta.HotelId = @HotelId
      AND ISNULL(ta.IsDeleted, 0) = 0
      AND ISNULL(h.IsDeleted, 0) = 0
      AND
      (
          @CanViewAll = 1
          OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = h.HotelId)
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
      );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_TravelAgents_CodeExists
    @HotelId UNIQUEIDENTIFIER,
    @AgentCode NVARCHAR(50),
    @ExcludeId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.TravelAgents
        WHERE HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0
          AND AgentCode = @AgentCode
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_TravelAgents_Create
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @AgentCode NVARCHAR(50),
    @AgentName NVARCHAR(150),
    @AgentType NVARCHAR(40),
    @ContactPersonName NVARCHAR(150) = NULL,
    @Email NVARCHAR(255) = NULL,
    @Phone NVARCHAR(50) = NULL,
    @BillingAddress NVARCHAR(500) = NULL,
    @TaxRegistrationNumber NVARCHAR(80) = NULL,
    @CommissionType NVARCHAR(40) = NULL,
    @CommissionValue DECIMAL(18, 2) = NULL,
    @PaymentTermsDays INT = NULL,
    @ExternalAgentCode NVARCHAR(80) = NULL,
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0,
    @Remarks NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.TravelAgents
    (
        Id,
        HotelId,
        AgentCode,
        AgentName,
        AgentType,
        ContactPersonName,
        Email,
        Phone,
        BillingAddress,
        TaxRegistrationNumber,
        CommissionType,
        CommissionValue,
        PaymentTermsDays,
        ExternalAgentCode,
        Status,
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        Remarks
    )
    VALUES
    (
        @Id,
        @HotelId,
        @AgentCode,
        @AgentName,
        @AgentType,
        @ContactPersonName,
        @Email,
        @Phone,
        @BillingAddress,
        @TaxRegistrationNumber,
        @CommissionType,
        @CommissionValue,
        @PaymentTermsDays,
        @ExternalAgentCode,
        @Status,
        @CreatedBy,
        @CreatedOnUtc,
        @ModifiedBy,
        @ModifiedOnUtc,
        @IsDeleted,
        @Remarks
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_TravelAgents_Update
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @AgentCode NVARCHAR(50),
    @AgentName NVARCHAR(150),
    @AgentType NVARCHAR(40),
    @ContactPersonName NVARCHAR(150) = NULL,
    @Email NVARCHAR(255) = NULL,
    @Phone NVARCHAR(50) = NULL,
    @BillingAddress NVARCHAR(500) = NULL,
    @TaxRegistrationNumber NVARCHAR(80) = NULL,
    @CommissionType NVARCHAR(40) = NULL,
    @CommissionValue DECIMAL(18, 2) = NULL,
    @PaymentTermsDays INT = NULL,
    @ExternalAgentCode NVARCHAR(80) = NULL,
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0,
    @Remarks NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.TravelAgents
    SET AgentCode = @AgentCode,
        AgentName = @AgentName,
        AgentType = @AgentType,
        ContactPersonName = @ContactPersonName,
        Email = @Email,
        Phone = @Phone,
        BillingAddress = @BillingAddress,
        TaxRegistrationNumber = @TaxRegistrationNumber,
        CommissionType = @CommissionType,
        CommissionValue = @CommissionValue,
        PaymentTermsDays = @PaymentTermsDays,
        ExternalAgentCode = @ExternalAgentCode,
        Status = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = @IsDeleted,
        Remarks = @Remarks
    WHERE Id = @Id
      AND HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SourceChannels_TravelAgents_Delete
    @HotelId UNIQUEIDENTIFIER,
    @Id UNIQUEIDENTIFIER,
    @ModifiedOnUtc DATETIME2,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    UPDATE ta
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedOnUtc = @ModifiedOnUtc
    FROM dbo.TravelAgents ta
    INNER JOIN dbo.Hotels h ON h.HotelId = ta.HotelId
    WHERE ta.Id = @Id
      AND ta.HotelId = @HotelId
      AND ISNULL(ta.IsDeleted, 0) = 0
      AND ISNULL(h.IsDeleted, 0) = 0
      AND
      (
          @CanViewAll = 1
          OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = h.HotelId)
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
      );

    SELECT @@ROWCOUNT;
END;
GO
