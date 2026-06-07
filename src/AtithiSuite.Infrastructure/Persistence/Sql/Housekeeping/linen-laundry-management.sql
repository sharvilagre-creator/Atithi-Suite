SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
SET ANSI_PADDING ON
GO
SET ANSI_WARNINGS ON
GO
SET ARITHABORT ON
GO
SET CONCAT_NULL_YIELDS_NULL ON
GO
SET NUMERIC_ROUNDABORT OFF
GO

/*
    Linen & Laundry Management schema and permission seed.

    This script is additive and idempotent. It creates the hotel-owned linen
    stock tables, stock posting type/procedure, linen permissions, role grants,
    and hotel number sequence defaults used by the Housekeeping -> Linen &
    Laundry Management module.
*/

IF OBJECT_ID(N'dbo.LinenItemCategories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenItemCategories
    (
        LinenItemCategoryId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenItemCategories_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        CategoryCode NVARCHAR(30) NOT NULL,
        CategoryName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_LinenItemCategories_Status DEFAULT N'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LinenItemCategories_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LinenItemCategories PRIMARY KEY CLUSTERED (LinenItemCategoryId),
        CONSTRAINT FK_LinenItemCategories_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_LinenItemCategories_Status CHECK (Status IN (N'Active', N'Inactive'))
    );
END
GO

IF OBJECT_ID(N'dbo.LinenItemCategories', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LinenItemCategories_Hotel_Code' AND object_id = OBJECT_ID(N'dbo.LinenItemCategories'))
    CREATE UNIQUE INDEX UX_LinenItemCategories_Hotel_Code ON dbo.LinenItemCategories (HotelId, CategoryCode);
GO

IF OBJECT_ID(N'dbo.LinenItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenItems
    (
        LinenItemId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenItems_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LinenItemCategoryId UNIQUEIDENTIFIER NOT NULL,
        ItemCode NVARCHAR(40) NOT NULL,
        ItemName NVARCHAR(200) NOT NULL,
        UnitOfMeasure NVARCHAR(30) NOT NULL CONSTRAINT DF_LinenItems_Uom DEFAULT N'Piece',
        StandardIssueQty DECIMAL(18,3) NULL,
        ReplacementCost DECIMAL(18,2) NOT NULL CONSTRAINT DF_LinenItems_ReplacementCost DEFAULT 0,
        ExpectedLifeCycles INT NULL,
        Reusable BIT NOT NULL CONSTRAINT DF_LinenItems_Reusable DEFAULT 1,
        TrackSerialNumber BIT NOT NULL CONSTRAINT DF_LinenItems_TrackSerialNumber DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_LinenItems_Status DEFAULT N'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LinenItems_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LinenItems PRIMARY KEY CLUSTERED (LinenItemId),
        CONSTRAINT FK_LinenItems_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenItems_Categories FOREIGN KEY (LinenItemCategoryId) REFERENCES dbo.LinenItemCategories (LinenItemCategoryId),
        CONSTRAINT CK_LinenItems_Status CHECK (Status IN (N'Active', N'Inactive')),
        CONSTRAINT CK_LinenItems_Quantities CHECK ((StandardIssueQty IS NULL OR StandardIssueQty >= 0) AND ReplacementCost >= 0 AND (ExpectedLifeCycles IS NULL OR ExpectedLifeCycles >= 0))
    );
END
GO

IF OBJECT_ID(N'dbo.LinenItems', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LinenItems_Hotel_Code' AND object_id = OBJECT_ID(N'dbo.LinenItems'))
    CREATE UNIQUE INDEX UX_LinenItems_Hotel_Code ON dbo.LinenItems (HotelId, ItemCode);
GO
IF OBJECT_ID(N'dbo.LinenItems', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LinenItems_Hotel_Category_Status' AND object_id = OBJECT_ID(N'dbo.LinenItems'))
    CREATE INDEX IX_LinenItems_Hotel_Category_Status ON dbo.LinenItems (HotelId, LinenItemCategoryId, Status);
GO

IF OBJECT_ID(N'dbo.LinenLocations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenLocations
    (
        LinenLocationId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenLocations_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LocationCode NVARCHAR(40) NOT NULL,
        LocationName NVARCHAR(200) NOT NULL,
        LocationType NVARCHAR(30) NOT NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        FloorId INT NULL,
        VendorId UNIQUEIDENTIFIER NULL,
        IsStockHolding BIT NOT NULL CONSTRAINT DF_LinenLocations_IsStockHolding DEFAULT 1,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_LinenLocations_Status DEFAULT N'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LinenLocations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LinenLocations PRIMARY KEY CLUSTERED (LinenLocationId),
        CONSTRAINT FK_LinenLocations_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenLocations_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT CK_LinenLocations_Status CHECK (Status IN (N'Active', N'Inactive')),
        CONSTRAINT CK_LinenLocations_Type CHECK (LocationType IN (N'MainStore', N'FloorPantry', N'Room', N'DirtyCollection', N'InternalLaundry', N'ExternalLaundry', N'Vendor', N'DamagedStore', N'LostWriteOff'))
    );
END
GO

IF OBJECT_ID(N'dbo.LinenLocations', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LinenLocations_Hotel_Code' AND object_id = OBJECT_ID(N'dbo.LinenLocations'))
    CREATE UNIQUE INDEX UX_LinenLocations_Hotel_Code ON dbo.LinenLocations (HotelId, LocationCode);
GO
IF OBJECT_ID(N'dbo.LinenLocations', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LinenLocations_Hotel_Type_Status' AND object_id = OBJECT_ID(N'dbo.LinenLocations'))
    CREATE INDEX IX_LinenLocations_Hotel_Type_Status ON dbo.LinenLocations (HotelId, LocationType, Status, IsStockHolding);
GO

IF OBJECT_ID(N'dbo.LinenParLevels', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenParLevels
    (
        LinenParLevelId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenParLevels_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LinenLocationId UNIQUEIDENTIFIER NOT NULL,
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        MinimumStockQty DECIMAL(18,3) NOT NULL CONSTRAINT DF_LinenParLevels_Minimum DEFAULT 0,
        MaximumStockQty DECIMAL(18,3) NULL,
        ReorderQty DECIMAL(18,3) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_LinenParLevels_Status DEFAULT N'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LinenParLevels_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LinenParLevels PRIMARY KEY CLUSTERED (LinenParLevelId),
        CONSTRAINT FK_LinenParLevels_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenParLevels_Locations FOREIGN KEY (LinenLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_LinenParLevels_Items FOREIGN KEY (LinenItemId) REFERENCES dbo.LinenItems (LinenItemId),
        CONSTRAINT CK_LinenParLevels_Status CHECK (Status IN (N'Active', N'Inactive')),
        CONSTRAINT CK_LinenParLevels_Quantities CHECK (MinimumStockQty >= 0 AND (MaximumStockQty IS NULL OR MaximumStockQty >= MinimumStockQty) AND (ReorderQty IS NULL OR ReorderQty >= 0))
    );
END
GO

IF OBJECT_ID(N'dbo.LinenParLevels', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LinenParLevels_Key' AND object_id = OBJECT_ID(N'dbo.LinenParLevels'))
    CREATE UNIQUE INDEX UX_LinenParLevels_Key ON dbo.LinenParLevels (HotelId, LinenLocationId, LinenItemId);
GO

IF OBJECT_ID(N'dbo.LinenStockBalances', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenStockBalances
    (
        LinenStockBalanceId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenStockBalances_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        LinenLocationId UNIQUEIDENTIFIER NOT NULL,
        ConditionStatus NVARCHAR(30) NOT NULL,
        QuantityOnHand DECIMAL(18,3) NOT NULL CONSTRAINT DF_LinenStockBalances_Quantity DEFAULT 0,
        LastMovementOnUtc DATETIME2(7) NULL,
        LastTransactionLineId UNIQUEIDENTIFIER NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LinenStockBalances PRIMARY KEY CLUSTERED (LinenStockBalanceId),
        CONSTRAINT FK_LinenStockBalances_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenStockBalances_Items FOREIGN KEY (LinenItemId) REFERENCES dbo.LinenItems (LinenItemId),
        CONSTRAINT FK_LinenStockBalances_Locations FOREIGN KEY (LinenLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT CK_LinenStockBalances_Condition CHECK (ConditionStatus IN (N'Clean', N'Dirty', N'InLaundry', N'Damaged', N'Lost', N'Discarded', N'UnderRepair')),
        CONSTRAINT CK_LinenStockBalances_Quantity CHECK (QuantityOnHand >= 0)
    );
END
GO

IF OBJECT_ID(N'dbo.LinenStockBalances', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LinenStockBalances_Key' AND object_id = OBJECT_ID(N'dbo.LinenStockBalances'))
    CREATE UNIQUE INDEX UX_LinenStockBalances_Key ON dbo.LinenStockBalances (HotelId, LinenItemId, LinenLocationId, ConditionStatus);
GO
IF OBJECT_ID(N'dbo.LinenStockBalances', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LinenStockBalances_Hotel_Condition' AND object_id = OBJECT_ID(N'dbo.LinenStockBalances'))
    CREATE INDEX IX_LinenStockBalances_Hotel_Condition ON dbo.LinenStockBalances (HotelId, ConditionStatus, LinenItemId);
GO

IF OBJECT_ID(N'dbo.LinenStockTransactionHeaders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenStockTransactionHeaders
    (
        LinenStockTransactionHeaderId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenStockTransactionHeaders_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        TransactionNumber NVARCHAR(50) NOT NULL,
        TransactionType NVARCHAR(30) NOT NULL,
        SourceDocumentType NVARCHAR(50) NOT NULL,
        SourceDocumentId UNIQUEIDENTIFIER NOT NULL,
        SourceDocumentNumber NVARCHAR(50) NOT NULL,
        BusinessDate DATE NOT NULL,
        PostedBy UNIQUEIDENTIFIER NOT NULL,
        PostedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LinenStockTransactionHeaders_PostedOn DEFAULT SYSUTCDATETIME(),
        Remarks NVARCHAR(1000) NULL,
        ReversalOfTransactionId UNIQUEIDENTIFIER NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_LinenStockTransactionHeaders_Status DEFAULT N'Posted',
        CONSTRAINT PK_LinenStockTransactionHeaders PRIMARY KEY CLUSTERED (LinenStockTransactionHeaderId),
        CONSTRAINT FK_LinenStockTransactionHeaders_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenStockTransactionHeaders_PostedBy FOREIGN KEY (PostedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_LinenStockTransactionHeaders_Reversal FOREIGN KEY (ReversalOfTransactionId) REFERENCES dbo.LinenStockTransactionHeaders (LinenStockTransactionHeaderId),
        CONSTRAINT CK_LinenStockTransactionHeaders_Status CHECK (Status IN (N'Posted', N'Reversed')),
        CONSTRAINT CK_LinenStockTransactionHeaders_Type CHECK (TransactionType IN (N'OpeningStock', N'DirtyCollection', N'LaundryOutward', N'LaundryInward', N'LinenIssue', N'LinenReturn', N'DamageMark', N'LostMark', N'StockAdjustment', N'WriteOff', N'VendorRecovery'))
    );
END
GO

IF OBJECT_ID(N'dbo.LinenStockTransactionHeaders', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LinenStockTransactions_Hotel_Number' AND object_id = OBJECT_ID(N'dbo.LinenStockTransactionHeaders'))
    CREATE UNIQUE INDEX UX_LinenStockTransactions_Hotel_Number ON dbo.LinenStockTransactionHeaders (HotelId, TransactionNumber);
GO
IF OBJECT_ID(N'dbo.LinenStockTransactionHeaders', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LinenStockTransactions_Source' AND object_id = OBJECT_ID(N'dbo.LinenStockTransactionHeaders'))
    CREATE INDEX IX_LinenStockTransactions_Source ON dbo.LinenStockTransactionHeaders (SourceDocumentType, SourceDocumentId);
GO

IF OBJECT_ID(N'dbo.LinenStockTransactionLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenStockTransactionLines
    (
        LinenStockTransactionLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenStockTransactionLines_Id DEFAULT NEWSEQUENTIALID(),
        LinenStockTransactionHeaderId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        FromLocationId UNIQUEIDENTIFIER NULL,
        ToLocationId UNIQUEIDENTIFIER NULL,
        FromConditionStatus NVARCHAR(30) NULL,
        ToConditionStatus NVARCHAR(30) NULL,
        Quantity DECIMAL(18,3) NOT NULL,
        UnitCost DECIMAL(18,2) NULL,
        Amount DECIMAL(18,2) NULL,
        SourceLineId UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LinenStockTransactionLines_CreatedOn DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_LinenStockTransactionLines PRIMARY KEY CLUSTERED (LinenStockTransactionLineId),
        CONSTRAINT FK_LinenStockTransactionLines_Header FOREIGN KEY (LinenStockTransactionHeaderId) REFERENCES dbo.LinenStockTransactionHeaders (LinenStockTransactionHeaderId),
        CONSTRAINT FK_LinenStockTransactionLines_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenStockTransactionLines_Items FOREIGN KEY (LinenItemId) REFERENCES dbo.LinenItems (LinenItemId),
        CONSTRAINT FK_LinenStockTransactionLines_FromLocation FOREIGN KEY (FromLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_LinenStockTransactionLines_ToLocation FOREIGN KEY (ToLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT CK_LinenStockTransactionLines_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_LinenStockTransactionLines_Sides CHECK (FromLocationId IS NOT NULL OR ToLocationId IS NOT NULL),
        CONSTRAINT CK_LinenStockTransactionLines_FromCondition CHECK (FromConditionStatus IS NULL OR FromConditionStatus IN (N'Clean', N'Dirty', N'InLaundry', N'Damaged', N'Lost', N'Discarded', N'UnderRepair')),
        CONSTRAINT CK_LinenStockTransactionLines_ToCondition CHECK (ToConditionStatus IS NULL OR ToConditionStatus IN (N'Clean', N'Dirty', N'InLaundry', N'Damaged', N'Lost', N'Discarded', N'UnderRepair'))
    );
END
GO

IF OBJECT_ID(N'dbo.LinenStockTransactionLines', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LinenStockTransactionLines_ItemLocation' AND object_id = OBJECT_ID(N'dbo.LinenStockTransactionLines'))
    CREATE INDEX IX_LinenStockTransactionLines_ItemLocation ON dbo.LinenStockTransactionLines (HotelId, LinenItemId, FromLocationId, ToLocationId);
GO

IF OBJECT_ID(N'dbo.LaundryProviders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LaundryProviders
    (
        LaundryProviderId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LaundryProviders_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        ProviderName NVARCHAR(200) NOT NULL,
        LaundryType NVARCHAR(30) NOT NULL,
        VendorId UNIQUEIDENTIFIER NULL,
        LocationId UNIQUEIDENTIFIER NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_LaundryProviders_Status DEFAULT N'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LaundryProviders_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LaundryProviders PRIMARY KEY CLUSTERED (LaundryProviderId),
        CONSTRAINT FK_LaundryProviders_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LaundryProviders_Locations FOREIGN KEY (LocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT CK_LaundryProviders_Type CHECK (LaundryType IN (N'Internal', N'ExternalVendor')),
        CONSTRAINT CK_LaundryProviders_Status CHECK (Status IN (N'Active', N'Inactive'))
    );
END
GO

IF OBJECT_ID(N'dbo.LaundryProviders', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LaundryProviders_Hotel_Type_Status' AND object_id = OBJECT_ID(N'dbo.LaundryProviders'))
    CREATE INDEX IX_LaundryProviders_Hotel_Type_Status ON dbo.LaundryProviders (HotelId, LaundryType, Status);
GO

IF OBJECT_ID(N'dbo.DirtyLinenCollections', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DirtyLinenCollections
    (
        DirtyLinenCollectionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_DirtyLinenCollections_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        CollectionNumber NVARCHAR(50) NOT NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        SourceLocationId UNIQUEIDENTIFIER NULL,
        HousekeepingTaskId UNIQUEIDENTIFIER NULL,
        CollectedBy UNIQUEIDENTIFIER NOT NULL,
        CollectionDateTimeUtc DATETIME2(7) NOT NULL,
        DirtyDestinationLocationId UNIQUEIDENTIFIER NOT NULL,
        Remarks NVARCHAR(1000) NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_DirtyLinenCollections_Status DEFAULT N'Draft',
        PostedTransactionId UNIQUEIDENTIFIER NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_DirtyLinenCollections_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_DirtyLinenCollections PRIMARY KEY CLUSTERED (DirtyLinenCollectionId),
        CONSTRAINT FK_DirtyLinenCollections_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_DirtyLinenCollections_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT FK_DirtyLinenCollections_SourceLocation FOREIGN KEY (SourceLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_DirtyLinenCollections_HousekeepingTasks FOREIGN KEY (HousekeepingTaskId) REFERENCES dbo.HousekeepingTasks (Id),
        CONSTRAINT FK_DirtyLinenCollections_CollectedBy FOREIGN KEY (CollectedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_DirtyLinenCollections_DirtyDestination FOREIGN KEY (DirtyDestinationLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_DirtyLinenCollections_PostedTransaction FOREIGN KEY (PostedTransactionId) REFERENCES dbo.LinenStockTransactionHeaders (LinenStockTransactionHeaderId),
        CONSTRAINT CK_DirtyLinenCollections_Status CHECK (Status IN (N'Draft', N'Submitted', N'SentToLaundry', N'Cancelled')),
        CONSTRAINT CK_DirtyLinenCollections_Source CHECK (RoomId IS NOT NULL OR SourceLocationId IS NOT NULL)
    );
END
GO

IF OBJECT_ID(N'dbo.DirtyLinenCollectionLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DirtyLinenCollectionLines
    (
        DirtyLinenCollectionLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_DirtyLinenCollectionLines_Id DEFAULT NEWSEQUENTIALID(),
        DirtyLinenCollectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        Quantity DECIMAL(18,3) NOT NULL,
        ConditionStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_DirtyLinenCollectionLines_Condition DEFAULT N'Dirty',
        Remarks NVARCHAR(500) NULL,
        CONSTRAINT PK_DirtyLinenCollectionLines PRIMARY KEY CLUSTERED (DirtyLinenCollectionLineId),
        CONSTRAINT FK_DirtyLinenCollectionLines_Header FOREIGN KEY (DirtyLinenCollectionId) REFERENCES dbo.DirtyLinenCollections (DirtyLinenCollectionId) ON DELETE CASCADE,
        CONSTRAINT FK_DirtyLinenCollectionLines_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_DirtyLinenCollectionLines_Items FOREIGN KEY (LinenItemId) REFERENCES dbo.LinenItems (LinenItemId),
        CONSTRAINT CK_DirtyLinenCollectionLines_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_DirtyLinenCollectionLines_Condition CHECK (ConditionStatus IN (N'Dirty', N'Damaged', N'Lost'))
    );
END
GO

IF OBJECT_ID(N'dbo.DirtyLinenCollections', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_DirtyLinenCollections_Hotel_Number' AND object_id = OBJECT_ID(N'dbo.DirtyLinenCollections'))
    CREATE UNIQUE INDEX UX_DirtyLinenCollections_Hotel_Number ON dbo.DirtyLinenCollections (HotelId, CollectionNumber);
GO
IF OBJECT_ID(N'dbo.DirtyLinenCollections', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DirtyLinenCollections_Room_Status' AND object_id = OBJECT_ID(N'dbo.DirtyLinenCollections'))
    CREATE INDEX IX_DirtyLinenCollections_Room_Status ON dbo.DirtyLinenCollections (HotelId, RoomId, Status, CollectionDateTimeUtc);
GO

IF OBJECT_ID(N'dbo.LaundryOutwards', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LaundryOutwards
    (
        LaundryOutwardId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LaundryOutwards_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OutwardNumber NVARCHAR(50) NOT NULL,
        LaundryType NVARCHAR(30) NOT NULL,
        LaundryProviderId UNIQUEIDENTIFIER NOT NULL,
        FromLocationId UNIQUEIDENTIFIER NOT NULL,
        ToLaundryLocationId UNIQUEIDENTIFIER NOT NULL,
        SentDateTimeUtc DATETIME2(7) NOT NULL,
        ExpectedReturnDate DATE NULL,
        ChallanNumber NVARCHAR(100) NULL,
        SentBy UNIQUEIDENTIFIER NOT NULL,
        Remarks NVARCHAR(1000) NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_LaundryOutwards_Status DEFAULT N'Draft',
        PostedTransactionId UNIQUEIDENTIFIER NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LaundryOutwards_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LaundryOutwards PRIMARY KEY CLUSTERED (LaundryOutwardId),
        CONSTRAINT FK_LaundryOutwards_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LaundryOutwards_Providers FOREIGN KEY (LaundryProviderId) REFERENCES dbo.LaundryProviders (LaundryProviderId),
        CONSTRAINT FK_LaundryOutwards_FromLocation FOREIGN KEY (FromLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_LaundryOutwards_ToLocation FOREIGN KEY (ToLaundryLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_LaundryOutwards_SentBy FOREIGN KEY (SentBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_LaundryOutwards_PostedTransaction FOREIGN KEY (PostedTransactionId) REFERENCES dbo.LinenStockTransactionHeaders (LinenStockTransactionHeaderId),
        CONSTRAINT CK_LaundryOutwards_Type CHECK (LaundryType IN (N'Internal', N'ExternalVendor')),
        CONSTRAINT CK_LaundryOutwards_Status CHECK (Status IN (N'Draft', N'Sent', N'PartiallyReceived', N'Received', N'Cancelled')),
        CONSTRAINT CK_LaundryOutwards_Dates CHECK (ExpectedReturnDate IS NULL OR ExpectedReturnDate >= CONVERT(date, SentDateTimeUtc))
    );
END
GO

IF OBJECT_ID(N'dbo.LaundryOutwardLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LaundryOutwardLines
    (
        LaundryOutwardLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LaundryOutwardLines_Id DEFAULT NEWSEQUENTIALID(),
        LaundryOutwardId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        DirtyQuantity DECIMAL(18,3) NULL,
        SentQuantity DECIMAL(18,3) NOT NULL,
        ReceivedCleanQuantity DECIMAL(18,3) NOT NULL CONSTRAINT DF_LaundryOutwardLines_ReceivedClean DEFAULT 0,
        DamagedQuantity DECIMAL(18,3) NOT NULL CONSTRAINT DF_LaundryOutwardLines_Damaged DEFAULT 0,
        LostQuantity DECIMAL(18,3) NOT NULL CONSTRAINT DF_LaundryOutwardLines_Lost DEFAULT 0,
        RejectedQuantity DECIMAL(18,3) NOT NULL CONSTRAINT DF_LaundryOutwardLines_Rejected DEFAULT 0,
        Remarks NVARCHAR(500) NULL,
        CONSTRAINT PK_LaundryOutwardLines PRIMARY KEY CLUSTERED (LaundryOutwardLineId),
        CONSTRAINT FK_LaundryOutwardLines_Header FOREIGN KEY (LaundryOutwardId) REFERENCES dbo.LaundryOutwards (LaundryOutwardId) ON DELETE CASCADE,
        CONSTRAINT FK_LaundryOutwardLines_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LaundryOutwardLines_Items FOREIGN KEY (LinenItemId) REFERENCES dbo.LinenItems (LinenItemId),
        CONSTRAINT CK_LaundryOutwardLines_Quantities CHECK (SentQuantity > 0 AND (DirtyQuantity IS NULL OR DirtyQuantity >= 0) AND ReceivedCleanQuantity >= 0 AND DamagedQuantity >= 0 AND LostQuantity >= 0 AND RejectedQuantity >= 0 AND ReceivedCleanQuantity + DamagedQuantity + LostQuantity + RejectedQuantity <= SentQuantity)
    );
END
GO

IF OBJECT_ID(N'dbo.LaundryOutwards', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LaundryOutwards_Hotel_Number' AND object_id = OBJECT_ID(N'dbo.LaundryOutwards'))
    CREATE UNIQUE INDEX UX_LaundryOutwards_Hotel_Number ON dbo.LaundryOutwards (HotelId, OutwardNumber);
GO
IF OBJECT_ID(N'dbo.LaundryOutwards', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LaundryOutwards_Status_ExpectedReturn' AND object_id = OBJECT_ID(N'dbo.LaundryOutwards'))
    CREATE INDEX IX_LaundryOutwards_Status_ExpectedReturn ON dbo.LaundryOutwards (HotelId, Status, ExpectedReturnDate);
GO
IF OBJECT_ID(N'dbo.LaundryOutwardLines', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LaundryOutwardLines_Pending' AND object_id = OBJECT_ID(N'dbo.LaundryOutwardLines'))
    CREATE INDEX IX_LaundryOutwardLines_Pending ON dbo.LaundryOutwardLines (LaundryOutwardId, LinenItemId);
GO

IF OBJECT_ID(N'dbo.LaundryInwards', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LaundryInwards
    (
        LaundryInwardId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LaundryInwards_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        InwardNumber NVARCHAR(50) NOT NULL,
        LaundryOutwardId UNIQUEIDENTIFIER NOT NULL,
        ReceivedDateTimeUtc DATETIME2(7) NOT NULL,
        ReceivedBy UNIQUEIDENTIFIER NOT NULL,
        CleanDestinationLocationId UNIQUEIDENTIFIER NOT NULL,
        DamagedDestinationLocationId UNIQUEIDENTIFIER NULL,
        LostDestinationLocationId UNIQUEIDENTIFIER NULL,
        CleaningChargeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_LaundryInwards_CleaningCharge DEFAULT 0,
        VendorInvoiceNumber NVARCHAR(100) NULL,
        Remarks NVARCHAR(1000) NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_LaundryInwards_Status DEFAULT N'Draft',
        PostedTransactionId UNIQUEIDENTIFIER NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LaundryInwards_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LaundryInwards PRIMARY KEY CLUSTERED (LaundryInwardId),
        CONSTRAINT FK_LaundryInwards_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LaundryInwards_Outward FOREIGN KEY (LaundryOutwardId) REFERENCES dbo.LaundryOutwards (LaundryOutwardId),
        CONSTRAINT FK_LaundryInwards_ReceivedBy FOREIGN KEY (ReceivedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_LaundryInwards_CleanDestination FOREIGN KEY (CleanDestinationLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_LaundryInwards_DamagedDestination FOREIGN KEY (DamagedDestinationLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_LaundryInwards_LostDestination FOREIGN KEY (LostDestinationLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_LaundryInwards_PostedTransaction FOREIGN KEY (PostedTransactionId) REFERENCES dbo.LinenStockTransactionHeaders (LinenStockTransactionHeaderId),
        CONSTRAINT CK_LaundryInwards_Status CHECK (Status IN (N'Draft', N'Posted', N'Cancelled')),
        CONSTRAINT CK_LaundryInwards_CleaningCharge CHECK (CleaningChargeAmount >= 0)
    );
END
GO

IF OBJECT_ID(N'dbo.LaundryInwardLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LaundryInwardLines
    (
        LaundryInwardLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LaundryInwardLines_Id DEFAULT NEWSEQUENTIALID(),
        LaundryInwardId UNIQUEIDENTIFIER NOT NULL,
        LaundryOutwardLineId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        SentQuantity DECIMAL(18,3) NOT NULL,
        ReceivedCleanQuantity DECIMAL(18,3) NOT NULL CONSTRAINT DF_LaundryInwardLines_ReceivedClean DEFAULT 0,
        DamagedQuantity DECIMAL(18,3) NOT NULL CONSTRAINT DF_LaundryInwardLines_Damaged DEFAULT 0,
        LostQuantity DECIMAL(18,3) NOT NULL CONSTRAINT DF_LaundryInwardLines_Lost DEFAULT 0,
        RejectedQuantity DECIMAL(18,3) NOT NULL CONSTRAINT DF_LaundryInwardLines_Rejected DEFAULT 0,
        Reason NVARCHAR(500) NULL,
        Remarks NVARCHAR(500) NULL,
        CONSTRAINT PK_LaundryInwardLines PRIMARY KEY CLUSTERED (LaundryInwardLineId),
        CONSTRAINT FK_LaundryInwardLines_Header FOREIGN KEY (LaundryInwardId) REFERENCES dbo.LaundryInwards (LaundryInwardId) ON DELETE CASCADE,
        CONSTRAINT FK_LaundryInwardLines_OutwardLine FOREIGN KEY (LaundryOutwardLineId) REFERENCES dbo.LaundryOutwardLines (LaundryOutwardLineId),
        CONSTRAINT FK_LaundryInwardLines_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LaundryInwardLines_Items FOREIGN KEY (LinenItemId) REFERENCES dbo.LinenItems (LinenItemId),
        CONSTRAINT CK_LaundryInwardLines_Quantities CHECK (SentQuantity > 0 AND ReceivedCleanQuantity >= 0 AND DamagedQuantity >= 0 AND LostQuantity >= 0 AND RejectedQuantity >= 0 AND ReceivedCleanQuantity + DamagedQuantity + LostQuantity + RejectedQuantity > 0)
    );
END
GO

IF OBJECT_ID(N'dbo.LaundryInwards', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LaundryInwards_Hotel_Number' AND object_id = OBJECT_ID(N'dbo.LaundryInwards'))
    CREATE UNIQUE INDEX UX_LaundryInwards_Hotel_Number ON dbo.LaundryInwards (HotelId, InwardNumber);
GO
IF OBJECT_ID(N'dbo.LaundryInwards', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LaundryInwards_Outward' AND object_id = OBJECT_ID(N'dbo.LaundryInwards'))
    CREATE INDEX IX_LaundryInwards_Outward ON dbo.LaundryInwards (LaundryOutwardId, Status);
GO

IF OBJECT_ID(N'dbo.LinenIssues', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenIssues
    (
        LinenIssueId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenIssues_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        IssueNumber NVARCHAR(50) NOT NULL,
        FromLocationId UNIQUEIDENTIFIER NOT NULL,
        IssueToType NVARCHAR(30) NOT NULL,
        ToLocationId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        FloorId INT NULL,
        HousekeepingTaskId UNIQUEIDENTIFIER NULL,
        IssuedBy UNIQUEIDENTIFIER NOT NULL,
        IssuedDateTimeUtc DATETIME2(7) NOT NULL,
        Remarks NVARCHAR(1000) NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_LinenIssues_Status DEFAULT N'Draft',
        PostedTransactionId UNIQUEIDENTIFIER NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LinenIssues_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LinenIssues PRIMARY KEY CLUSTERED (LinenIssueId),
        CONSTRAINT FK_LinenIssues_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenIssues_FromLocation FOREIGN KEY (FromLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_LinenIssues_ToLocation FOREIGN KEY (ToLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_LinenIssues_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT FK_LinenIssues_HousekeepingTasks FOREIGN KEY (HousekeepingTaskId) REFERENCES dbo.HousekeepingTasks (Id),
        CONSTRAINT FK_LinenIssues_IssuedBy FOREIGN KEY (IssuedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_LinenIssues_PostedTransaction FOREIGN KEY (PostedTransactionId) REFERENCES dbo.LinenStockTransactionHeaders (LinenStockTransactionHeaderId),
        CONSTRAINT CK_LinenIssues_IssueToType CHECK (IssueToType IN (N'Room', N'FloorPantry', N'HousekeepingCart', N'Department')),
        CONSTRAINT CK_LinenIssues_Status CHECK (Status IN (N'Draft', N'Posted', N'Cancelled'))
    );
END
GO

IF OBJECT_ID(N'dbo.LinenIssueLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenIssueLines
    (
        LinenIssueLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenIssueLines_Id DEFAULT NEWSEQUENTIALID(),
        LinenIssueId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        Quantity DECIMAL(18,3) NOT NULL,
        Remarks NVARCHAR(500) NULL,
        CONSTRAINT PK_LinenIssueLines PRIMARY KEY CLUSTERED (LinenIssueLineId),
        CONSTRAINT FK_LinenIssueLines_Header FOREIGN KEY (LinenIssueId) REFERENCES dbo.LinenIssues (LinenIssueId) ON DELETE CASCADE,
        CONSTRAINT FK_LinenIssueLines_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenIssueLines_Items FOREIGN KEY (LinenItemId) REFERENCES dbo.LinenItems (LinenItemId),
        CONSTRAINT CK_LinenIssueLines_Quantity CHECK (Quantity > 0)
    );
END
GO

IF OBJECT_ID(N'dbo.LinenIssues', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LinenIssues_Hotel_Number' AND object_id = OBJECT_ID(N'dbo.LinenIssues'))
    CREATE UNIQUE INDEX UX_LinenIssues_Hotel_Number ON dbo.LinenIssues (HotelId, IssueNumber);
GO
IF OBJECT_ID(N'dbo.LinenIssues', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LinenIssues_Target' AND object_id = OBJECT_ID(N'dbo.LinenIssues'))
    CREATE INDEX IX_LinenIssues_Target ON dbo.LinenIssues (HotelId, IssueToType, ToLocationId, IssuedDateTimeUtc);
GO

IF OBJECT_ID(N'dbo.LinenDamageLosses', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenDamageLosses
    (
        LinenDamageLossId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenDamageLosses_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        DocumentNumber NVARCHAR(50) NOT NULL,
        RecordType NVARCHAR(30) NOT NULL,
        SourceLocationId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        BookingId UNIQUEIDENTIFIER NULL,
        HousekeepingTaskId UNIQUEIDENTIFIER NULL,
        ResponsibleParty NVARCHAR(30) NOT NULL,
        ReportedBy UNIQUEIDENTIFIER NOT NULL,
        ReportedDateTimeUtc DATETIME2(7) NOT NULL,
        ApprovalRequired BIT NOT NULL CONSTRAINT DF_LinenDamageLosses_ApprovalRequired DEFAULT 0,
        ApprovedBy UNIQUEIDENTIFIER NULL,
        ApprovedOnUtc DATETIME2(7) NULL,
        GuestFolioId UNIQUEIDENTIFIER NULL,
        GuestFolioChargeId UNIQUEIDENTIFIER NULL,
        Remarks NVARCHAR(1000) NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_LinenDamageLosses_Status DEFAULT N'Draft',
        PostedTransactionId UNIQUEIDENTIFIER NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LinenDamageLosses_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LinenDamageLosses PRIMARY KEY CLUSTERED (LinenDamageLossId),
        CONSTRAINT FK_LinenDamageLosses_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenDamageLosses_SourceLocation FOREIGN KEY (SourceLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT FK_LinenDamageLosses_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT FK_LinenDamageLosses_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT FK_LinenDamageLosses_HousekeepingTasks FOREIGN KEY (HousekeepingTaskId) REFERENCES dbo.HousekeepingTasks (Id),
        CONSTRAINT FK_LinenDamageLosses_ReportedBy FOREIGN KEY (ReportedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_LinenDamageLosses_ApprovedBy FOREIGN KEY (ApprovedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_LinenDamageLosses_GuestFolios FOREIGN KEY (GuestFolioId) REFERENCES dbo.GuestFolios (FolioId),
        CONSTRAINT FK_LinenDamageLosses_FolioCharges FOREIGN KEY (GuestFolioChargeId) REFERENCES dbo.FolioCharges (Id),
        CONSTRAINT FK_LinenDamageLosses_PostedTransaction FOREIGN KEY (PostedTransactionId) REFERENCES dbo.LinenStockTransactionHeaders (LinenStockTransactionHeaderId),
        CONSTRAINT CK_LinenDamageLosses_RecordType CHECK (RecordType IN (N'Damage', N'Lost', N'Discard', N'UnderRepair', N'WriteOff', N'VendorRecovery')),
        CONSTRAINT CK_LinenDamageLosses_ResponsibleParty CHECK (ResponsibleParty IN (N'Guest', N'Staff', N'LaundryVendor', N'Unknown', N'HotelOperationalLoss')),
        CONSTRAINT CK_LinenDamageLosses_Status CHECK (Status IN (N'Draft', N'Submitted', N'Approved', N'Rejected', N'Posted', N'GuestChargeCreated', N'Cancelled'))
    );
END
GO

IF OBJECT_ID(N'dbo.LinenDamageLossLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenDamageLossLines
    (
        LinenDamageLossLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenDamageLossLines_Id DEFAULT NEWSEQUENTIALID(),
        LinenDamageLossId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        Quantity DECIMAL(18,3) NOT NULL,
        ReplacementCost DECIMAL(18,2) NOT NULL CONSTRAINT DF_LinenDamageLossLines_ReplacementCost DEFAULT 0,
        RecoveryAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_LinenDamageLossLines_RecoveryAmount DEFAULT 0,
        Reason NVARCHAR(500) NOT NULL,
        Remarks NVARCHAR(500) NULL,
        CONSTRAINT PK_LinenDamageLossLines PRIMARY KEY CLUSTERED (LinenDamageLossLineId),
        CONSTRAINT FK_LinenDamageLossLines_Header FOREIGN KEY (LinenDamageLossId) REFERENCES dbo.LinenDamageLosses (LinenDamageLossId) ON DELETE CASCADE,
        CONSTRAINT FK_LinenDamageLossLines_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenDamageLossLines_Items FOREIGN KEY (LinenItemId) REFERENCES dbo.LinenItems (LinenItemId),
        CONSTRAINT CK_LinenDamageLossLines_Values CHECK (Quantity > 0 AND ReplacementCost >= 0 AND RecoveryAmount >= 0)
    );
END
GO

IF OBJECT_ID(N'dbo.LinenDamageLosses', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LinenDamageLoss_Hotel_Number' AND object_id = OBJECT_ID(N'dbo.LinenDamageLosses'))
    CREATE UNIQUE INDEX UX_LinenDamageLoss_Hotel_Number ON dbo.LinenDamageLosses (HotelId, DocumentNumber);
GO
IF OBJECT_ID(N'dbo.LinenDamageLosses', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LinenDamageLoss_Room_Status' AND object_id = OBJECT_ID(N'dbo.LinenDamageLosses'))
    CREATE INDEX IX_LinenDamageLoss_Room_Status ON dbo.LinenDamageLosses (HotelId, RoomId, Status, ReportedDateTimeUtc);
GO
IF OBJECT_ID(N'dbo.LinenDamageLosses', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LinenDamageLoss_Responsible' AND object_id = OBJECT_ID(N'dbo.LinenDamageLosses'))
    CREATE INDEX IX_LinenDamageLoss_Responsible ON dbo.LinenDamageLosses (HotelId, ResponsibleParty, Status);
GO

IF OBJECT_ID(N'dbo.LinenStockAdjustments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenStockAdjustments
    (
        LinenStockAdjustmentId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenStockAdjustments_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        AdjustmentNumber NVARCHAR(50) NOT NULL,
        AdjustmentType NVARCHAR(30) NOT NULL,
        BusinessDate DATE NOT NULL,
        Reason NVARCHAR(500) NOT NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_LinenStockAdjustments_Status DEFAULT N'Draft',
        PostedTransactionId UNIQUEIDENTIFIER NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LinenStockAdjustments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LinenStockAdjustments PRIMARY KEY CLUSTERED (LinenStockAdjustmentId),
        CONSTRAINT FK_LinenStockAdjustments_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenStockAdjustments_PostedTransaction FOREIGN KEY (PostedTransactionId) REFERENCES dbo.LinenStockTransactionHeaders (LinenStockTransactionHeaderId),
        CONSTRAINT CK_LinenStockAdjustments_Type CHECK (AdjustmentType IN (N'OpeningStock', N'StockAdjustment', N'WriteOff', N'Reversal')),
        CONSTRAINT CK_LinenStockAdjustments_Status CHECK (Status IN (N'Draft', N'Posted', N'Cancelled'))
    );
END
GO

IF OBJECT_ID(N'dbo.LinenStockAdjustmentLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LinenStockAdjustmentLines
    (
        LinenStockAdjustmentLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LinenStockAdjustmentLines_Id DEFAULT NEWSEQUENTIALID(),
        LinenStockAdjustmentId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        LinenLocationId UNIQUEIDENTIFIER NOT NULL,
        ConditionStatus NVARCHAR(30) NOT NULL,
        Quantity DECIMAL(18,3) NOT NULL,
        Direction NVARCHAR(20) NOT NULL,
        Remarks NVARCHAR(500) NULL,
        CONSTRAINT PK_LinenStockAdjustmentLines PRIMARY KEY CLUSTERED (LinenStockAdjustmentLineId),
        CONSTRAINT FK_LinenStockAdjustmentLines_Header FOREIGN KEY (LinenStockAdjustmentId) REFERENCES dbo.LinenStockAdjustments (LinenStockAdjustmentId) ON DELETE CASCADE,
        CONSTRAINT FK_LinenStockAdjustmentLines_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LinenStockAdjustmentLines_Items FOREIGN KEY (LinenItemId) REFERENCES dbo.LinenItems (LinenItemId),
        CONSTRAINT FK_LinenStockAdjustmentLines_Locations FOREIGN KEY (LinenLocationId) REFERENCES dbo.LinenLocations (LinenLocationId),
        CONSTRAINT CK_LinenStockAdjustmentLines_Condition CHECK (ConditionStatus IN (N'Clean', N'Dirty', N'InLaundry', N'Damaged', N'Lost', N'Discarded', N'UnderRepair')),
        CONSTRAINT CK_LinenStockAdjustmentLines_Values CHECK (Quantity > 0 AND Direction IN (N'Increase', N'Decrease'))
    );
END
GO

IF OBJECT_ID(N'dbo.LinenStockAdjustments', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LinenStockAdjustments_Hotel_Number' AND object_id = OBJECT_ID(N'dbo.LinenStockAdjustments'))
    CREATE UNIQUE INDEX UX_LinenStockAdjustments_Hotel_Number ON dbo.LinenStockAdjustments (HotelId, AdjustmentNumber);
GO

IF TYPE_ID(N'dbo.LinenStockPostingLineType') IS NULL
    EXEC(N'CREATE TYPE dbo.LinenStockPostingLineType AS TABLE
    (
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        FromLocationId UNIQUEIDENTIFIER NULL,
        ToLocationId UNIQUEIDENTIFIER NULL,
        FromConditionStatus NVARCHAR(30) NULL,
        ToConditionStatus NVARCHAR(30) NULL,
        Quantity DECIMAL(18,3) NOT NULL,
        UnitCost DECIMAL(18,2) NULL,
        SourceLineId UNIQUEIDENTIFIER NULL
    );');
GO

CREATE OR ALTER PROCEDURE dbo.sp_LinenStock_PostTransaction
    @HotelId UNIQUEIDENTIFIER,
    @TransactionType NVARCHAR(30),
    @SourceDocumentType NVARCHAR(50),
    @SourceDocumentId UNIQUEIDENTIFIER,
    @SourceDocumentNumber NVARCHAR(50),
    @BusinessDate DATE,
    @PostedBy UNIQUEIDENTIFIER,
    @Remarks NVARCHAR(1000) = NULL,
    @Lines dbo.LinenStockPostingLineType READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @HotelId IS NULL OR @HotelId = '00000000-0000-0000-0000-000000000000'
        THROW 51000, 'Hotel is required.', 1;
    IF @SourceDocumentId IS NULL OR @SourceDocumentId = '00000000-0000-0000-0000-000000000000'
        THROW 51001, 'Source document is required.', 1;
    IF @PostedBy IS NULL OR @PostedBy = '00000000-0000-0000-0000-000000000000'
        THROW 51002, 'Posting user is required.', 1;
    IF NOT EXISTS (SELECT 1 FROM @Lines)
        THROW 51003, 'At least one stock posting line is required.', 1;
    IF EXISTS (SELECT 1 FROM @Lines WHERE Quantity <= 0 OR (FromLocationId IS NULL AND ToLocationId IS NULL))
        THROW 51004, 'Each stock posting line requires positive quantity and at least one stock side.', 1;

    BEGIN TRANSACTION;

    IF EXISTS
    (
        SELECT 1
        FROM @Lines l
        WHERE l.FromLocationId IS NOT NULL
          AND l.FromConditionStatus IS NOT NULL
          AND COALESCE(
              (
                  SELECT b.QuantityOnHand
                  FROM dbo.LinenStockBalances b WITH (UPDLOCK, HOLDLOCK)
                  WHERE b.HotelId = @HotelId
                    AND b.LinenItemId = l.LinenItemId
                    AND b.LinenLocationId = l.FromLocationId
                    AND b.ConditionStatus = l.FromConditionStatus
              ), 0) < l.Quantity
    )
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 51005, 'Insufficient linen stock for posting.', 1;
    END

    DECLARE @HeaderId UNIQUEIDENTIFIER = NEWID();
    DECLARE @TransactionNumber NVARCHAR(50);

    IF OBJECT_ID(N'dbo.HotelNumberSequences', N'U') IS NOT NULL
       AND EXISTS (SELECT 1 FROM dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK) WHERE HotelId = @HotelId AND SequenceType = N'LINEN_STOCK_TXN' AND Status = N'Active')
    BEGIN
        DECLARE @Prefix NVARCHAR(30), @Suffix NVARCHAR(30), @CurrentNumber BIGINT, @NumberLength INT;

        SELECT TOP (1)
            @Prefix = COALESCE(Prefix, N'LST-'),
            @Suffix = COALESCE(Suffix, N''),
            @CurrentNumber = CurrentNumber + 1,
            @NumberLength = COALESCE(NumberLength, 6)
        FROM dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
        WHERE HotelId = @HotelId
          AND SequenceType = N'LINEN_STOCK_TXN'
          AND Status = N'Active'
        ORDER BY CreatedOnUtc;

        UPDATE dbo.HotelNumberSequences
        SET CurrentNumber = @CurrentNumber,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE HotelId = @HotelId
          AND SequenceType = N'LINEN_STOCK_TXN'
          AND Status = N'Active';

        SET @TransactionNumber = CONCAT(@Prefix, RIGHT(REPLICATE(N'0', @NumberLength) + CONVERT(NVARCHAR(30), @CurrentNumber), @NumberLength), @Suffix);
    END
    ELSE
    BEGIN
        SET @TransactionNumber = CONCAT(N'LST-', FORMAT(SYSUTCDATETIME(), N'yyyyMMddHHmmssfff'));
    END

    INSERT INTO dbo.LinenStockTransactionHeaders
        (LinenStockTransactionHeaderId, HotelId, TransactionNumber, TransactionType, SourceDocumentType, SourceDocumentId, SourceDocumentNumber, BusinessDate, PostedBy, PostedOnUtc, Remarks)
    VALUES
        (@HeaderId, @HotelId, @TransactionNumber, @TransactionType, @SourceDocumentType, @SourceDocumentId, @SourceDocumentNumber, @BusinessDate, @PostedBy, SYSUTCDATETIME(), @Remarks);

    DECLARE @InsertedLines TABLE
    (
        LinenStockTransactionLineId UNIQUEIDENTIFIER NOT NULL,
        LinenItemId UNIQUEIDENTIFIER NOT NULL,
        FromLocationId UNIQUEIDENTIFIER NULL,
        ToLocationId UNIQUEIDENTIFIER NULL,
        FromConditionStatus NVARCHAR(30) NULL,
        ToConditionStatus NVARCHAR(30) NULL,
        Quantity DECIMAL(18,3) NOT NULL
    );

    INSERT INTO dbo.LinenStockTransactionLines
        (LinenStockTransactionLineId, LinenStockTransactionHeaderId, HotelId, LinenItemId, FromLocationId, ToLocationId, FromConditionStatus, ToConditionStatus, Quantity, UnitCost, Amount, SourceLineId)
    OUTPUT inserted.LinenStockTransactionLineId, inserted.LinenItemId, inserted.FromLocationId, inserted.ToLocationId, inserted.FromConditionStatus, inserted.ToConditionStatus, inserted.Quantity
    INTO @InsertedLines
    SELECT
        NEWID(),
        @HeaderId,
        @HotelId,
        LinenItemId,
        FromLocationId,
        ToLocationId,
        FromConditionStatus,
        ToConditionStatus,
        Quantity,
        UnitCost,
        CASE WHEN UnitCost IS NULL THEN NULL ELSE UnitCost * Quantity END,
        SourceLineId
    FROM @Lines;

    UPDATE b
    SET QuantityOnHand = b.QuantityOnHand - grouped.Quantity,
        LastMovementOnUtc = SYSUTCDATETIME(),
        LastTransactionLineId = grouped.LastTransactionLineId
    FROM dbo.LinenStockBalances b
    JOIN
    (
        SELECT LinenItemId, FromLocationId, FromConditionStatus, SUM(Quantity) AS Quantity, MAX(LinenStockTransactionLineId) AS LastTransactionLineId
        FROM @InsertedLines
        WHERE FromLocationId IS NOT NULL AND FromConditionStatus IS NOT NULL
        GROUP BY LinenItemId, FromLocationId, FromConditionStatus
    ) grouped
      ON grouped.LinenItemId = b.LinenItemId
     AND grouped.FromLocationId = b.LinenLocationId
     AND grouped.FromConditionStatus = b.ConditionStatus
     AND b.HotelId = @HotelId;

    MERGE dbo.LinenStockBalances AS target
    USING
    (
        SELECT LinenItemId, ToLocationId, ToConditionStatus, SUM(Quantity) AS Quantity, MAX(LinenStockTransactionLineId) AS LastTransactionLineId
        FROM @InsertedLines
        WHERE ToLocationId IS NOT NULL AND ToConditionStatus IS NOT NULL
        GROUP BY LinenItemId, ToLocationId, ToConditionStatus
    ) AS source
    ON target.HotelId = @HotelId
       AND target.LinenItemId = source.LinenItemId
       AND target.LinenLocationId = source.ToLocationId
       AND target.ConditionStatus = source.ToConditionStatus
    WHEN MATCHED THEN
        UPDATE SET QuantityOnHand = target.QuantityOnHand + source.Quantity,
                   LastMovementOnUtc = SYSUTCDATETIME(),
                   LastTransactionLineId = source.LastTransactionLineId
    WHEN NOT MATCHED THEN
        INSERT (HotelId, LinenItemId, LinenLocationId, ConditionStatus, QuantityOnHand, LastMovementOnUtc, LastTransactionLineId)
        VALUES (@HotelId, source.LinenItemId, source.ToLocationId, source.ToConditionStatus, source.Quantity, SYSUTCDATETIME(), source.LastTransactionLineId);

    COMMIT TRANSACTION;

    SELECT @HeaderId AS LinenStockTransactionHeaderId, @TransactionNumber AS TransactionNumber;
END
GO

IF OBJECT_ID(N'dbo.Permissions', N'U') IS NOT NULL
BEGIN
    MERGE dbo.Permissions AS target
    USING (VALUES
        (N'linen.dashboard.view', N'View linen dashboard', N'Linen & Laundry', 430),
        (N'linen.item.view', N'View linen items', N'Linen & Laundry', 431),
        (N'linen.item.manage', N'Manage linen items', N'Linen & Laundry', 432),
        (N'linen.location.view', N'View linen locations', N'Linen & Laundry', 433),
        (N'linen.location.manage', N'Manage linen locations', N'Linen & Laundry', 434),
        (N'linen.stock.view', N'View linen stock', N'Linen & Laundry', 435),
        (N'linen.stock.adjust', N'Adjust linen stock', N'Linen & Laundry', 436),
        (N'linen.dirty-collection.view', N'View dirty linen collections', N'Linen & Laundry', 437),
        (N'linen.dirty-collection.create', N'Create dirty linen collections', N'Linen & Laundry', 438),
        (N'linen.dirty-collection.post', N'Post dirty linen collections', N'Linen & Laundry', 439),
        (N'linen.laundry-outward.view', N'View laundry outward', N'Linen & Laundry', 440),
        (N'linen.laundry-outward.create', N'Create laundry outward', N'Linen & Laundry', 441),
        (N'linen.laundry-outward.post', N'Post laundry outward', N'Linen & Laundry', 442),
        (N'linen.laundry-inward.view', N'View laundry inward', N'Linen & Laundry', 443),
        (N'linen.laundry-inward.create', N'Create laundry inward', N'Linen & Laundry', 444),
        (N'linen.laundry-inward.post', N'Post laundry inward', N'Linen & Laundry', 445),
        (N'linen.issue.view', N'View linen issues', N'Linen & Laundry', 446),
        (N'linen.issue.create', N'Create linen issues', N'Linen & Laundry', 447),
        (N'linen.issue.post', N'Post linen issues', N'Linen & Laundry', 448),
        (N'linen.damage-loss.view', N'View linen damage/loss', N'Linen & Laundry', 449),
        (N'linen.damage-loss.create', N'Create linen damage/loss', N'Linen & Laundry', 450),
        (N'linen.damage-loss.approve', N'Approve linen damage/loss', N'Linen & Laundry', 451),
        (N'linen.damage-loss.post', N'Post linen damage/loss', N'Linen & Laundry', 452),
        (N'linen.damage-loss.create-guest-charge', N'Create linen guest charge', N'Linen & Laundry', 453),
        (N'linen.report.view', N'View linen reports', N'Linen & Laundry', 454)
    ) AS source (PermissionCode, PermissionName, ModuleName, DisplayOrder)
    ON target.PermissionCode = source.PermissionCode
    WHEN MATCHED THEN
        UPDATE SET PermissionName = source.PermissionName, ModuleName = source.ModuleName, DisplayOrder = source.DisplayOrder, Status = N'Active'
    WHEN NOT MATCHED THEN
        INSERT (PermissionCode, PermissionName, ModuleName, DisplayOrder, Status)
        VALUES (source.PermissionCode, source.PermissionName, source.ModuleName, source.DisplayOrder, N'Active');
END
GO

IF OBJECT_ID(N'dbo.RolePermissions', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.Roles', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.Permissions', N'U') IS NOT NULL
BEGIN
    DECLARE @LinenAllPermissions TABLE (PermissionCode NVARCHAR(100) NOT NULL PRIMARY KEY);
    INSERT INTO @LinenAllPermissions (PermissionCode)
    SELECT PermissionCode FROM dbo.Permissions WHERE PermissionCode LIKE N'linen.%';

    DECLARE @LinenRolePermissions TABLE (RoleCode NVARCHAR(50), PermissionCode NVARCHAR(100));
    INSERT INTO @LinenRolePermissions (RoleCode, PermissionCode)
    SELECT roleCode, permissionCode
    FROM
    (
        SELECT N'SUPER_ADMIN' AS roleCode UNION ALL SELECT N'OWNER' UNION ALL SELECT N'HOTEL_ADMIN'
    ) adminRoles
    CROSS JOIN @LinenAllPermissions
    UNION ALL
    SELECT N'HOUSEKEEPING_STAFF', N'linen.dashboard.view' UNION ALL
    SELECT N'HOUSEKEEPING_STAFF', N'linen.dirty-collection.view' UNION ALL
    SELECT N'HOUSEKEEPING_STAFF', N'linen.dirty-collection.create' UNION ALL
    SELECT N'HOUSEKEEPING_STAFF', N'linen.stock.view' UNION ALL
    SELECT N'HOUSEKEEPING_STAFF', N'linen.issue.view' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.dashboard.view' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.item.view' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.item.manage' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.location.view' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.location.manage' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.stock.view' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.stock.adjust' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.dirty-collection.view' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.dirty-collection.create' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.dirty-collection.post' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.laundry-outward.view' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.laundry-outward.create' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.laundry-outward.post' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.laundry-inward.view' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.laundry-inward.create' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.laundry-inward.post' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.issue.view' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.issue.create' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.issue.post' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.damage-loss.view' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.damage-loss.create' UNION ALL
    SELECT N'HOUSEKEEPING_SUPERVISOR', N'linen.report.view' UNION ALL
    SELECT N'ACCOUNTANT', N'linen.stock.view' UNION ALL
    SELECT N'ACCOUNTANT', N'linen.laundry-inward.view' UNION ALL
    SELECT N'ACCOUNTANT', N'linen.damage-loss.view' UNION ALL
    SELECT N'ACCOUNTANT', N'linen.damage-loss.create-guest-charge' UNION ALL
    SELECT N'ACCOUNTANT', N'linen.report.view' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.dashboard.view' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.item.view' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.item.manage' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.location.view' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.location.manage' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.stock.view' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.stock.adjust' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.dirty-collection.view' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.dirty-collection.create' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.dirty-collection.post' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.laundry-outward.view' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.laundry-outward.create' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.laundry-outward.post' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.laundry-inward.view' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.laundry-inward.create' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.laundry-inward.post' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.issue.view' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.issue.create' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.issue.post' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.damage-loss.view' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.damage-loss.create' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.damage-loss.approve' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.damage-loss.post' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.damage-loss.create-guest-charge' UNION ALL
    SELECT N'GENERAL_MANAGER', N'linen.report.view';

    INSERT INTO dbo.RolePermissions (RoleId, PermissionId, CanAccess, CreatedOnUtc)
    SELECT DISTINCT r.RoleId, p.PermissionId, 1, SYSUTCDATETIME()
    FROM @LinenRolePermissions seed
    JOIN dbo.Roles r ON r.RoleCode = seed.RoleCode
    JOIN dbo.Permissions p ON p.PermissionCode = seed.PermissionCode
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.RolePermissions rp
        WHERE rp.RoleId = r.RoleId
          AND rp.PermissionId = p.PermissionId
    );
END
GO

IF OBJECT_ID(N'dbo.HotelNumberSequences', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.Hotels', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.HotelNumberSequences', N'Id') IS NOT NULL
   AND COL_LENGTH(N'dbo.HotelNumberSequences', N'HotelId') IS NOT NULL
   AND COL_LENGTH(N'dbo.HotelNumberSequences', N'SequenceType') IS NOT NULL
   AND COL_LENGTH(N'dbo.HotelNumberSequences', N'Prefix') IS NOT NULL
   AND COL_LENGTH(N'dbo.HotelNumberSequences', N'CurrentNumber') IS NOT NULL
BEGIN
    INSERT INTO dbo.HotelNumberSequences
        (Id, HotelId, SequenceType, Prefix, Suffix, StartingNumber, CurrentNumber, NumberLength, ResetFrequency, LastResetDate, FormatPreview, Status, CreatedOnUtc)
    SELECT
        NEWID(),
        h.HotelId,
        seed.SequenceType,
        seed.Prefix,
        NULL,
        1,
        0,
        6,
        N'Yearly',
        CONVERT(date, SYSUTCDATETIME()),
        CONCAT(seed.Prefix, N'000001'),
        N'Active',
        SYSUTCDATETIME()
    FROM dbo.Hotels h
    CROSS JOIN
    (
        VALUES
            (N'LINEN_ITEM', N'LIN-'),
            (N'LINEN_COLLECTION', N'LC-'),
            (N'LAUNDRY_OUTWARD', N'LO-'),
            (N'LAUNDRY_INWARD', N'LI-'),
            (N'LINEN_ISSUE', N'ISS-'),
            (N'LINEN_DAMAGE', N'LD-'),
            (N'LINEN_ADJUSTMENT', N'LADJ-'),
            (N'LINEN_STOCK_TXN', N'LST-')
    ) seed(SequenceType, Prefix)
    WHERE COALESCE(h.IsDeleted, 0) = 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.HotelNumberSequences existing
          WHERE existing.HotelId = h.HotelId
            AND existing.SequenceType = seed.SequenceType
      );
END
GO

IF OBJECT_ID(N'dbo.Hotels', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.LinenItemCategories', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.LinenItems', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.LinenLocations', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.LaundryProviders', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.LinenParLevels', N'U') IS NOT NULL
BEGIN
    DECLARE @StandardLinenCategories TABLE
    (
        CategoryCode NVARCHAR(30) NOT NULL PRIMARY KEY,
        CategoryName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NULL
    );

    INSERT INTO @StandardLinenCategories (CategoryCode, CategoryName, Description)
    VALUES
        (N'BEDDING', N'Bedding', N'Room bedding, covers, protectors, and blankets.'),
        (N'BATH', N'Bath Linen', N'Guest towels, mats, and bathroom linen.'),
        (N'FNB', N'Food & Beverage Linen', N'Restaurant, banquet, and service linen.'),
        (N'HOUSEKEEPING', N'Housekeeping Linen', N'Operational linen and reusable staff linen.'),
        (N'POOL_SPA', N'Pool & Spa Linen', N'Pool, wellness, and spa linen.');

    INSERT INTO dbo.LinenItemCategories (LinenItemCategoryId, HotelId, CategoryCode, CategoryName, Description, Status, CreatedBy)
    SELECT NEWID(), h.HotelId, seed.CategoryCode, seed.CategoryName, seed.Description, N'Active', NULL
    FROM dbo.Hotels h
    CROSS JOIN @StandardLinenCategories seed
    WHERE COALESCE(h.IsDeleted, 0) = 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.LinenItemCategories existing
          WHERE existing.HotelId = h.HotelId
            AND existing.CategoryCode = seed.CategoryCode
      );

    DECLARE @StandardLinenItems TABLE
    (
        CategoryCode NVARCHAR(30) NOT NULL,
        ItemCode NVARCHAR(40) NOT NULL,
        ItemName NVARCHAR(200) NOT NULL,
        UnitOfMeasure NVARCHAR(30) NOT NULL,
        StandardIssueQty DECIMAL(18,3) NULL,
        ReplacementCost DECIMAL(18,2) NOT NULL,
        ExpectedLifeCycles INT NULL,
        Reusable BIT NOT NULL,
        TrackSerialNumber BIT NOT NULL,
        PRIMARY KEY (ItemCode)
    );

    INSERT INTO @StandardLinenItems
        (CategoryCode, ItemCode, ItemName, UnitOfMeasure, StandardIssueQty, ReplacementCost, ExpectedLifeCycles, Reusable, TrackSerialNumber)
    VALUES
        (N'BEDDING', N'BED-SHEET-Q', N'Queen Bed Sheet', N'Piece', 1, 850.00, 120, 1, 0),
        (N'BEDDING', N'BED-SHEET-K', N'King Bed Sheet', N'Piece', 1, 950.00, 120, 1, 0),
        (N'BEDDING', N'PILLOW-COVER', N'Pillow Cover', N'Piece', 2, 180.00, 100, 1, 0),
        (N'BEDDING', N'DUVET-COVER', N'Duvet Cover', N'Piece', 1, 1200.00, 100, 1, 0),
        (N'BEDDING', N'BLANKET', N'Blanket', N'Piece', 1, 1800.00, 80, 1, 0),
        (N'BEDDING', N'MATTRESS-PRO', N'Mattress Protector', N'Piece', 1, 900.00, 80, 1, 0),
        (N'BATH', N'BATH-TOWEL', N'Bath Towel', N'Piece', 1, 450.00, 100, 1, 0),
        (N'BATH', N'HAND-TOWEL', N'Hand Towel', N'Piece', 1, 180.00, 90, 1, 0),
        (N'BATH', N'FACE-TOWEL', N'Face Towel', N'Piece', 1, 120.00, 90, 1, 0),
        (N'BATH', N'BATH-MAT', N'Bath Mat', N'Piece', 1, 220.00, 80, 1, 0),
        (N'POOL_SPA', N'POOL-TOWEL', N'Pool Towel', N'Piece', 1, 550.00, 100, 1, 0),
        (N'FNB', N'TABLE-CLOTH', N'Table Cloth', N'Piece', 1, 700.00, 80, 1, 0),
        (N'FNB', N'TABLE-NAPKIN', N'Table Napkin', N'Piece', 4, 90.00, 80, 1, 0),
        (N'FNB', N'TABLE-RUNNER', N'Table Runner', N'Piece', 1, 350.00, 80, 1, 0),
        (N'HOUSEKEEPING', N'HK-UNIFORM', N'Housekeeping Uniform Set', N'Set', 1, 1200.00, 120, 1, 0),
        (N'HOUSEKEEPING', N'LAUNDRY-APRON', N'Laundry Apron', N'Piece', 1, 350.00, 120, 1, 0);

    INSERT INTO dbo.LinenItems
        (LinenItemId, HotelId, LinenItemCategoryId, ItemCode, ItemName, UnitOfMeasure, StandardIssueQty, ReplacementCost, ExpectedLifeCycles, Reusable, TrackSerialNumber, Status, CreatedBy)
    SELECT NEWID(), h.HotelId, category.LinenItemCategoryId, seed.ItemCode, seed.ItemName, seed.UnitOfMeasure,
           seed.StandardIssueQty, seed.ReplacementCost, seed.ExpectedLifeCycles, seed.Reusable, seed.TrackSerialNumber, N'Active', NULL
    FROM dbo.Hotels h
    JOIN dbo.LinenItemCategories category
      ON category.HotelId = h.HotelId
    JOIN @StandardLinenItems seed
      ON seed.CategoryCode = category.CategoryCode
    WHERE COALESCE(h.IsDeleted, 0) = 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.LinenItems existing
          WHERE existing.HotelId = h.HotelId
            AND existing.ItemCode = seed.ItemCode
      );

    DECLARE @StandardLinenLocations TABLE
    (
        LocationCode NVARCHAR(40) NOT NULL PRIMARY KEY,
        LocationName NVARCHAR(200) NOT NULL,
        LocationType NVARCHAR(30) NOT NULL,
        IsStockHolding BIT NOT NULL
    );

    INSERT INTO @StandardLinenLocations (LocationCode, LocationName, LocationType, IsStockHolding)
    VALUES
        (N'MAIN-LINEN', N'Main Linen Store', N'MainStore', 1),
        (N'FLOOR-PANTRY', N'Floor Pantry', N'FloorPantry', 1),
        (N'DIRTY-LINEN', N'Dirty Linen Collection Room', N'DirtyCollection', 1),
        (N'INHOUSE-LAUNDRY', N'In-house Laundry', N'InternalLaundry', 1),
        (N'EXTERNAL-LAUNDRY', N'External Laundry Dispatch', N'ExternalLaundry', 1),
        (N'DAMAGED-LINEN', N'Damaged Linen Store', N'DamagedStore', 1),
        (N'LOST-WRITEOFF', N'Lost / Write-off Linen', N'LostWriteOff', 1);

    INSERT INTO dbo.LinenLocations
        (LinenLocationId, HotelId, LocationCode, LocationName, LocationType, RoomId, FloorId, VendorId, IsStockHolding, Status, CreatedBy)
    SELECT NEWID(), h.HotelId, seed.LocationCode, seed.LocationName, seed.LocationType, NULL, NULL, NULL, seed.IsStockHolding, N'Active', NULL
    FROM dbo.Hotels h
    CROSS JOIN @StandardLinenLocations seed
    WHERE COALESCE(h.IsDeleted, 0) = 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.LinenLocations existing
          WHERE existing.HotelId = h.HotelId
            AND existing.LocationCode = seed.LocationCode
      );

    DECLARE @StandardLaundryProviders TABLE
    (
        ProviderName NVARCHAR(200) NOT NULL PRIMARY KEY,
        LaundryType NVARCHAR(30) NOT NULL,
        LocationCode NVARCHAR(40) NOT NULL
    );

    INSERT INTO @StandardLaundryProviders (ProviderName, LaundryType, LocationCode)
    VALUES
        (N'In-house Laundry', N'Internal', N'INHOUSE-LAUNDRY'),
        (N'Preferred External Laundry', N'ExternalVendor', N'EXTERNAL-LAUNDRY');

    INSERT INTO dbo.LaundryProviders
        (LaundryProviderId, HotelId, ProviderName, LaundryType, VendorId, LocationId, Status, CreatedBy)
    SELECT NEWID(), h.HotelId, seed.ProviderName, seed.LaundryType, NULL, location.LinenLocationId, N'Active', NULL
    FROM dbo.Hotels h
    JOIN @StandardLaundryProviders seed
      ON 1 = 1
    JOIN dbo.LinenLocations location
      ON location.HotelId = h.HotelId
     AND location.LocationCode = seed.LocationCode
    WHERE COALESCE(h.IsDeleted, 0) = 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.LaundryProviders existing
          WHERE existing.HotelId = h.HotelId
            AND existing.ProviderName = seed.ProviderName
      );

    DECLARE @StandardMainStorePars TABLE
    (
        ItemCode NVARCHAR(40) NOT NULL PRIMARY KEY,
        MinimumStockQty DECIMAL(18,3) NOT NULL,
        MaximumStockQty DECIMAL(18,3) NULL,
        ReorderQty DECIMAL(18,3) NULL
    );

    INSERT INTO @StandardMainStorePars (ItemCode, MinimumStockQty, MaximumStockQty, ReorderQty)
    VALUES
        (N'BED-SHEET-Q', 24, 120, 48),
        (N'BED-SHEET-K', 24, 120, 48),
        (N'PILLOW-COVER', 48, 240, 96),
        (N'DUVET-COVER', 12, 80, 24),
        (N'BLANKET', 8, 48, 12),
        (N'MATTRESS-PRO', 12, 60, 24),
        (N'BATH-TOWEL', 48, 240, 96),
        (N'HAND-TOWEL', 48, 240, 96),
        (N'FACE-TOWEL', 48, 240, 96),
        (N'BATH-MAT', 24, 120, 48),
        (N'POOL-TOWEL', 24, 120, 48),
        (N'TABLE-CLOTH', 12, 80, 24),
        (N'TABLE-NAPKIN', 100, 500, 200),
        (N'TABLE-RUNNER', 12, 80, 24),
        (N'HK-UNIFORM', 8, 48, 12),
        (N'LAUNDRY-APRON', 6, 36, 12);

    INSERT INTO dbo.LinenParLevels
        (LinenParLevelId, HotelId, LinenLocationId, LinenItemId, MinimumStockQty, MaximumStockQty, ReorderQty, Status, CreatedBy)
    SELECT NEWID(), h.HotelId, location.LinenLocationId, item.LinenItemId, seed.MinimumStockQty, seed.MaximumStockQty, seed.ReorderQty, N'Active', NULL
    FROM dbo.Hotels h
    JOIN dbo.LinenLocations location
      ON location.HotelId = h.HotelId
     AND location.LocationCode = N'MAIN-LINEN'
    JOIN dbo.LinenItems item
      ON item.HotelId = h.HotelId
    JOIN @StandardMainStorePars seed
      ON seed.ItemCode = item.ItemCode
    WHERE COALESCE(h.IsDeleted, 0) = 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.LinenParLevels existing
          WHERE existing.HotelId = h.HotelId
            AND existing.LinenLocationId = location.LinenLocationId
            AND existing.LinenItemId = item.LinenItemId
      );
END
GO
