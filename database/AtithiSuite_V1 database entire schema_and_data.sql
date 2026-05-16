USE [master]
GO
/****** Object:  Database [AtithiSuite_V1]    Script Date: 10/05/2026 1:26:05 PM ******/
CREATE DATABASE [AtithiSuite_V1]
 CONTAINMENT = NONE
 ON  PRIMARY 
( NAME = N'AtithiSuite_V1', FILENAME = N'C:\Program Files\Microsoft SQL Server\MSSQL17.MSSQLSERVER\MSSQL\DATA\AtithiSuite_V1.mdf' , SIZE = 73728KB , MAXSIZE = UNLIMITED, FILEGROWTH = 65536KB )
 LOG ON 
( NAME = N'AtithiSuite_V1_log', FILENAME = N'C:\Program Files\Microsoft SQL Server\MSSQL17.MSSQLSERVER\MSSQL\DATA\AtithiSuite_V1_log.ldf' , SIZE = 8192KB , MAXSIZE = 2048GB , FILEGROWTH = 65536KB )
 WITH CATALOG_COLLATION = DATABASE_DEFAULT, LEDGER = OFF
GO
ALTER DATABASE [AtithiSuite_V1] SET COMPATIBILITY_LEVEL = 170
GO
IF (1 = FULLTEXTSERVICEPROPERTY('IsFullTextInstalled'))
begin
EXEC [AtithiSuite_V1].[dbo].[sp_fulltext_database] @action = 'enable'
end
GO
ALTER DATABASE [AtithiSuite_V1] SET ANSI_NULL_DEFAULT OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET ANSI_NULLS OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET ANSI_PADDING OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET ANSI_WARNINGS OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET ARITHABORT OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET AUTO_CLOSE OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET AUTO_SHRINK OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET AUTO_UPDATE_STATISTICS ON 
GO
ALTER DATABASE [AtithiSuite_V1] SET CURSOR_CLOSE_ON_COMMIT OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET CURSOR_DEFAULT  GLOBAL 
GO
ALTER DATABASE [AtithiSuite_V1] SET CONCAT_NULL_YIELDS_NULL OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET NUMERIC_ROUNDABORT OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET QUOTED_IDENTIFIER OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET RECURSIVE_TRIGGERS OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET  DISABLE_BROKER 
GO
ALTER DATABASE [AtithiSuite_V1] SET AUTO_UPDATE_STATISTICS_ASYNC OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET DATE_CORRELATION_OPTIMIZATION OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET TRUSTWORTHY OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET ALLOW_SNAPSHOT_ISOLATION OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET PARAMETERIZATION SIMPLE 
GO
ALTER DATABASE [AtithiSuite_V1] SET READ_COMMITTED_SNAPSHOT OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET HONOR_BROKER_PRIORITY OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET RECOVERY FULL 
GO
ALTER DATABASE [AtithiSuite_V1] SET  MULTI_USER 
GO
ALTER DATABASE [AtithiSuite_V1] SET PAGE_VERIFY CHECKSUM  
GO
ALTER DATABASE [AtithiSuite_V1] SET DB_CHAINING OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET FILESTREAM( NON_TRANSACTED_ACCESS = OFF ) 
GO
ALTER DATABASE [AtithiSuite_V1] SET TARGET_RECOVERY_TIME = 60 SECONDS 
GO
ALTER DATABASE [AtithiSuite_V1] SET DELAYED_DURABILITY = DISABLED 
GO
ALTER DATABASE [AtithiSuite_V1] SET OPTIMIZED_LOCKING = OFF 
GO
ALTER DATABASE [AtithiSuite_V1] SET ACCELERATED_DATABASE_RECOVERY = OFF  
GO
ALTER DATABASE [AtithiSuite_V1] SET QUERY_STORE = ON
GO
ALTER DATABASE [AtithiSuite_V1] SET QUERY_STORE (OPERATION_MODE = READ_WRITE, CLEANUP_POLICY = (STALE_QUERY_THRESHOLD_DAYS = 30), DATA_FLUSH_INTERVAL_SECONDS = 900, INTERVAL_LENGTH_MINUTES = 60, MAX_STORAGE_SIZE_MB = 1000, QUERY_CAPTURE_MODE = AUTO, SIZE_BASED_CLEANUP_MODE = AUTO, MAX_PLANS_PER_QUERY = 200, WAIT_STATS_CAPTURE_MODE = ON)
GO
USE [AtithiSuite_V1]
GO
/****** Object:  UserDefinedTableType [dbo].[BookingDailyRateInput]    Updated for New Reservation / Booking ******/
CREATE TYPE [dbo].[BookingDailyRateInput] AS TABLE(
    [LineNumber] [int] NOT NULL,
    [StayDate] [date] NOT NULL,
    [RoomRate] [decimal](18, 2) NOT NULL,
    [ExtraAdultRate] [decimal](18, 2) NOT NULL,
    [ExtraChildRate] [decimal](18, 2) NOT NULL,
    [ExtraBedRate] [decimal](18, 2) NOT NULL,
    [DiscountAmount] [decimal](18, 2) NOT NULL,
    [TaxProfileId] [int] NULL,
    [TaxPercentage] [decimal](7, 4) NOT NULL,
    [TaxAmount] [decimal](18, 2) NOT NULL,
    [TotalAmount] [decimal](18, 2) NOT NULL
)
GO
/****** Object:  UserDefinedTableType [dbo].[BookingGuestInput]    Updated for New Reservation / Booking ******/
CREATE TYPE [dbo].[BookingGuestInput] AS TABLE(
    [GuestInputId] [int] NOT NULL,
    [GuestId] [uniqueidentifier] NULL,
    [GuestTypeId] [int] NOT NULL,
    [GuestCategoryId] [int] NULL,
    [RoomLineNumber] [int] NULL,
    [IsPrimaryGuest] [bit] NOT NULL,
    [IsBooker] [bit] NOT NULL,
    [IsPayer] [bit] NOT NULL,
    [AgeAtCheckIn] [int] NULL,
    [IdentityVerified] [bit] NOT NULL,
    [FirstName] [nvarchar](100) NOT NULL,
    [LastName] [nvarchar](100) NULL,
    [Gender] [nvarchar](20) NULL,
    [DateOfBirth] [date] NULL,
    [MobileNumber] [nvarchar](30) NULL,
    [Email] [nvarchar](254) NULL,
    [Nationality] [nvarchar](100) NULL,
    [AddressLine] [nvarchar](1000) NULL,
    [City] [nvarchar](100) NULL,
    [State] [nvarchar](100) NULL,
    [Country] [nvarchar](100) NULL,
    [PostalCode] [nvarchar](20) NULL,
    [IsVip] [bit] NOT NULL,
    [Preferences] [nvarchar](1000) NULL,
    [Remarks] [nvarchar](1000) NULL
)
GO
/****** Object:  UserDefinedTableType [dbo].[GuestDocumentInput]    Updated for New Reservation / Booking ******/
CREATE TYPE [dbo].[GuestDocumentInput] AS TABLE(
    [GuestInputId] [int] NOT NULL,
    [GuestId] [uniqueidentifier] NULL,
    [DocumentTypeId] [int] NOT NULL,
    [DocumentNumber] [nvarchar](100) NOT NULL,
    [IssuingCountry] [nvarchar](100) NULL,
    [IssueDate] [date] NULL,
    [ExpiryDate] [date] NULL,
    [FileName] [nvarchar](255) NULL,
    [FileUrl] [nvarchar](1000) NULL,
    [FileStoragePath] [nvarchar](1000) NULL,
    [IsVerified] [bit] NOT NULL,
    [VerifiedBy] [uniqueidentifier] NULL,
    [VerifiedOnUtc] [datetime2](7) NULL
)
GO
/****** Object:  UserDefinedTableType [dbo].[BookingPaymentInput]    Updated for New Reservation / Booking ******/
CREATE TYPE [dbo].[BookingPaymentInput] AS TABLE(
    [PaymentMethodId] [int] NULL,
    [PaymentType] [nvarchar](30) NOT NULL,
    [PaymentDirection] [nvarchar](10) NOT NULL,
    [PaymentAmount] [decimal](18, 2) NOT NULL,
    [CurrencyCode] [char](3) NOT NULL,
    [PaymentStatus] [nvarchar](30) NOT NULL,
    [PaymentMode] [nvarchar](30) NOT NULL,
    [ReceiptNumber] [nvarchar](50) NULL,
    [TransactionReference] [nvarchar](150) NULL,
    [GatewayTransactionId] [nvarchar](150) NULL,
    [PaidOnUtc] [datetime2](7) NULL,
    [Remarks] [nvarchar](500) NULL
)
GO
/****** Object:  UserDefinedTableType [dbo].[BookingRoomLineInput]    Updated for New Reservation / Booking ******/
CREATE TYPE [dbo].[BookingRoomLineInput] AS TABLE(
    [LineNumber] [int] NOT NULL,
    [RoomTypeId] [uniqueidentifier] NOT NULL,
    [RatePlanId] [uniqueidentifier] NOT NULL,
    [RoomTypeNameSnapshot] [nvarchar](150) NULL,
    [RatePlanNameSnapshot] [nvarchar](150) NULL,
    [NumberOfRooms] [int] NOT NULL,
    [Adults] [int] NOT NULL,
    [Children] [int] NOT NULL,
    [ExtraBedRequired] [bit] NOT NULL,
    [ExtraBedCount] [int] NOT NULL,
    [RoomPreference] [nvarchar](250) NULL,
    [BaseAmount] [decimal](18, 2) NOT NULL,
    [ExtraAdultAmount] [decimal](18, 2) NOT NULL,
    [ExtraChildAmount] [decimal](18, 2) NOT NULL,
    [ExtraBedAmount] [decimal](18, 2) NOT NULL,
    [DiscountAmount] [decimal](18, 2) NOT NULL,
    [TaxAmount] [decimal](18, 2) NOT NULL,
    [LineTotalAmount] [decimal](18, 2) NOT NULL
)
GO
/****** Object:  Table [dbo].[RoomInventories]    Script Date: 10/05/2026 1:26:05 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomInventories](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[RoomTypeId] [uniqueidentifier] NOT NULL,
	[InventoryDate] [date] NOT NULL,
	[TotalRooms] [int] NOT NULL,
	[BookedRooms] [int] NOT NULL,
	[BlockedRooms] [int] NOT NULL,
	[AvailableRooms]  AS (([TotalRooms]-[BookedRooms])-[BlockedRooms]) PERSISTED,
	[StopSell] [bit] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
	[Remarks] [nvarchar](20) NULL,
 CONSTRAINT [PK_RoomInventories] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  View [dbo].[RoomInventoryCalendar]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
 CREATE VIEW [dbo].[RoomInventoryCalendar] AS
    SELECT Id, HotelId, RoomTypeId, InventoryDate, TotalRooms, BookedRooms, BlockedRooms,
           StopSell, Status, CreatedOnUtc, ModifiedOnUtc
    FROM dbo.RoomInventories;
GO
/****** Object:  Table [dbo].[Amenities]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Amenities](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[AmenityCode] [nvarchar](40) NOT NULL,
	[AmenityName] [nvarchar](150) NOT NULL,
	[AmenityCategoryId] [int] NULL,
	[AmenityLevel] [nvarchar](20) NOT NULL,
	[Icon] [nvarchar](100) NULL,
	[Description] [nvarchar](500) NULL,
	[IsChargeable] [bit] NOT NULL,
	[DefaultChargeAmount] [decimal](18, 2) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_Amenities] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AmenityCategories]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AmenityCategories](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[CategoryCode] [nvarchar](30) NOT NULL,
	[CategoryName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_AmenityCategories] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BedTypes]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BedTypes](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[BedTypeCode] [nvarchar](30) NOT NULL,
	[BedTypeName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [bigint] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [bigint] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedBy] [bigint] NULL,
	[DeletedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_BedTypes] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BookingDailyRates]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BookingDailyRates](
	[BookingDailyRateId] [uniqueidentifier] NOT NULL,
	[BookingId] [uniqueidentifier] NOT NULL,
	[BookingRoomLineId] [uniqueidentifier] NOT NULL,
	[RateDate] [date] NOT NULL,
	[BaseRate] [decimal](18, 2) NOT NULL,
	[RoomCharge] [decimal](18, 2) NOT NULL,
	[ExtraAdultAmount] [decimal](18, 2) NOT NULL,
	[ExtraChildAmount] [decimal](18, 2) NOT NULL,
	[ExtraBedAmount] [decimal](18, 2) NOT NULL,
	[DiscountAmount] [decimal](18, 2) NOT NULL,
	[TaxProfileId] [int] NULL,
	[TaxAmount] [decimal](18, 2) NOT NULL,
	[TotalAmount] [decimal](18, 2) NOT NULL,
 CONSTRAINT [PK_BookingDailyRates] PRIMARY KEY CLUSTERED 
(
	[BookingDailyRateId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BookingGuests]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BookingGuests](
	[BookingGuestId] [uniqueidentifier] NOT NULL,
	[BookingId] [uniqueidentifier] NOT NULL,
	[BookingRoomLineId] [uniqueidentifier] NOT NULL,
	[GuestId] [uniqueidentifier] NOT NULL,
	[IsPrimary] [bit] NOT NULL,
 CONSTRAINT [PK_BookingGuests] PRIMARY KEY CLUSTERED 
(
	[BookingGuestId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BookingPayments]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BookingPayments](
	[BookingPaymentId] [uniqueidentifier] NOT NULL,
	[BookingId] [uniqueidentifier] NOT NULL,
	[PaymentMethodId] [int] NULL,
	[PaymentStatus] [nvarchar](20) NOT NULL,
	[Amount] [decimal](18, 2) NOT NULL,
	[TransactionReference] [nvarchar](200) NULL,
	[PaidOnUtc] [datetime2](7) NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_BookingPayments] PRIMARY KEY CLUSTERED 
(
	[BookingPaymentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BookingRoomLines]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BookingRoomLines](
	[BookingRoomLineId] [uniqueidentifier] NOT NULL,
	[BookingId] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[RoomTypeId] [uniqueidentifier] NOT NULL,
	[RatePlanId] [uniqueidentifier] NOT NULL,
	[RoomId] [uniqueidentifier] NULL,
	[Rooms] [int] NOT NULL,
	[Adults] [int] NOT NULL,
	[Children] [int] NOT NULL,
	[ExtraBeds] [int] NOT NULL,
	[LineTotalAmount] [decimal](18, 2) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_BookingRoomLines] PRIMARY KEY CLUSTERED 
(
	[BookingRoomLineId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BookingRooms]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BookingRooms](
	[BookingRoomId] [uniqueidentifier] NOT NULL,
	[BookingId] [uniqueidentifier] NOT NULL,
	[RoomId] [uniqueidentifier] NOT NULL,
	[PricePerNight] [decimal](18, 2) NOT NULL,
 CONSTRAINT [PK_BookingRooms] PRIMARY KEY CLUSTERED 
(
	[BookingRoomId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Bookings]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Bookings](
	[BookingId] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[UserId] [uniqueidentifier] NOT NULL,
	[CheckInDate] [date] NOT NULL,
	[CheckOutDate] [date] NOT NULL,
	[BookingStatus] [nvarchar](30) NOT NULL,
	[BaseAmount] [decimal](18, 2) NOT NULL,
	[GstAmount] [decimal](18, 2) NOT NULL,
	[TotalAmount] [decimal](18, 2) NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[BookingNumber] [nvarchar](50) NULL,
	[CustomerId] [uniqueidentifier] NULL,
	[CurrencyCode] [nvarchar](10) NULL,
	[RoomCharges] [decimal](18, 2) NULL,
	[ExtraAdultAmount] [decimal](18, 2) NULL,
	[ExtraChildAmount] [decimal](18, 2) NULL,
	[ExtraBedAmount] [decimal](18, 2) NULL,
	[DiscountAmount] [decimal](18, 2) NULL,
	[TaxAmount] [decimal](18, 2) NULL,
	[GrandTotalAmount] [decimal](18, 2) NULL,
	[AdvanceRequiredAmount] [decimal](18, 2) NULL,
	[BalanceAmount] [decimal](18, 2) NULL,
	[AmountPaid] [decimal](18, 2) NOT NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
 CONSTRAINT [PK_Bookings] PRIMARY KEY CLUSTERED 
(
	[BookingId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BookingSources]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BookingSources](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[BookingSourceCode] [nvarchar](30) NOT NULL,
	[BookingSourceName] [nvarchar](100) NOT NULL,
	[SourceType] [nvarchar](30) NOT NULL,
	[CommissionApplicable] [bit] NOT NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[IsDeleted] [bit] NOT NULL,
	[DefaultCommissionType] [nvarchar](20) NULL,
	[DefaultCommissionValue] [decimal](18, 2) NULL,
	[ExternalSourceCode] [nvarchar](100) NULL,
 CONSTRAINT [PK_BookingSources] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BookingStatusHistories]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BookingStatusHistories](
	[BookingStatusHistoryId] [uniqueidentifier] NOT NULL,
	[BookingId] [uniqueidentifier] NOT NULL,
	[FromStatus] [nvarchar](20) NULL,
	[ToStatus] [nvarchar](20) NOT NULL,
	[ChangedOnUtc] [datetime2](7) NOT NULL,
	[ChangedBy] [uniqueidentifier] NULL,
	[Remarks] [nvarchar](500) NULL,
 CONSTRAINT [PK_BookingStatusHistories] PRIMARY KEY CLUSTERED 
(
	[BookingStatusHistoryId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Buildings]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Buildings](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[BuildingCode] [nvarchar](30) NOT NULL,
	[BuildingName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedBy] [uniqueidentifier] NULL,
	[DeletedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_Buildings] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CancellationPolicies]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CancellationPolicies](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[PolicyCode] [nvarchar](30) NOT NULL,
	[PolicyName] [nvarchar](150) NOT NULL,
	[Description] [nvarchar](1000) NULL,
	[FreeCancellationBeforeHours] [int] NOT NULL,
	[CancellationChargeType] [nvarchar](30) NOT NULL,
	[CancellationChargeValue] [decimal](18, 2) NOT NULL,
	[NoShowChargeType] [nvarchar](30) NOT NULL,
	[NoShowChargeValue] [decimal](18, 2) NOT NULL,
	[RefundAllowed] [bit] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[PolicyType] [nvarchar](150) NULL,
	[DisplayOrder] [int] NULL,
 CONSTRAINT [PK_CancellationPolicies] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CorporateCustomers]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CorporateCustomers](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[CorporateCode] [nvarchar](30) NOT NULL,
	[CompanyName] [nvarchar](200) NOT NULL,
	[ContactPersonName] [nvarchar](150) NULL,
	[Email] [nvarchar](254) NULL,
	[Phone] [nvarchar](30) NULL,
	[BillingAddress] [nvarchar](1000) NULL,
	[TaxRegistrationNumber] [nvarchar](80) NULL,
	[CreditLimit] [decimal](18, 2) NULL,
	[PaymentTermsDays] [int] NULL,
	[ContractRatePlanId] [uniqueidentifier] NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[RowVersion] [timestamp] NOT NULL,
	[Remarks] [nvarchar](80) NULL,
 CONSTRAINT [PK_CorporateCustomers] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Currencies]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Currencies](
	[CurrencyCode] [nvarchar](10) NOT NULL,
	[CurrencyName] [nvarchar](100) NOT NULL,
	[Symbol] [nvarchar](10) NOT NULL,
	[DecimalPlaces] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
 CONSTRAINT [PK_Currencies] PRIMARY KEY CLUSTERED 
(
	[CurrencyCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CurrentThemeSelections]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CurrentThemeSelections](
	[Id] [int] NOT NULL,
	[ThemeId] [uniqueidentifier] NOT NULL,
	[SelectedBy] [uniqueidentifier] NULL,
	[SelectedOnUtc] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_CurrentThemeSelections] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Customers]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Customers](
	[CustomerId] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[FirstName] [nvarchar](100) NOT NULL,
	[LastName] [nvarchar](100) NULL,
	[Phone] [nvarchar](30) NULL,
	[Email] [nvarchar](256) NULL,
	[IdProofType] [nvarchar](50) NULL,
	[IdProofNumber] [nvarchar](100) NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_Customers] PRIMARY KEY CLUSTERED 
(
	[CustomerId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CustomerTypes]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CustomerTypes](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[CustomerTypeCode] [nvarchar](30) NOT NULL,
	[CustomerTypeName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_CustomerTypes] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[DocumentTypes]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DocumentTypes](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[DocumentTypeCode] [nvarchar](30) NOT NULL,
	[DocumentTypeName] [nvarchar](100) NOT NULL,
	[Country] [nvarchar](100) NULL,
	[IsMandatory] [bit] NOT NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_DocumentTypes] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Floors]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Floors](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[BuildingId] [bigint] NOT NULL,
	[FloorCode] [nvarchar](30) NOT NULL,
	[FloorName] [nvarchar](100) NOT NULL,
	[FloorNumber] [int] NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedBy] [uniqueidentifier] NULL,
	[DeletedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_Floors] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[GuestCategories]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[GuestCategories](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[GuestCategoryCode] [nvarchar](30) NOT NULL,
	[GuestCategoryName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_GuestCategories] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Guests]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Guests](
	[GuestId] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[FirstName] [nvarchar](100) NOT NULL,
	[LastName] [nvarchar](100) NULL,
	[Age] [int] NULL,
	[Gender] [nvarchar](20) NULL,
	[Phone] [nvarchar](30) NULL,
	[Email] [nvarchar](256) NULL,
	[IdProofType] [nvarchar](50) NULL,
	[IdProofNumber] [nvarchar](100) NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_Guests] PRIMARY KEY CLUSTERED 
(
	[GuestId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[GuestTypes]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[GuestTypes](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[GuestTypeCode] [nvarchar](30) NOT NULL,
	[GuestTypeName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_GuestTypes] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelAddresses]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelAddresses](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[AddressType] [nvarchar](30) NOT NULL,
	[AddressLine1] [nvarchar](300) NULL,
	[AddressLine2] [nvarchar](300) NULL,
	[Landmark] [nvarchar](200) NULL,
	[City] [nvarchar](100) NULL,
	[State] [nvarchar](100) NULL,
	[Country] [nvarchar](100) NULL,
	[PostalCode] [nvarchar](20) NULL,
	[Latitude] [decimal](10, 7) NULL,
	[Longitude] [decimal](10, 7) NULL,
	[MapUrl] [nvarchar](1000) NULL,
	[IsPrimary] [bit] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_HotelAddresses] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelAmenities]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelAmenities](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[AmenityId] [int] NOT NULL,
	[IsAvailable] [bit] NOT NULL,
	[IsFree] [bit] NOT NULL,
	[ChargeAmount] [decimal](18, 2) NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_HotelAmenities] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelBillingSettings]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelBillingSettings](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[DefaultPaymentMethodId] [int] NULL,
	[TaxApplicable] [bit] NOT NULL,
	[DefaultTaxProfileId] [int] NULL,
	[AdvancePaymentRequired] [bit] NOT NULL,
	[DefaultAdvancePercentage] [decimal](18, 2) NULL,
	[AllowPayAtHotel] [bit] NOT NULL,
	[AllowOnlinePayment] [bit] NOT NULL,
	[AllowPartialPayment] [bit] NOT NULL,
	[InvoiceFooterText] [nvarchar](1000) NULL,
	[ReceiptFooterText] [nvarchar](1000) NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
 CONSTRAINT [PK_HotelBillingSettings] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelBookingPolicySettings]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelBookingPolicySettings](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[IdProofRequired] [bit] NOT NULL,
	[IdProofRequiredAt] [nvarchar](20) NOT NULL,
	[MinimumGuestAge] [int] NOT NULL,
	[ChildrenAllowed] [bit] NOT NULL,
	[ChildAgeLimit] [int] NULL,
	[PetsAllowed] [bit] NOT NULL,
	[SmokingAllowed] [bit] NOT NULL,
	[UnmarriedCouplesAllowed] [bit] NOT NULL,
	[LocalIdAllowed] [bit] NOT NULL,
	[DefaultCancellationPolicyId] [int] NULL,
	[DefaultNoShowPolicyId] [int] NULL,
	[TermsAndConditions] [nvarchar](max) NULL,
	[PrivacyPolicyText] [nvarchar](max) NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
 CONSTRAINT [PK_HotelBookingPolicySettings] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelContacts]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelContacts](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[ContactType] [nvarchar](40) NOT NULL,
	[ContactValue] [nvarchar](300) NOT NULL,
	[ContactPersonName] [nvarchar](150) NULL,
	[Department] [nvarchar](100) NULL,
	[IsPrimary] [bit] NOT NULL,
	[IsVerified] [bit] NOT NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_HotelContacts] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelDepartments]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelDepartments](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[DepartmentCode] [nvarchar](30) NOT NULL,
	[DepartmentName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_HotelDepartments] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelIntegrationSettings]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelIntegrationSettings](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[IntegrationType] [nvarchar](40) NOT NULL,
	[ProviderName] [nvarchar](100) NOT NULL,
	[ExternalHotelCode] [nvarchar](100) NULL,
	[ApiBaseUrl] [nvarchar](1000) NULL,
	[ApiKeyReference] [nvarchar](250) NULL,
	[SecretReference] [nvarchar](250) NULL,
	[WebhookUrl] [nvarchar](1000) NULL,
	[Environment] [nvarchar](20) NOT NULL,
	[IsEnabled] [bit] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
 CONSTRAINT [PK_HotelIntegrationSettings] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelMediaAssets]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelMediaAssets](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[AssetType] [nvarchar](30) NOT NULL,
	[FileName] [nvarchar](255) NULL,
	[FileUrl] [nvarchar](1000) NULL,
	[FileStoragePath] [nvarchar](1000) NULL,
	[ContentType] [nvarchar](100) NULL,
	[FileSizeInBytes] [bigint] NULL,
	[AltText] [nvarchar](250) NULL,
	[DisplayOrder] [int] NOT NULL,
	[IsPrimary] [bit] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_HotelMediaAssets] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelNotificationSettings]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelNotificationSettings](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[SendBookingConfirmationEmail] [bit] NOT NULL,
	[SendBookingConfirmationSms] [bit] NOT NULL,
	[SendBookingConfirmationWhatsApp] [bit] NOT NULL,
	[SendCheckInReminder] [bit] NOT NULL,
	[SendCheckoutReminder] [bit] NOT NULL,
	[SendCancellationNotification] [bit] NOT NULL,
	[SenderEmailName] [nvarchar](150) NULL,
	[ReplyToEmail] [nvarchar](254) NULL,
	[SmsSenderId] [nvarchar](30) NULL,
	[WhatsAppBusinessNumber] [nvarchar](30) NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
 CONSTRAINT [PK_HotelNotificationSettings] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelNumberSequences]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelNumberSequences](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[SequenceType] [nvarchar](30) NOT NULL,
	[Prefix] [nvarchar](20) NULL,
	[Suffix] [nvarchar](20) NULL,
	[StartingNumber] [bigint] NOT NULL,
	[CurrentNumber] [bigint] NOT NULL,
	[NumberLength] [int] NOT NULL,
	[ResetFrequency] [nvarchar](20) NOT NULL,
	[LastResetDate] [date] NULL,
	[FormatPreview] [nvarchar](100) NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_HotelNumberSequences] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelOperationalSettings]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelOperationalSettings](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[DefaultCheckInTime] [time](7) NOT NULL,
	[DefaultCheckoutTime] [time](7) NOT NULL,
	[EarlyCheckInAllowed] [bit] NOT NULL,
	[LateCheckoutAllowed] [bit] NOT NULL,
	[MinimumBookingNights] [int] NOT NULL,
	[MaximumBookingNights] [int] NULL,
	[AdvanceBookingDays] [int] NULL,
	[SameDayBookingAllowed] [bit] NOT NULL,
	[AutoRoomAssignment] [bit] NOT NULL,
	[OverbookingAllowed] [bit] NOT NULL,
	[HousekeepingRequiredBeforeCheckIn] [bit] NOT NULL,
	[DefaultRoomStatusOnCheckout] [nvarchar](30) NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_HotelOperationalSettings] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Hotels]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Hotels](
	[HotelId] [uniqueidentifier] NOT NULL,
	[OwnerId] [uniqueidentifier] NOT NULL,
	[HotelCode] [nvarchar](30) NOT NULL,
	[HotelName] [nvarchar](200) NOT NULL,
	[LegalName] [nvarchar](250) NULL,
	[PropertyTypeId] [int] NULL,
	[Description] [nvarchar](max) NULL,
	[StarRating] [tinyint] NULL,
	[EstablishedYear] [int] NULL,
	[DefaultCurrencyCode] [nvarchar](10) NOT NULL,
	[TimeZoneId] [int] NULL,
	[DefaultLanguageCode] [nvarchar](10) NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[IsDefaultHotel] [bit] NOT NULL,
	[DisplayOrder] [int] NOT NULL,
	[Remarks] [nvarchar](1000) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedBy] [uniqueidentifier] NULL,
	[DeletedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_Hotels] PRIMARY KEY CLUSTERED 
(
	[HotelId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelStaffAssignments]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelStaffAssignments](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[UserId] [uniqueidentifier] NOT NULL,
	[EmployeeId] [nvarchar](50) NULL,
	[DepartmentId] [uniqueidentifier] NULL,
	[Designation] [nvarchar](100) NULL,
	[CanAccessHotel] [bit] NOT NULL,
	[IsPrimaryHotel] [bit] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
 CONSTRAINT [PK_HotelStaffAssignments] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HotelTaxRegistrations]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HotelTaxRegistrations](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[TaxRegistrationType] [nvarchar](40) NOT NULL,
	[TaxRegistrationNumber] [nvarchar](80) NOT NULL,
	[BusinessIdType] [nvarchar](40) NULL,
	[BusinessIdNumber] [nvarchar](80) NULL,
	[LegalBillingName] [nvarchar](250) NULL,
	[PlaceOfSupply] [nvarchar](100) NULL,
	[StateCode] [nvarchar](10) NULL,
	[EffectiveFrom] [date] NULL,
	[EffectiveTo] [date] NULL,
	[IsDefault] [bit] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_HotelTaxRegistrations] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[MealPlans]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[MealPlans](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[MealPlanCode] [nvarchar](30) NOT NULL,
	[MealPlanName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_MealPlans] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[NotificationTemplates]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[NotificationTemplates](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NULL,
	[TemplateCode] [nvarchar](50) NOT NULL,
	[TemplateName] [nvarchar](150) NOT NULL,
	[TemplateType] [nvarchar](50) NOT NULL,
	[Channel] [nvarchar](20) NOT NULL,
	[Subject] [nvarchar](250) NULL,
	[Body] [nvarchar](max) NOT NULL,
	[VariablesJson] [nvarchar](max) NULL,
	[IsDefault] [bit] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[RowVersion] [timestamp] NOT NULL,
	[LanguageCode] [nvarchar](5) NULL,
 CONSTRAINT [PK_NotificationTemplates] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[PaymentMethods]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[PaymentMethods](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[PaymentMethodCode] [nvarchar](30) NOT NULL,
	[PaymentMethodName] [nvarchar](100) NOT NULL,
	[RequiresReferenceNumber] [bit] NOT NULL,
	[IsOnline] [bit] NOT NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_PaymentMethods] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Payments]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Payments](
	[PaymentId] [uniqueidentifier] NOT NULL,
	[BookingId] [uniqueidentifier] NOT NULL,
	[Provider] [nvarchar](50) NULL,
	[TransactionId] [nvarchar](200) NULL,
	[Amount] [decimal](18, 2) NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[PaidAt] [datetime2](7) NULL,
 CONSTRAINT [PK_Payments] PRIMARY KEY CLUSTERED 
(
	[PaymentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[PromoCodeRatePlans]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[PromoCodeRatePlans](
	[PromoCodeId] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[RatePlanId] [uniqueidentifier] NOT NULL,
 CONSTRAINT [PK_PromoCodeRatePlans] PRIMARY KEY CLUSTERED 
(
	[PromoCodeId] ASC,
	[RatePlanId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[PromoCodeRoomTypes]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[PromoCodeRoomTypes](
	[PromoCodeId] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[RoomTypeId] [uniqueidentifier] NOT NULL,
 CONSTRAINT [PK_PromoCodeRoomTypes] PRIMARY KEY CLUSTERED 
(
	[PromoCodeId] ASC,
	[RoomTypeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[PromoCodes]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[PromoCodes](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[PromoCode] [nvarchar](50) NOT NULL,
	[PromoName] [nvarchar](150) NOT NULL,
	[Description] [nvarchar](1000) NULL,
	[DiscountType] [nvarchar](20) NOT NULL,
	[DiscountValue] [decimal](18, 2) NOT NULL,
	[MinimumBookingAmount] [decimal](18, 2) NULL,
	[MaximumDiscountAmount] [decimal](18, 2) NULL,
	[ValidFrom] [datetime2](7) NOT NULL,
	[ValidTo] [datetime2](7) NOT NULL,
	[UsageLimit] [int] NULL,
	[PerCustomerLimit] [int] NULL,
	[IsPublic] [bit] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[RowVersion] [timestamp] NOT NULL,
	[UsedCount] [int] NULL,
 CONSTRAINT [PK_PromoCodes] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[PropertyTypes]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[PropertyTypes](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[PropertyTypeCode] [nvarchar](30) NOT NULL,
	[PropertyTypeName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_PropertyTypes] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RatePlans]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RatePlans](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[RatePlanCode] [nvarchar](30) NOT NULL,
	[RatePlanName] [nvarchar](150) NOT NULL,
	[Description] [nvarchar](1000) NULL,
	[MealPlanId] [int] NULL,
	[CancellationPolicyId] [int] NULL,
	[NoShowPolicyId] [int] NULL,
	[IsRefundable] [bit] NOT NULL,
	[PayAtHotelAllowed] [bit] NOT NULL,
	[OnlinePaymentRequired] [bit] NOT NULL,
	[MinimumStayNights] [int] NULL,
	[MaximumStayNights] [int] NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_RatePlans] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RefreshTokens]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RefreshTokens](
	[RefreshTokenId] [uniqueidentifier] NOT NULL,
	[UserId] [uniqueidentifier] NOT NULL,
	[Token] [nvarchar](500) NOT NULL,
	[ExpiresAt] [datetime2](7) NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[RevokedAt] [datetime2](7) NULL,
	[ReplacedBy] [nvarchar](500) NULL,
 CONSTRAINT [PK_RefreshTokens] PRIMARY KEY CLUSTERED 
(
	[RefreshTokenId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Reviews]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Reviews](
	[ReviewId] [uniqueidentifier] NOT NULL,
	[BookingId] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[UserId] [uniqueidentifier] NOT NULL,
	[Rating] [tinyint] NOT NULL,
	[Comment] [nvarchar](2000) NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_Reviews] PRIMARY KEY CLUSTERED 
(
	[ReviewId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Roles]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Roles](
	[RoleId] [int] NOT NULL,
	[RoleName] [nvarchar](50) NOT NULL,
 CONSTRAINT [PK_Roles] PRIMARY KEY CLUSTERED 
(
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomAmenities]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomAmenities](
	[Id] [uniqueidentifier] NOT NULL,
	[RoomId] [uniqueidentifier] NOT NULL,
	[AmenityId] [int] NOT NULL,
	[IsAvailable] [bit] NOT NULL,
	[IsFree] [bit] NOT NULL,
	[ChargeAmount] [decimal](18, 2) NULL,
	[Description] [nvarchar](500) NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_RoomAmenities] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomAvailability]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomAvailability](
	[RoomId] [uniqueidentifier] NOT NULL,
	[Date] [date] NOT NULL,
	[IsBooked] [bit] NOT NULL,
	[PriceOverride] [decimal](18, 2) NULL,
 CONSTRAINT [PK_RoomAvailability] PRIMARY KEY CLUSTERED 
(
	[RoomId] ASC,
	[Date] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomImportBatches]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomImportBatches](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[SourceType] [nvarchar](30) NOT NULL,
	[FileName] [nvarchar](255) NULL,
	[Status] [nvarchar](30) NOT NULL,
	[TotalRows] [int] NOT NULL,
	[ValidRows] [int] NOT NULL,
	[FailedRows] [int] NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[CompletedOnUtc] [datetime2](7) NULL,
 CONSTRAINT [PK_RoomImportBatches] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomImportRows]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomImportRows](
	[Id] [uniqueidentifier] NOT NULL,
	[BatchId] [uniqueidentifier] NOT NULL,
	[RowNumber] [int] NOT NULL,
	[HotelCode] [nvarchar](30) NULL,
	[BuildingCode] [nvarchar](30) NULL,
	[FloorCode] [nvarchar](30) NULL,
	[RoomTypeCode] [nvarchar](30) NULL,
	[RoomNumber] [nvarchar](50) NULL,
	[RoomName] [nvarchar](100) NULL,
	[BedTypeCode] [nvarchar](30) NULL,
	[RoomViewTypeCode] [nvarchar](30) NULL,
	[ValidationStatus] [nvarchar](20) NOT NULL,
	[Message] [nvarchar](1000) NULL,
	[CreatedRoomId] [uniqueidentifier] NULL,
 CONSTRAINT [PK_RoomImportRows] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomMediaAssets]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomMediaAssets](
	[Id] [uniqueidentifier] NOT NULL,
	[RoomId] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[AssetType] [nvarchar](30) NOT NULL,
	[FileName] [nvarchar](255) NULL,
	[FileUrl] [nvarchar](1000) NULL,
	[FileStoragePath] [nvarchar](1000) NULL,
	[ContentType] [nvarchar](100) NULL,
	[FileSizeInBytes] [bigint] NULL,
	[AltText] [nvarchar](250) NULL,
	[DisplayOrder] [int] NOT NULL,
	[IsPrimary] [bit] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_RoomMediaAssets] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomRateCalendars]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomRateCalendars](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[RoomTypeId] [uniqueidentifier] NOT NULL,
	[RatePlanId] [uniqueidentifier] NOT NULL,
	[RateDate] [date] NOT NULL,
	[BaseRate] [decimal](18, 2) NOT NULL,
	[ExtraAdultRate] [decimal](18, 2) NOT NULL,
	[ExtraChildRate] [decimal](18, 2) NOT NULL,
	[ExtraBedRate] [decimal](18, 2) NOT NULL,
	[MinimumStayNights] [int] NULL,
	[MaximumStayNights] [int] NULL,
	[StopSell] [bit] NOT NULL,
	[TaxProfileId] [int] NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_RoomRateCalendars] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Rooms]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Rooms](
	[RoomId] [uniqueidentifier] NOT NULL,
	[RoomTypeId] [uniqueidentifier] NOT NULL,
	[RoomNumber] [nvarchar](50) NOT NULL,
	[Floor] [tinyint] NULL,
	[IsActive] [bit] NOT NULL,
	[HotelId] [uniqueidentifier] NULL,
	[BuildingId] [bigint] NULL,
	[FloorId] [bigint] NULL,
	[RoomName] [nvarchar](100) NULL,
	[RoomDisplayName] [nvarchar](150) NULL,
	[RoomDescription] [nvarchar](1000) NULL,
	[BedTypeId] [bigint] NULL,
	[RoomViewTypeId] [bigint] NULL,
	[PhoneExtension] [nvarchar](20) NULL,
	[KeyCardNumber] [nvarchar](100) NULL,
	[DoorLockReference] [nvarchar](100) NULL,
	[AreaSqFt] [decimal](18, 2) NULL,
	[AreaSqMtr] [decimal](18, 2) NULL,
	[SmokingAllowed] [bit] NOT NULL,
	[ExtraBedAllowed] [bit] NOT NULL,
	[MaxExtraBeds] [int] NOT NULL,
	[OccupancyStatus] [nvarchar](30) NOT NULL,
	[HousekeepingStatus] [nvarchar](30) NOT NULL,
	[MaintenanceStatus] [nvarchar](30) NOT NULL,
	[OperationalStatus] [nvarchar](30) NOT NULL,
	[IsAvailableForBooking] [bit] NOT NULL,
	[IsFeatured] [bit] NOT NULL,
	[DisplayOrder] [int] NOT NULL,
	[Remarks] [nvarchar](500) NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedBy] [uniqueidentifier] NULL,
	[DeletedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_Rooms] PRIMARY KEY CLUSTERED 
(
	[RoomId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomStatusHistory]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomStatusHistory](
	[Id] [uniqueidentifier] NOT NULL,
	[RoomId] [uniqueidentifier] NOT NULL,
	[PreviousOccupancyStatus] [nvarchar](30) NULL,
	[NewOccupancyStatus] [nvarchar](30) NULL,
	[PreviousHousekeepingStatus] [nvarchar](30) NULL,
	[NewHousekeepingStatus] [nvarchar](30) NULL,
	[PreviousMaintenanceStatus] [nvarchar](30) NULL,
	[NewMaintenanceStatus] [nvarchar](30) NULL,
	[PreviousOperationalStatus] [nvarchar](30) NULL,
	[NewOperationalStatus] [nvarchar](30) NULL,
	[PreviousIsAvailableForBooking] [bit] NULL,
	[NewIsAvailableForBooking] [bit] NULL,
	[EffectiveFrom] [date] NULL,
	[EffectiveTo] [date] NULL,
	[Reason] [nvarchar](500) NULL,
	[OverrideAllowed] [bit] NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[CorrelationId] [nvarchar](100) NULL,
 CONSTRAINT [PK_RoomStatusHistory] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomTypeAmenities]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomTypeAmenities](
	[Id] [uniqueidentifier] NOT NULL,
	[RoomTypeId] [uniqueidentifier] NOT NULL,
	[AmenityId] [int] NOT NULL,
	[IsAvailable] [bit] NOT NULL,
	[IsFree] [bit] NOT NULL,
	[ChargeAmount] [decimal](18, 2) NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
 CONSTRAINT [PK_RoomTypeAmenities] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomTypes]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomTypes](
	[RoomTypeId] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[Name] [nvarchar](100) NOT NULL,
	[MaxAdults] [tinyint] NOT NULL,
	[MaxChildren] [tinyint] NOT NULL,
	[BasePrice] [decimal](18, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[RoomTypeCode] [nvarchar](30) NOT NULL,
	[RoomTypeName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](1000) NULL,
	[BaseOccupancy] [int] NOT NULL,
	[MaxOccupancy] [int] NOT NULL,
	[BaseRate] [decimal](18, 2) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedBy] [uniqueidentifier] NULL,
	[DeletedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_RoomTypes] PRIMARY KEY CLUSTERED 
(
	[RoomTypeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RoomViewTypes]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RoomViewTypes](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[ViewTypeCode] [nvarchar](30) NOT NULL,
	[ViewTypeName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](500) NULL,
	[DisplayOrder] [int] NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [bigint] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [bigint] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedBy] [bigint] NULL,
	[DeletedOnUtc] [datetime2](7) NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_RoomViewTypes] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[TaxProfiles]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[TaxProfiles](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[TaxProfileCode] [nvarchar](30) NOT NULL,
	[TaxProfileName] [nvarchar](150) NOT NULL,
	[TaxPercentage] [decimal](7, 4) NOT NULL,
	[TaxType] [nvarchar](30) NOT NULL,
	[EffectiveFrom] [date] NOT NULL,
	[EffectiveTo] [date] NULL,
	[Status] [nvarchar](20) NOT NULL,
	[ApplicableOn] [nvarchar](20) NULL,
	[DisplayOrder] [int] NULL,
 CONSTRAINT [PK_TaxProfiles] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Themes]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Themes](
	[Id] [uniqueidentifier] NOT NULL,
	[ThemeName] [nvarchar](80) NOT NULL,
	[NormalizedThemeName] [nvarchar](80) NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[RowVersion] [timestamp] NOT NULL,
 CONSTRAINT [PK_Themes] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ThemeSettings]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ThemeSettings](
	[Id] [uniqueidentifier] NOT NULL,
	[ThemeId] [uniqueidentifier] NOT NULL,
	[SettingKey] [nvarchar](120) NOT NULL,
	[SettingType] [nvarchar](40) NOT NULL,
	[SettingValue] [nvarchar](max) NULL,
	[DisplayOrder] [int] NOT NULL,
	[GroupName] [nvarchar](80) NOT NULL,
 CONSTRAINT [PK_ThemeSettings] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ThemeVisualAssets]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ThemeVisualAssets](
	[Id] [uniqueidentifier] NOT NULL,
	[ThemeId] [uniqueidentifier] NOT NULL,
	[AssetKey] [nvarchar](120) NOT NULL,
	[FileName] [nvarchar](260) NOT NULL,
	[OriginalFileName] [nvarchar](260) NOT NULL,
	[ContentType] [nvarchar](100) NOT NULL,
	[PublicUrl] [nvarchar](600) NOT NULL,
	[SizeBytes] [bigint] NOT NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_ThemeVisualAssets] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[TimeZones]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[TimeZones](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[TimeZoneCode] [nvarchar](100) NOT NULL,
	[DisplayName] [nvarchar](150) NOT NULL,
	[UtcOffset] [nvarchar](10) NOT NULL,
	[Status] [nvarchar](20) NOT NULL,
 CONSTRAINT [PK_TimeZones] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[TravelAgents]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[TravelAgents](
	[Id] [uniqueidentifier] NOT NULL,
	[HotelId] [uniqueidentifier] NOT NULL,
	[AgentCode] [nvarchar](30) NOT NULL,
	[AgentName] [nvarchar](200) NOT NULL,
	[AgentType] [nvarchar](30) NOT NULL,
	[ContactPersonName] [nvarchar](150) NULL,
	[Email] [nvarchar](254) NULL,
	[Phone] [nvarchar](30) NULL,
	[BillingAddress] [nvarchar](1000) NULL,
	[TaxRegistrationNumber] [nvarchar](80) NULL,
	[CommissionType] [nvarchar](20) NULL,
	[CommissionValue] [decimal](18, 2) NULL,
	[PaymentTermsDays] [int] NULL,
	[ExternalAgentCode] [nvarchar](100) NULL,
	[Status] [nvarchar](20) NOT NULL,
	[CreatedBy] [uniqueidentifier] NULL,
	[CreatedOnUtc] [datetime2](7) NOT NULL,
	[ModifiedBy] [uniqueidentifier] NULL,
	[ModifiedOnUtc] [datetime2](7) NULL,
	[IsDeleted] [bit] NOT NULL,
	[RowVersion] [timestamp] NOT NULL,
	[Remarks] [nvarchar](30) NULL,
 CONSTRAINT [PK_TravelAgents] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[UserRoles]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[UserRoles](
	[UserId] [uniqueidentifier] NOT NULL,
	[RoleId] [int] NOT NULL,
 CONSTRAINT [PK_UserRoles] PRIMARY KEY CLUSTERED 
(
	[UserId] ASC,
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Users]    Script Date: 10/05/2026 1:26:06 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Users](
	[UserId] [uniqueidentifier] NOT NULL,
	[FirstName] [nvarchar](100) NOT NULL,
	[LastName] [nvarchar](100) NULL,
	[Email] [nvarchar](254) NOT NULL,
	[PasswordHash] [nvarchar](200) NOT NULL,
	[Phone] [nvarchar](30) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED 
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
SET IDENTITY_INSERT [dbo].[Amenities] ON 
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (1, N'WIFI', N'Free Wi-Fi', 2, N'Both', N'wifi', N'Complimentary wireless internet access', 0, NULL, 1, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (2, N'RESTAURANT', N'Restaurant', 3, N'Hotel', N'utensils', N'On-site restaurant', 0, NULL, 6, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (3, N'POOL', N'Swimming Pool', 4, N'Hotel', N'waves', N'Outdoor swimming pool', 0, NULL, 3, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (4, N'GYM', N'Gym', 4, N'Hotel', N'dumbbell', N'Fitness center access', 0, NULL, 4, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (5, N'SPA', N'Spa', 4, N'Hotel', N'sparkles', N'Paid spa services', 1, CAST(1500.00 AS Decimal(18, 2)), 5, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (6, N'AC', N'Air Conditioning', 5, N'RoomType', N'snowflake', N'Room air conditioning', 0, NULL, 8, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (7, N'MINIBAR', N'Mini Bar', 5, N'RoomType', N'wine', N'Chargeable mini bar', 1, CAST(500.00 AS Decimal(18, 2)), 10, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (8, N'BALCONY', N'Balcony', 5, N'RoomType', N'door-open', N'Private room balcony', 0, NULL, 12, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (9, N'SEA_VIEW', N'Sea View', 5, N'RoomType', N'waves', N'Sea-facing view', 0, NULL, 13, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (10, N'BATHTUB', N'Bathtub', 6, N'RoomType', N'bath', N'Bathroom bathtub', 0, NULL, 11, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (11, N'PARKING', N'Free Parking', 7, N'Hotel', N'parking-circle', N'Complimentary guest parking', 0, NULL, 2, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (12, N'AIRPORT_PICKUP', N'Airport Pickup', 8, N'Hotel', N'bus', N'Paid airport pickup service', 1, CAST(1200.00 AS Decimal(18, 2)), 7, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Amenities] ([Id], [AmenityCode], [AmenityName], [AmenityCategoryId], [AmenityLevel], [Icon], [Description], [IsChargeable], [DefaultChargeAmount], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (13, N'TV', N'Television', 9, N'RoomType', N'tv', N'In-room television', 0, NULL, 9, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5983143' AS DateTime2), NULL, NULL, 0)
GO
SET IDENTITY_INSERT [dbo].[Amenities] OFF
GO
SET IDENTITY_INSERT [dbo].[AmenityCategories] ON 
GO
INSERT [dbo].[AmenityCategories] ([Id], [CategoryCode], [CategoryName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (1, N'GENERAL', N'General', N'General property amenities test', 1, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5391090' AS DateTime2), N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-05T15:09:05.0725069' AS DateTime2), 0)
GO
INSERT [dbo].[AmenityCategories] ([Id], [CategoryCode], [CategoryName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (2, N'INTERNET', N'Internet', N'Connectivity amenities', 2, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5391090' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[AmenityCategories] ([Id], [CategoryCode], [CategoryName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (3, N'FOOD', N'Food and Beverage', N'Dining and beverage services', 3, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5391090' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[AmenityCategories] ([Id], [CategoryCode], [CategoryName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (4, N'WELLNESS', N'Wellness', N'Health, recreation, and spa amenities', 4, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5391090' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[AmenityCategories] ([Id], [CategoryCode], [CategoryName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (5, N'ROOM', N'Room Facility', N'Room-level facilities', 5, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5391090' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[AmenityCategories] ([Id], [CategoryCode], [CategoryName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (6, N'BATHROOM', N'Bathroom', N'Bathroom facilities', 6, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5391090' AS DateTime2), N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-05T15:08:52.1236197' AS DateTime2), 0)
GO
INSERT [dbo].[AmenityCategories] ([Id], [CategoryCode], [CategoryName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (7, N'PARKING', N'Parking', N'Parking and vehicle services', 7, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5391090' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[AmenityCategories] ([Id], [CategoryCode], [CategoryName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (8, N'TRANSPORT', N'Transport', N'Transport and pickup services', 8, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5391090' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[AmenityCategories] ([Id], [CategoryCode], [CategoryName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (9, N'ENTERTAINMENT', N'Entertainment', N'In-room entertainment amenities', 9, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5391090' AS DateTime2), NULL, NULL, 0)
GO
SET IDENTITY_INSERT [dbo].[AmenityCategories] OFF
GO
SET IDENTITY_INSERT [dbo].[BedTypes] ON 
GO
INSERT [dbo].[BedTypes] ([Id], [BedTypeCode], [BedTypeName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (1, N'SINGLE', N'Single Bed', N'One single beds', 1, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5264552' AS DateTime2), NULL, CAST(N'2026-05-05T15:09:56.3326871' AS DateTime2), 0, NULL, NULL)
GO
INSERT [dbo].[BedTypes] ([Id], [BedTypeCode], [BedTypeName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (2, N'TWIN', N'Twin Beds', N'Two single beds', 2, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5264552' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[BedTypes] ([Id], [BedTypeCode], [BedTypeName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (3, N'QUEEN', N'Queen Bed', N'One queen bed', 3, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5264552' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[BedTypes] ([Id], [BedTypeCode], [BedTypeName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (4, N'KING', N'King Bed', N'One king bed', 4, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5264552' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[BedTypes] ([Id], [BedTypeCode], [BedTypeName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (5, N'KING_SOFA', N'King Bed with Sofa', N'One king bed with sofa seating', 5, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5264552' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[BedTypes] OFF
GO
INSERT [dbo].[BookingDailyRates] ([BookingDailyRateId], [BookingId], [BookingRoomLineId], [RateDate], [BaseRate], [RoomCharge], [ExtraAdultAmount], [ExtraChildAmount], [ExtraBedAmount], [DiscountAmount], [TaxProfileId], [TaxAmount], [TotalAmount]) VALUES (N'1c291f07-c8f9-46d3-9efa-6c56546f86eb', N'0e789079-c472-4866-852e-bb3468e3bf23', N'19a0a2cc-e352-4e0c-8080-06cd0f1b8897', CAST(N'2026-05-10' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(3500.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), 1, CAST(420.00 AS Decimal(18, 2)), CAST(3920.00 AS Decimal(18, 2)))
GO
INSERT [dbo].[BookingDailyRates] ([BookingDailyRateId], [BookingId], [BookingRoomLineId], [RateDate], [BaseRate], [RoomCharge], [ExtraAdultAmount], [ExtraChildAmount], [ExtraBedAmount], [DiscountAmount], [TaxProfileId], [TaxAmount], [TotalAmount]) VALUES (N'1d44bbd3-9ec9-4c2a-a1e5-8e723ebe8634', N'dc2efc72-0a37-44d1-9ab0-26143ac238dd', N'e2ea06ab-d764-400b-8468-89ee6aeaf8c9', CAST(N'2026-05-10' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(5500.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), 1, CAST(756.00 AS Decimal(18, 2)), CAST(7056.00 AS Decimal(18, 2)))
GO
INSERT [dbo].[BookingDailyRates] ([BookingDailyRateId], [BookingId], [BookingRoomLineId], [RateDate], [BaseRate], [RoomCharge], [ExtraAdultAmount], [ExtraChildAmount], [ExtraBedAmount], [DiscountAmount], [TaxProfileId], [TaxAmount], [TotalAmount]) VALUES (N'd2a7f7b6-bee1-48ce-a546-bbb879204213', N'0e789079-c472-4866-852e-bb3468e3bf23', N'19a0a2cc-e352-4e0c-8080-06cd0f1b8897', CAST(N'2026-05-11' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(3500.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), 1, CAST(420.00 AS Decimal(18, 2)), CAST(3920.00 AS Decimal(18, 2)))
GO
INSERT [dbo].[BookingGuests] ([BookingGuestId], [BookingId], [BookingRoomLineId], [GuestId], [IsPrimary]) VALUES (N'7d4053fe-2411-442a-9788-24b1b9c91fb8', N'0e789079-c472-4866-852e-bb3468e3bf23', N'19a0a2cc-e352-4e0c-8080-06cd0f1b8897', N'f5d37d77-d3a9-4741-beb1-67a6ac9af566', 1)
GO
INSERT [dbo].[BookingGuests] ([BookingGuestId], [BookingId], [BookingRoomLineId], [GuestId], [IsPrimary]) VALUES (N'123ad8e4-4e1f-46e7-9260-2547f39cd6bf', N'dc2efc72-0a37-44d1-9ab0-26143ac238dd', N'e2ea06ab-d764-400b-8468-89ee6aeaf8c9', N'541e32a3-824d-42a5-b5e0-3c5b88d25ca5', 0)
GO
INSERT [dbo].[BookingGuests] ([BookingGuestId], [BookingId], [BookingRoomLineId], [GuestId], [IsPrimary]) VALUES (N'747cf3f1-fc0e-4272-999b-52591127a30b', N'dc2efc72-0a37-44d1-9ab0-26143ac238dd', N'e2ea06ab-d764-400b-8468-89ee6aeaf8c9', N'1adf5f94-77c0-446f-8cf6-5c5f581e9898', 1)
GO
INSERT [dbo].[BookingPayments] ([BookingPaymentId], [BookingId], [PaymentMethodId], [PaymentStatus], [Amount], [TransactionReference], [PaidOnUtc], [CreatedOnUtc]) VALUES (N'b09a1c3a-7393-4242-bb76-5a485d6afd05', N'dc2efc72-0a37-44d1-9ab0-26143ac238dd', 1, N'Partial', CAST(1000.00 AS Decimal(18, 2)), NULL, CAST(N'2026-05-10T07:31:46.1237290' AS DateTime2), CAST(N'2026-05-10T07:31:46.1237290' AS DateTime2))
GO
INSERT [dbo].[BookingPayments] ([BookingPaymentId], [BookingId], [PaymentMethodId], [PaymentStatus], [Amount], [TransactionReference], [PaidOnUtc], [CreatedOnUtc]) VALUES (N'd3741aec-a0d2-40b0-ac6a-94839311fdbe', N'dc2efc72-0a37-44d1-9ab0-26143ac238dd', 1, N'Partial', CAST(1000.00 AS Decimal(18, 2)), NULL, CAST(N'2026-05-10T07:31:54.1638476' AS DateTime2), CAST(N'2026-05-10T07:31:54.1638476' AS DateTime2))
GO
INSERT [dbo].[BookingPayments] ([BookingPaymentId], [BookingId], [PaymentMethodId], [PaymentStatus], [Amount], [TransactionReference], [PaidOnUtc], [CreatedOnUtc]) VALUES (N'926d8db9-a04a-496a-ab0b-eb9b0055f380', N'0e789079-c472-4866-852e-bb3468e3bf23', NULL, N'Paid', CAST(0.00 AS Decimal(18, 2)), NULL, NULL, CAST(N'2026-05-10T07:34:00.3488733' AS DateTime2))
GO
INSERT [dbo].[BookingRoomLines] ([BookingRoomLineId], [BookingId], [HotelId], [RoomTypeId], [RatePlanId], [RoomId], [Rooms], [Adults], [Children], [ExtraBeds], [LineTotalAmount], [CreatedOnUtc]) VALUES (N'19a0a2cc-e352-4e0c-8080-06cd0f1b8897', N'0e789079-c472-4866-852e-bb3468e3bf23', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', NULL, 1, 1, 0, 0, CAST(7840.00 AS Decimal(18, 2)), CAST(N'2026-05-10T07:34:00.3379423' AS DateTime2))
GO
INSERT [dbo].[BookingRoomLines] ([BookingRoomLineId], [BookingId], [HotelId], [RoomTypeId], [RatePlanId], [RoomId], [Rooms], [Adults], [Children], [ExtraBeds], [LineTotalAmount], [CreatedOnUtc]) VALUES (N'e2ea06ab-d764-400b-8468-89ee6aeaf8c9', N'dc2efc72-0a37-44d1-9ab0-26143ac238dd', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', NULL, 1, 2, 1, 0, CAST(7056.00 AS Decimal(18, 2)), CAST(N'2026-05-10T07:31:46.0868676' AS DateTime2))
GO
INSERT [dbo].[BookingRooms] ([BookingRoomId], [BookingId], [RoomId], [PricePerNight]) VALUES (N'd13299e3-9048-f111-805d-d46a6aaae202', N'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', N'aaaaaaaa-0000-0000-0000-000000001101', CAST(5500.00 AS Decimal(18, 2)))
GO
INSERT [dbo].[Bookings] ([BookingId], [HotelId], [UserId], [CheckInDate], [CheckOutDate], [BookingStatus], [BaseAmount], [GstAmount], [TotalAmount], [CreatedAt], [BookingNumber], [CustomerId], [CurrencyCode], [RoomCharges], [ExtraAdultAmount], [ExtraChildAmount], [ExtraBedAmount], [DiscountAmount], [TaxAmount], [GrandTotalAmount], [AdvanceRequiredAmount], [BalanceAmount], [AmountPaid], [ModifiedOnUtc]) VALUES (N'dc2efc72-0a37-44d1-9ab0-26143ac238dd', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-10' AS Date), CAST(N'2026-05-11' AS Date), N'Confirmed', CAST(5500.00 AS Decimal(18, 2)), CAST(756.00 AS Decimal(18, 2)), CAST(7056.00 AS Decimal(18, 2)), CAST(N'2026-05-10T07:31:46.0838756' AS DateTime2), N'BK000101', N'2a833970-531a-4dd8-ac52-592e27fc5b74', N'INR', CAST(5500.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(756.00 AS Decimal(18, 2)), CAST(7056.00 AS Decimal(18, 2)), CAST(1764.00 AS Decimal(18, 2)), CAST(6056.00 AS Decimal(18, 2)), CAST(1000.00 AS Decimal(18, 2)), CAST(N'2026-05-10T07:31:54.1773405' AS DateTime2))
GO
INSERT [dbo].[Bookings] ([BookingId], [HotelId], [UserId], [CheckInDate], [CheckOutDate], [BookingStatus], [BaseAmount], [GstAmount], [TotalAmount], [CreatedAt], [BookingNumber], [CustomerId], [CurrencyCode], [RoomCharges], [ExtraAdultAmount], [ExtraChildAmount], [ExtraBedAmount], [DiscountAmount], [TaxAmount], [GrandTotalAmount], [AdvanceRequiredAmount], [BalanceAmount], [AmountPaid], [ModifiedOnUtc]) VALUES (N'0e789079-c472-4866-852e-bb3468e3bf23', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-10' AS Date), CAST(N'2026-05-12' AS Date), N'Confirmed', CAST(7000.00 AS Decimal(18, 2)), CAST(840.00 AS Decimal(18, 2)), CAST(7840.00 AS Decimal(18, 2)), CAST(N'2026-05-10T07:34:00.3379423' AS DateTime2), N'BK000102', N'2a833970-531a-4dd8-ac52-592e27fc5b74', N'INR', CAST(7000.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(840.00 AS Decimal(18, 2)), CAST(7840.00 AS Decimal(18, 2)), CAST(1960.00 AS Decimal(18, 2)), CAST(7840.00 AS Decimal(18, 2)), CAST(0.00 AS Decimal(18, 2)), CAST(N'2026-05-10T07:34:02.3437367' AS DateTime2))
GO
INSERT [dbo].[Bookings] ([BookingId], [HotelId], [UserId], [CheckInDate], [CheckOutDate], [BookingStatus], [BaseAmount], [GstAmount], [TotalAmount], [CreatedAt], [BookingNumber], [CustomerId], [CurrencyCode], [RoomCharges], [ExtraAdultAmount], [ExtraChildAmount], [ExtraBedAmount], [DiscountAmount], [TaxAmount], [GrandTotalAmount], [AdvanceRequiredAmount], [BalanceAmount], [AmountPaid], [ModifiedOnUtc]) VALUES (N'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'33333333-3333-3333-3333-333333333333', CAST(N'2026-04-25' AS Date), CAST(N'2026-04-27' AS Date), N'CheckedOut', CAST(11000.00 AS Decimal(18, 2)), CAST(1320.00 AS Decimal(18, 2)), CAST(12320.00 AS Decimal(18, 2)), CAST(N'2026-05-05T14:44:16.9366922' AS DateTime2), NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, CAST(0.00 AS Decimal(18, 2)), NULL)
GO
SET IDENTITY_INSERT [dbo].[BookingSources] ON 
GO
INSERT [dbo].[BookingSources] ([Id], [BookingSourceCode], [BookingSourceName], [SourceType], [CommissionApplicable], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted], [DefaultCommissionType], [DefaultCommissionValue], [ExternalSourceCode]) VALUES (1, N'DIRECT_WEB', N'Direct Website', N'Direct', 0, 1, N'Active', CAST(N'2026-05-05T14:44:16.5314789' AS DateTime2), 0, NULL, NULL, NULL)
GO
INSERT [dbo].[BookingSources] ([Id], [BookingSourceCode], [BookingSourceName], [SourceType], [CommissionApplicable], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted], [DefaultCommissionType], [DefaultCommissionValue], [ExternalSourceCode]) VALUES (2, N'FRONT_DESK', N'Front Desk', N'Direct', 0, 2, N'Active', CAST(N'2026-05-05T14:44:16.5314789' AS DateTime2), 0, N'None', CAST(0.00 AS Decimal(18, 2)), N'FD')
GO
INSERT [dbo].[BookingSources] ([Id], [BookingSourceCode], [BookingSourceName], [SourceType], [CommissionApplicable], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted], [DefaultCommissionType], [DefaultCommissionValue], [ExternalSourceCode]) VALUES (3, N'OTA_BOOKING', N'Booking.com', N'OTA', 1, 3, N'Active', CAST(N'2026-05-05T14:44:16.5314789' AS DateTime2), 0, NULL, NULL, NULL)
GO
INSERT [dbo].[BookingSources] ([Id], [BookingSourceCode], [BookingSourceName], [SourceType], [CommissionApplicable], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted], [DefaultCommissionType], [DefaultCommissionValue], [ExternalSourceCode]) VALUES (4, N'CORPORATE', N'Corporate', N'Corporate', 0, 7, N'Active', CAST(N'2026-05-05T14:44:16.5314789' AS DateTime2), 0, N'None', CAST(0.00 AS Decimal(18, 2)), N'CORP')
GO
INSERT [dbo].[BookingSources] ([Id], [BookingSourceCode], [BookingSourceName], [SourceType], [CommissionApplicable], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted], [DefaultCommissionType], [DefaultCommissionValue], [ExternalSourceCode]) VALUES (5, N'AGENT', N'Travel Agent', N'Agent', 1, 5, N'Active', CAST(N'2026-05-05T14:44:16.5314789' AS DateTime2), 0, NULL, NULL, NULL)
GO
INSERT [dbo].[BookingSources] ([Id], [BookingSourceCode], [BookingSourceName], [SourceType], [CommissionApplicable], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted], [DefaultCommissionType], [DefaultCommissionValue], [ExternalSourceCode]) VALUES (6, N'WEBSITE', N'Website', N'Direct', 0, 1, N'Active', CAST(N'2026-05-08T15:11:58.6997224' AS DateTime2), 0, N'None', CAST(0.00 AS Decimal(18, 2)), N'WEB')
GO
INSERT [dbo].[BookingSources] ([Id], [BookingSourceCode], [BookingSourceName], [SourceType], [CommissionApplicable], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted], [DefaultCommissionType], [DefaultCommissionValue], [ExternalSourceCode]) VALUES (7, N'PHONE', N'Phone Booking', N'Direct', 0, 3, N'Active', CAST(N'2026-05-08T15:11:58.6997224' AS DateTime2), 0, N'None', CAST(0.00 AS Decimal(18, 2)), N'PHONE')
GO
INSERT [dbo].[BookingSources] ([Id], [BookingSourceCode], [BookingSourceName], [SourceType], [CommissionApplicable], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted], [DefaultCommissionType], [DefaultCommissionValue], [ExternalSourceCode]) VALUES (8, N'WALK_IN', N'Walk-in', N'Direct', 0, 4, N'Active', CAST(N'2026-05-08T15:11:58.6997224' AS DateTime2), 0, N'None', CAST(0.00 AS Decimal(18, 2)), N'WALKIN')
GO
INSERT [dbo].[BookingSources] ([Id], [BookingSourceCode], [BookingSourceName], [SourceType], [CommissionApplicable], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted], [DefaultCommissionType], [DefaultCommissionValue], [ExternalSourceCode]) VALUES (9, N'OTA', N'OTA', N'OTA', 1, 5, N'Active', CAST(N'2026-05-08T15:11:58.6997224' AS DateTime2), 0, N'Percentage', CAST(15.00 AS Decimal(18, 2)), N'OTA')
GO
INSERT [dbo].[BookingSources] ([Id], [BookingSourceCode], [BookingSourceName], [SourceType], [CommissionApplicable], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted], [DefaultCommissionType], [DefaultCommissionValue], [ExternalSourceCode]) VALUES (10, N'TRAVEL_AGENT', N'Travel Agent', N'Agent', 1, 6, N'Active', CAST(N'2026-05-08T15:11:58.6997224' AS DateTime2), 0, N'Percentage', CAST(10.00 AS Decimal(18, 2)), N'AGENT')
GO
SET IDENTITY_INSERT [dbo].[BookingSources] OFF
GO
INSERT [dbo].[BookingStatusHistories] ([BookingStatusHistoryId], [BookingId], [FromStatus], [ToStatus], [ChangedOnUtc], [ChangedBy], [Remarks]) VALUES (N'77ee970e-815c-40f3-993d-4a2f452b2c3a', N'0e789079-c472-4866-852e-bb3468e3bf23', N'PendingPayment', N'Confirmed', CAST(N'2026-05-10T07:34:02.3457431' AS DateTime2), N'11111111-1111-1111-1111-111111111111', N'Confirmed from New Reservation')
GO
INSERT [dbo].[BookingStatusHistories] ([BookingStatusHistoryId], [BookingId], [FromStatus], [ToStatus], [ChangedOnUtc], [ChangedBy], [Remarks]) VALUES (N'857f20a2-d096-49ab-9c37-70df3db89988', N'dc2efc72-0a37-44d1-9ab0-26143ac238dd', NULL, N'PendingPayment', CAST(N'2026-05-10T07:31:46.1255204' AS DateTime2), N'11111111-1111-1111-1111-111111111111', N'Reservation created')
GO
INSERT [dbo].[BookingStatusHistories] ([BookingStatusHistoryId], [BookingId], [FromStatus], [ToStatus], [ChangedOnUtc], [ChangedBy], [Remarks]) VALUES (N'126acf53-401a-49ea-9dd4-da60e4c9c737', N'0e789079-c472-4866-852e-bb3468e3bf23', NULL, N'PendingPayment', CAST(N'2026-05-10T07:34:00.3488733' AS DateTime2), N'11111111-1111-1111-1111-111111111111', N'Reservation created')
GO
INSERT [dbo].[BookingStatusHistories] ([BookingStatusHistoryId], [BookingId], [FromStatus], [ToStatus], [ChangedOnUtc], [ChangedBy], [Remarks]) VALUES (N'fef77b7c-c977-4229-be0e-fd8a819ce7ea', N'dc2efc72-0a37-44d1-9ab0-26143ac238dd', N'PendingPayment', N'Confirmed', CAST(N'2026-05-10T07:31:54.1840674' AS DateTime2), N'11111111-1111-1111-1111-111111111111', N'Confirmed from New Reservation')
GO
SET IDENTITY_INSERT [dbo].[Buildings] ON 
GO
INSERT [dbo].[Buildings] ([Id], [HotelId], [BuildingCode], [BuildingName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (1, N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'MAIN', N'Main Tower', N'Primary guest room tower', 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6439556' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[Buildings] ([Id], [HotelId], [BuildingCode], [BuildingName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (2, N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'ANNEX', N'Annex Block', N'Additional rooms and long-stay units', 2, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6439556' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[Buildings] OFF
GO
SET IDENTITY_INSERT [dbo].[CancellationPolicies] ON 
GO
INSERT [dbo].[CancellationPolicies] ([Id], [PolicyCode], [PolicyName], [Description], [FreeCancellationBeforeHours], [CancellationChargeType], [CancellationChargeValue], [NoShowChargeType], [NoShowChargeValue], [RefundAllowed], [Status], [PolicyType], [DisplayOrder]) VALUES (1, N'STD_24H', N'Standard 24 Hour Cancellation', N'Free cancellation until 24 hours before check-in.', 24, N'Percentage', CAST(50.00 AS Decimal(18, 2)), N'Percentage', CAST(100.00 AS Decimal(18, 2)), 1, N'Active', N'Both', 0)
GO
INSERT [dbo].[CancellationPolicies] ([Id], [PolicyCode], [PolicyName], [Description], [FreeCancellationBeforeHours], [CancellationChargeType], [CancellationChargeValue], [NoShowChargeType], [NoShowChargeValue], [RefundAllowed], [Status], [PolicyType], [DisplayOrder]) VALUES (2, N'FLEX_6H', N'Flexible 6 Hour Cancellation', N'Free cancellation until 6 hours before check-in.', 6, N'Percentage', CAST(25.00 AS Decimal(18, 2)), N'Percentage', CAST(50.00 AS Decimal(18, 2)), 1, N'Active', N'Both', 0)
GO
INSERT [dbo].[CancellationPolicies] ([Id], [PolicyCode], [PolicyName], [Description], [FreeCancellationBeforeHours], [CancellationChargeType], [CancellationChargeValue], [NoShowChargeType], [NoShowChargeValue], [RefundAllowed], [Status], [PolicyType], [DisplayOrder]) VALUES (3, N'NON_REF', N'Non Refundable', N'Booking amount is non-refundable.', 0, N'Percentage', CAST(100.00 AS Decimal(18, 2)), N'Percentage', CAST(100.00 AS Decimal(18, 2)), 0, N'Active', N'Both', 0)
GO
SET IDENTITY_INSERT [dbo].[CancellationPolicies] OFF
GO
INSERT [dbo].[CorporateCustomers] ([Id], [HotelId], [CorporateCode], [CompanyName], [ContactPersonName], [Email], [Phone], [BillingAddress], [TaxRegistrationNumber], [CreditLimit], [PaymentTermsDays], [ContractRatePlanId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [Remarks]) VALUES (N'cb3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'CORP-ACME', N'Acme Technologies Pvt Ltd', N'Priya Nair', N'travel@acmetech.example', N'+91-98765-10000', N'Acme Tech Park, Pune', N'27AAACA0000A1Z5', CAST(250000.00 AS Decimal(18, 2)), 30, N'aaaaaaaa-0000-0000-0000-000000002102', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9336555' AS DateTime2), NULL, NULL, 0, NULL)
GO
INSERT [dbo].[Currencies] ([CurrencyCode], [CurrencyName], [Symbol], [DecimalPlaces], [Status]) VALUES (N'EUR', N'Euro', N'EUR', 2, N'Active')
GO
INSERT [dbo].[Currencies] ([CurrencyCode], [CurrencyName], [Symbol], [DecimalPlaces], [Status]) VALUES (N'GBP', N'British Pound', N'GBP', 2, N'Active')
GO
INSERT [dbo].[Currencies] ([CurrencyCode], [CurrencyName], [Symbol], [DecimalPlaces], [Status]) VALUES (N'INR', N'Indian Rupee', N'Rs', 2, N'Active')
GO
INSERT [dbo].[Currencies] ([CurrencyCode], [CurrencyName], [Symbol], [DecimalPlaces], [Status]) VALUES (N'USD', N'US Dollar', N'$', 2, N'Active')
GO
INSERT [dbo].[CurrentThemeSelections] ([Id], [ThemeId], [SelectedBy], [SelectedOnUtc]) VALUES (1, N'11111111-1111-1111-1111-111111111115', NULL, CAST(N'2026-05-09T01:27:47.0872251' AS DateTime2))
GO
INSERT [dbo].[Customers] ([CustomerId], [HotelId], [FirstName], [LastName], [Phone], [Email], [IdProofType], [IdProofNumber], [Status], [CreatedOnUtc]) VALUES (N'2a833970-531a-4dd8-ac52-592e27fc5b74', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'sitaram', N'Agre', N'9028139490', N'sharvil@atithisuite.com', N'adhar', N'1235648952', N'Active', CAST(N'2026-05-10T07:31:46.0805584' AS DateTime2))
GO
SET IDENTITY_INSERT [dbo].[CustomerTypes] ON 
GO
INSERT [dbo].[CustomerTypes] ([Id], [CustomerTypeCode], [CustomerTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (1, N'RETAIL', N'Retail Customer', N'Individual guest booking directly', 1, N'Active', CAST(N'2026-05-05T14:44:16.5334825' AS DateTime2), 0)
GO
INSERT [dbo].[CustomerTypes] ([Id], [CustomerTypeCode], [CustomerTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (2, N'CORPORATE', N'Corporate Customer', N'Company account guest', 2, N'Active', CAST(N'2026-05-05T14:44:16.5334825' AS DateTime2), 0)
GO
INSERT [dbo].[CustomerTypes] ([Id], [CustomerTypeCode], [CustomerTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (3, N'AGENT', N'Agent Customer', N'Guest routed through travel agent', 3, N'Active', CAST(N'2026-05-05T14:44:16.5334825' AS DateTime2), 0)
GO
SET IDENTITY_INSERT [dbo].[CustomerTypes] OFF
GO
SET IDENTITY_INSERT [dbo].[DocumentTypes] ON 
GO
INSERT [dbo].[DocumentTypes] ([Id], [DocumentTypeCode], [DocumentTypeName], [Country], [IsMandatory], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (1, N'PASSPORT', N'Passport', N'India', 0, 1, N'Active', CAST(N'2026-05-05T14:44:16.5380611' AS DateTime2), 0)
GO
INSERT [dbo].[DocumentTypes] ([Id], [DocumentTypeCode], [DocumentTypeName], [Country], [IsMandatory], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (2, N'AADHAAR', N'Aadhaar Card', N'India', 1, 2, N'Active', CAST(N'2026-05-05T14:44:16.5380611' AS DateTime2), 0)
GO
INSERT [dbo].[DocumentTypes] ([Id], [DocumentTypeCode], [DocumentTypeName], [Country], [IsMandatory], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (3, N'DRIVING_LICENSE', N'Driving License', N'India', 0, 3, N'Active', CAST(N'2026-05-05T14:44:16.5380611' AS DateTime2), 0)
GO
INSERT [dbo].[DocumentTypes] ([Id], [DocumentTypeCode], [DocumentTypeName], [Country], [IsMandatory], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (4, N'PAN', N'PAN Card', N'India', 0, 4, N'Active', CAST(N'2026-05-05T14:44:16.5380611' AS DateTime2), 0)
GO
SET IDENTITY_INSERT [dbo].[DocumentTypes] OFF
GO
SET IDENTITY_INSERT [dbo].[Floors] ON 
GO
INSERT [dbo].[Floors] ([Id], [HotelId], [BuildingId], [FloorCode], [FloorName], [FloorNumber], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (1, N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 1, N'MAIN-01', N'First Floor', 1, N'Deluxe rooms and reception access', 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6639008' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[Floors] ([Id], [HotelId], [BuildingId], [FloorCode], [FloorName], [FloorNumber], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (2, N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 1, N'MAIN-02', N'Second Floor', 2, N'Suite rooms', 2, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6639008' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[Floors] ([Id], [HotelId], [BuildingId], [FloorCode], [FloorName], [FloorNumber], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (3, N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 2, N'ANNEX-01', N'Annex First Floor', 1, N'Standard rooms', 3, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6639008' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[Floors] ([Id], [HotelId], [BuildingId], [FloorCode], [FloorName], [FloorNumber], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (4, N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 1, N'MAIN BUILDING', N'G - Ground Floor', 1, NULL, 4, N'Active', NULL, CAST(N'2026-05-08T05:27:02.8965904' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[Floors] OFF
GO
SET IDENTITY_INSERT [dbo].[GuestCategories] ON 
GO
INSERT [dbo].[GuestCategories] ([Id], [GuestCategoryCode], [GuestCategoryName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (1, N'PRIMARY', N'Primary Guest', N'Lead guest for the reservation', 1, N'Active', CAST(N'2026-05-05T14:44:16.5359911' AS DateTime2), 0)
GO
INSERT [dbo].[GuestCategories] ([Id], [GuestCategoryCode], [GuestCategoryName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (2, N'ACCOMPANYING', N'Accompanying Guest', N'Additional guest under same reservation', 2, N'Active', CAST(N'2026-05-05T14:44:16.5359911' AS DateTime2), 0)
GO
INSERT [dbo].[GuestCategories] ([Id], [GuestCategoryCode], [GuestCategoryName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (3, N'VISITOR', N'Visitor', N'Non-staying visitor', 3, N'Active', CAST(N'2026-05-05T14:44:16.5359911' AS DateTime2), 0)
GO
SET IDENTITY_INSERT [dbo].[GuestCategories] OFF
GO
INSERT [dbo].[Guests] ([GuestId], [HotelId], [FirstName], [LastName], [Age], [Gender], [Phone], [Email], [IdProofType], [IdProofNumber], [Status], [CreatedOnUtc]) VALUES (N'541e32a3-824d-42a5-b5e0-3c5b88d25ca5', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'ujwala', N'agrre', 32, N'f', NULL, NULL, NULL, NULL, N'Active', CAST(N'2026-05-10T07:31:46.1172668' AS DateTime2))
GO
INSERT [dbo].[Guests] ([GuestId], [HotelId], [FirstName], [LastName], [Age], [Gender], [Phone], [Email], [IdProofType], [IdProofNumber], [Status], [CreatedOnUtc]) VALUES (N'1adf5f94-77c0-446f-8cf6-5c5f581e9898', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'sitaram', N'agre', 56, N'Male', NULL, NULL, NULL, NULL, N'Active', CAST(N'2026-05-10T07:31:46.1172668' AS DateTime2))
GO
INSERT [dbo].[Guests] ([GuestId], [HotelId], [FirstName], [LastName], [Age], [Gender], [Phone], [Email], [IdProofType], [IdProofNumber], [Status], [CreatedOnUtc]) VALUES (N'f5d37d77-d3a9-4741-beb1-67a6ac9af566', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'sitaram', NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'Active', CAST(N'2026-05-10T07:34:00.3450376' AS DateTime2))
GO
SET IDENTITY_INSERT [dbo].[GuestTypes] ON 
GO
INSERT [dbo].[GuestTypes] ([Id], [GuestTypeCode], [GuestTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (1, N'ADULT', N'Adult', N'Adult guest', 1, N'Active', CAST(N'2026-05-05T14:44:16.5349044' AS DateTime2), 0)
GO
INSERT [dbo].[GuestTypes] ([Id], [GuestTypeCode], [GuestTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (2, N'CHILD', N'Child', N'Child guest', 2, N'Active', CAST(N'2026-05-05T14:44:16.5349044' AS DateTime2), 0)
GO
INSERT [dbo].[GuestTypes] ([Id], [GuestTypeCode], [GuestTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (3, N'INFANT', N'Infant', N'Infant guest', 3, N'Active', CAST(N'2026-05-05T14:44:16.5349044' AS DateTime2), 0)
GO
SET IDENTITY_INSERT [dbo].[GuestTypes] OFF
GO
INSERT [dbo].[HotelAddresses] ([Id], [HotelId], [AddressType], [AddressLine1], [AddressLine2], [Landmark], [City], [State], [Country], [PostalCode], [Latitude], [Longitude], [MapUrl], [IsPrimary], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'7f3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Physical', N'Plot 21, MG Road', N'Near Central Mall', N'Central Mall', N'Pune', N'Maharashtra', N'India', N'411001', CAST(18.5204300 AS Decimal(10, 7)), CAST(73.8567430 AS Decimal(10, 7)), N'https://maps.google.com/?q=18.52043,73.856743', 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6154239' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelAddresses] ([Id], [HotelId], [AddressType], [AddressLine1], [AddressLine2], [Landmark], [City], [State], [Country], [PostalCode], [Latitude], [Longitude], [MapUrl], [IsPrimary], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'803199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Billing', N'Sunshine Grand Hospitality Pvt Ltd', N'Finance Office, MG Road', N'Central Mall', N'Pune', N'Maharashtra', N'India', N'411001', NULL, NULL, NULL, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6154239' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelAmenities] ([Id], [HotelId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'a23199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 1, 1, 1, NULL, NULL, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7694793' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelAmenities] ([Id], [HotelId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'a33199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 2, 1, 1, NULL, NULL, 6, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7694793' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelAmenities] ([Id], [HotelId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'a43199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 3, 1, 1, NULL, NULL, 3, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7694793' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelAmenities] ([Id], [HotelId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'a53199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 5, 1, 0, CAST(1500.00 AS Decimal(18, 2)), NULL, 5, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7694793' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelAmenities] ([Id], [HotelId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'a63199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 11, 1, 1, NULL, NULL, 2, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7694793' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelAmenities] ([Id], [HotelId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'a73199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 12, 1, 0, CAST(1200.00 AS Decimal(18, 2)), NULL, 7, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7694793' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelBillingSettings] ([Id], [HotelId], [DefaultPaymentMethodId], [TaxApplicable], [DefaultTaxProfileId], [AdvancePaymentRequired], [DefaultAdvancePercentage], [AllowPayAtHotel], [AllowOnlinePayment], [AllowPartialPayment], [InvoiceFooterText], [ReceiptFooterText], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'8c3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 3, 1, 1, 1, CAST(25.00 AS Decimal(18, 2)), 1, 1, 1, N'Thank you for choosing Sunshine Grand Hotel.', N'We appreciate your stay.', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6214076' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[HotelBookingPolicySettings] ([Id], [HotelId], [IdProofRequired], [IdProofRequiredAt], [MinimumGuestAge], [ChildrenAllowed], [ChildAgeLimit], [PetsAllowed], [SmokingAllowed], [UnmarriedCouplesAllowed], [LocalIdAllowed], [DefaultCancellationPolicyId], [DefaultNoShowPolicyId], [TermsAndConditions], [PrivacyPolicyText], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'8b3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 1, N'Both', 19, 1, 12, 0, 0, 1, 1, 1, 3, N'Guests must present valid government ID at check-in.', N'Guest data is used only for booking, billing, and statutory compliance.', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6204094' AS DateTime2), N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-06T01:19:09.2689700' AS DateTime2))
GO
INSERT [dbo].[HotelContacts] ([Id], [HotelId], [ContactType], [ContactValue], [ContactPersonName], [Department], [IsPrimary], [IsVerified], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'813199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'PrimaryPhone', N'+91-20-4000-1000', N'Front Desk', N'Reception', 1, 1, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6164205' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelContacts] ([Id], [HotelId], [ContactType], [ContactValue], [ContactPersonName], [Department], [IsPrimary], [IsVerified], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'823199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'WhatsApp', N'+91-98765-43210', N'Reservation Desk', N'Reservations', 0, 1, 2, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6164205' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelContacts] ([Id], [HotelId], [ContactType], [ContactValue], [ContactPersonName], [Department], [IsPrimary], [IsVerified], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'833199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'PrimaryEmail', N'info@sunshinehotel.com', N'Front Desk', N'Reception', 1, 1, 3, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6164205' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelContacts] ([Id], [HotelId], [ContactType], [ContactValue], [ContactPersonName], [Department], [IsPrimary], [IsVerified], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'843199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'ReservationEmail', N'reservations@sunshinehotel.com', N'Reservation Desk', N'Reservations', 0, 1, 4, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6164205' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelContacts] ([Id], [HotelId], [ContactType], [ContactValue], [ContactPersonName], [Department], [IsPrimary], [IsVerified], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'853199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'SupportEmail', N'support@sunshinehotel.com', N'Support Desk', N'Support', 0, 1, 5, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6164205' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelContacts] ([Id], [HotelId], [ContactType], [ContactValue], [ContactPersonName], [Department], [IsPrimary], [IsVerified], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'863199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Website', N'https://www.sunshinehotel.com', NULL, N'Marketing', 0, 1, 6, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6164205' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelContacts] ([Id], [HotelId], [ContactType], [ContactValue], [ContactPersonName], [Department], [IsPrimary], [IsVerified], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'873199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'ManagerMobile', N'+91-90000-11000', N'Amit Sharma', N'Management', 0, 1, 7, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6164205' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelDepartments] ([Id], [HotelId], [DepartmentCode], [DepartmentName], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'963199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'FD', N'Front Desk', N'Reception and guest check-in operations', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6274273' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelDepartments] ([Id], [HotelId], [DepartmentCode], [DepartmentName], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'973199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'HK', N'Housekeeping', N'Room cleaning and inventory readiness', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6274273' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelDepartments] ([Id], [HotelId], [DepartmentCode], [DepartmentName], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'983199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'FNB', N'Food and Beverage', N'Restaurant and in-room dining', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6274273' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelDepartments] ([Id], [HotelId], [DepartmentCode], [DepartmentName], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'993199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'MAINT', N'Maintenance', N'Property upkeep and equipment maintenance', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6274273' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelIntegrationSettings] ([Id], [HotelId], [IntegrationType], [ProviderName], [ExternalHotelCode], [ApiBaseUrl], [ApiKeyReference], [SecretReference], [WebhookUrl], [Environment], [IsEnabled], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'943199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'PaymentGateway', N'Razorpay', N'SUNSHINE-PUNE', N'https://api.razorpay.com/v1', N'kv/razorpay/api-key', N'kv/razorpay/secret', N'https://api.AtithiSuite_V1.com/webhooks/razorpay', N'Sandbox', 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6263930' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[HotelIntegrationSettings] ([Id], [HotelId], [IntegrationType], [ProviderName], [ExternalHotelCode], [ApiBaseUrl], [ApiKeyReference], [SecretReference], [WebhookUrl], [Environment], [IsEnabled], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'953199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Maps', N'Google Maps', N'SUNSHINE-PUNE', N'https://maps.googleapis.com', N'kv/google/maps-key', NULL, NULL, N'Production', 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6263930' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[HotelMediaAssets] ([Id], [HotelId], [AssetType], [FileName], [FileUrl], [FileStoragePath], [ContentType], [FileSizeInBytes], [AltText], [DisplayOrder], [IsPrimary], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'913199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'HotelLogo', N'logo.png', N'/uploads/hotels/htl001/logo.png', N'hotels/htl001/logo.png', N'image/png', 24576, N'Sunshine Grand Hotel logo', 1, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6234008' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelMediaAssets] ([Id], [HotelId], [AssetType], [FileName], [FileUrl], [FileStoragePath], [ContentType], [FileSizeInBytes], [AltText], [DisplayOrder], [IsPrimary], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'923199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'HeaderImage', N'header.jpg', N'/uploads/hotels/htl001/header.jpg', N'hotels/htl001/header.jpg', N'image/jpeg', 204800, N'Sunshine Grand Hotel exterior', 2, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6234008' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelNotificationSettings] ([Id], [HotelId], [SendBookingConfirmationEmail], [SendBookingConfirmationSms], [SendBookingConfirmationWhatsApp], [SendCheckInReminder], [SendCheckoutReminder], [SendCancellationNotification], [SenderEmailName], [ReplyToEmail], [SmsSenderId], [WhatsAppBusinessNumber], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'933199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 1, 1, 1, 1, 1, 1, N'Sunshine Grand Hotel', N'reservations@sunshinehotel.com', N'SUNHTL', N'+91-98765-43210', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6243988' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[HotelNumberSequences] ([Id], [HotelId], [SequenceType], [Prefix], [Suffix], [StartingNumber], [CurrentNumber], [NumberLength], [ResetFrequency], [LastResetDate], [FormatPreview], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'8d3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Booking', N'BK', NULL, 1, 102, 6, N'Yearly', CAST(N'2026-01-01' AS Date), N'BK-2026-000100', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6224040' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[HotelNumberSequences] ([Id], [HotelId], [SequenceType], [Prefix], [Suffix], [StartingNumber], [CurrentNumber], [NumberLength], [ResetFrequency], [LastResetDate], [FormatPreview], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'8e3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Invoice', N'INV', NULL, 1, 100, 6, N'Yearly', CAST(N'2026-01-01' AS Date), N'INV-2026-000100', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6224040' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[HotelNumberSequences] ([Id], [HotelId], [SequenceType], [Prefix], [Suffix], [StartingNumber], [CurrentNumber], [NumberLength], [ResetFrequency], [LastResetDate], [FormatPreview], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'8f3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Receipt', N'RCT', NULL, 1, 100, 6, N'Yearly', CAST(N'2026-01-01' AS Date), N'RCT-2026-000100', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6224040' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[HotelNumberSequences] ([Id], [HotelId], [SequenceType], [Prefix], [Suffix], [StartingNumber], [CurrentNumber], [NumberLength], [ResetFrequency], [LastResetDate], [FormatPreview], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'903199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Guest', N'GST', NULL, 1, 100, 6, N'Never', NULL, N'GST-000100', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6224040' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[HotelOperationalSettings] ([Id], [HotelId], [DefaultCheckInTime], [DefaultCheckoutTime], [EarlyCheckInAllowed], [LateCheckoutAllowed], [MinimumBookingNights], [MaximumBookingNights], [AdvanceBookingDays], [SameDayBookingAllowed], [AutoRoomAssignment], [OverbookingAllowed], [HousekeepingRequiredBeforeCheckIn], [DefaultRoomStatusOnCheckout], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'8a3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', CAST(N'14:00:00' AS Time), CAST(N'11:00:00' AS Time), 1, 1, 1, 5, 364, 1, 1, 0, 1, N'Dirty', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6194123' AS DateTime2), N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-08T17:40:21.6755028' AS DateTime2))
GO
INSERT [dbo].[Hotels] ([HotelId], [OwnerId], [HotelCode], [HotelName], [LegalName], [PropertyTypeId], [Description], [StarRating], [EstablishedYear], [DefaultCurrencyCode], [TimeZoneId], [DefaultLanguageCode], [Status], [IsDefaultHotel], [DisplayOrder], [Remarks], [IsActive], [CreatedOnUtc], [CreatedBy], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'22222222-2222-2222-2222-222222222222', N'HTL001', N'Sunshine Grand Hotel', N'Sunshine Grand Hospitality Pvt Ltd', 1, N'A modern business hotel with comfortable rooms, restaurant, and event facilities.', 4, 2016, N'INR', 1, N'en-IN', N'Active', 1, 1, N'Seed sample hotel', 1, CAST(N'2026-05-05T14:44:16.6134301' AS DateTime2), N'22222222-2222-2222-2222-222222222222', N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-09T01:27:41.2288064' AS DateTime2), 0, NULL, NULL)
GO
INSERT [dbo].[HotelStaffAssignments] ([Id], [HotelId], [UserId], [EmployeeId], [DepartmentId], [Designation], [CanAccessHotel], [IsPrimaryHotel], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'9a3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'22222222-2222-2222-2222-222222222222', N'EMP-HTL001-001', N'963199e3-9048-f111-805d-d46a6aaae202', N'Hotel Owner', 1, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6429574' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[HotelStaffAssignments] ([Id], [HotelId], [UserId], [EmployeeId], [DepartmentId], [Designation], [CanAccessHotel], [IsPrimaryHotel], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'9b3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'44444444-4444-4444-4444-444444444444', N'EMP-HTL001-002', N'963199e3-9048-f111-805d-d46a6aaae202', N'Front Desk Associate', 1, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6429574' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[HotelTaxRegistrations] ([Id], [HotelId], [TaxRegistrationType], [TaxRegistrationNumber], [BusinessIdType], [BusinessIdNumber], [LegalBillingName], [PlaceOfSupply], [StateCode], [EffectiveFrom], [EffectiveTo], [IsDefault], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'883199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'GST', N'27ABCDE1234F1Z5', N'PAN', N'ABCDE1234F', N'Sunshine Grand Hospitality Pvt Ltd', N'Maharashtra', N'27', CAST(N'2024-01-01' AS Date), NULL, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6184156' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[HotelTaxRegistrations] ([Id], [HotelId], [TaxRegistrationType], [TaxRegistrationNumber], [BusinessIdType], [BusinessIdNumber], [LegalBillingName], [PlaceOfSupply], [StateCode], [EffectiveFrom], [EffectiveTo], [IsDefault], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'893199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'FSSAI', N'10019022001234', NULL, NULL, N'Sunshine Grand Hospitality Pvt Ltd', N'Maharashtra', N'27', CAST(N'2024-01-01' AS Date), NULL, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.6184156' AS DateTime2), NULL, NULL, 0)
GO
SET IDENTITY_INSERT [dbo].[MealPlans] ON 
GO
INSERT [dbo].[MealPlans] ([Id], [MealPlanCode], [MealPlanName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (1, N'EP', N'European Plan', N'Room only', 1, N'Active', CAST(N'2026-05-05T14:44:16.5294690' AS DateTime2), 0)
GO
INSERT [dbo].[MealPlans] ([Id], [MealPlanCode], [MealPlanName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (2, N'CP', N'Continental Plan', N'Room with breakfast', 2, N'Active', CAST(N'2026-05-05T14:44:16.5294690' AS DateTime2), 0)
GO
INSERT [dbo].[MealPlans] ([Id], [MealPlanCode], [MealPlanName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (3, N'MAP', N'Modified American Plan', N'Room with breakfast and one major meal', 3, N'Active', CAST(N'2026-05-05T14:44:16.5294690' AS DateTime2), 0)
GO
SET IDENTITY_INSERT [dbo].[MealPlans] OFF
GO
INSERT [dbo].[NotificationTemplates] ([Id], [HotelId], [TemplateCode], [TemplateName], [TemplateType], [Channel], [Subject], [Body], [VariablesJson], [IsDefault], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [LanguageCode]) VALUES (N'ce3299e3-9048-f111-805d-d46a6aaae202', NULL, N'BOOKING_CONFIRMATION', N'Global Booking Confirmation Email', N'BookingConfirmation', N'Email', N'Your booking is confirmed', N'Dear {{guestName}}, your booking {{bookingCode}} is confirmed.', N'["guestName","bookingCode"]', 1, N'Active', N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-05T14:44:16.9356813' AS DateTime2), NULL, NULL, 0, NULL)
GO
INSERT [dbo].[NotificationTemplates] ([Id], [HotelId], [TemplateCode], [TemplateName], [TemplateType], [Channel], [Subject], [Body], [VariablesJson], [IsDefault], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [LanguageCode]) VALUES (N'cf3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'BOOKING_CONFIRMATION', N'Hotel Booking Confirmation Email', N'BookingConfirmation', N'Email', N'Your Sunshine Grand booking is confirmed', N'Dear {{guestName}}, Sunshine Grand Hotel has confirmed booking {{bookingCode}}.', N'["guestName","bookingCode"]', 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9356813' AS DateTime2), NULL, NULL, 0, NULL)
GO
INSERT [dbo].[NotificationTemplates] ([Id], [HotelId], [TemplateCode], [TemplateName], [TemplateType], [Channel], [Subject], [Body], [VariablesJson], [IsDefault], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [LanguageCode]) VALUES (N'd03299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'CHECKIN_REMINDER', N'Check-in Reminder WhatsApp', N'CheckInReminder', N'WhatsApp', NULL, N'Your check-in at Sunshine Grand Hotel is tomorrow. We look forward to hosting you.', N'["guestName","checkInDate"]', 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9356813' AS DateTime2), NULL, NULL, 0, NULL)
GO
SET IDENTITY_INSERT [dbo].[PaymentMethods] ON 
GO
INSERT [dbo].[PaymentMethods] ([Id], [PaymentMethodCode], [PaymentMethodName], [RequiresReferenceNumber], [IsOnline], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (1, N'CASH', N'Cash', 0, 0, 1, N'Active', CAST(N'2026-05-05T14:44:16.5214353' AS DateTime2), 0)
GO
INSERT [dbo].[PaymentMethods] ([Id], [PaymentMethodCode], [PaymentMethodName], [RequiresReferenceNumber], [IsOnline], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (2, N'CARD', N'Credit/Debit Card', 1, 0, 2, N'Active', CAST(N'2026-05-05T14:44:16.5214353' AS DateTime2), 0)
GO
INSERT [dbo].[PaymentMethods] ([Id], [PaymentMethodCode], [PaymentMethodName], [RequiresReferenceNumber], [IsOnline], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (3, N'UPI', N'UPI', 1, 1, 3, N'Active', CAST(N'2026-05-05T14:44:16.5214353' AS DateTime2), 0)
GO
INSERT [dbo].[PaymentMethods] ([Id], [PaymentMethodCode], [PaymentMethodName], [RequiresReferenceNumber], [IsOnline], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (4, N'NETBANKING', N'Net Banking', 1, 1, 4, N'Active', CAST(N'2026-05-05T14:44:16.5214353' AS DateTime2), 0)
GO
INSERT [dbo].[PaymentMethods] ([Id], [PaymentMethodCode], [PaymentMethodName], [RequiresReferenceNumber], [IsOnline], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (5, N'WALLET', N'Digital Wallet', 1, 1, 5, N'Active', CAST(N'2026-05-05T14:44:16.5214353' AS DateTime2), 0)
GO
SET IDENTITY_INSERT [dbo].[PaymentMethods] OFF
GO
INSERT [dbo].[Payments] ([PaymentId], [BookingId], [Provider], [TransactionId], [Amount], [Status], [PaidAt]) VALUES (N'cccccccc-cccc-cccc-cccc-cccccccccccc', N'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', N'Razorpay', N'pay_seed_0001', CAST(12320.00 AS Decimal(18, 2)), N'Success', CAST(N'2026-04-25T14:44:16.9531199' AS DateTime2))
GO
INSERT [dbo].[PromoCodeRatePlans] ([PromoCodeId], [HotelId], [RatePlanId]) VALUES (N'aaaaaaaa-0000-0000-0000-000000003101', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000002101')
GO
INSERT [dbo].[PromoCodeRatePlans] ([PromoCodeId], [HotelId], [RatePlanId]) VALUES (N'aaaaaaaa-0000-0000-0000-000000003101', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000002102')
GO
INSERT [dbo].[PromoCodeRatePlans] ([PromoCodeId], [HotelId], [RatePlanId]) VALUES (N'aaaaaaaa-0000-0000-0000-000000003102', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000002101')
GO
INSERT [dbo].[PromoCodeRoomTypes] ([PromoCodeId], [HotelId], [RoomTypeId]) VALUES (N'aaaaaaaa-0000-0000-0000-000000003101', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101')
GO
INSERT [dbo].[PromoCodeRoomTypes] ([PromoCodeId], [HotelId], [RoomTypeId]) VALUES (N'aaaaaaaa-0000-0000-0000-000000003101', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102')
GO
INSERT [dbo].[PromoCodeRoomTypes] ([PromoCodeId], [HotelId], [RoomTypeId]) VALUES (N'aaaaaaaa-0000-0000-0000-000000003102', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103')
GO
INSERT [dbo].[PromoCodes] ([Id], [HotelId], [PromoCode], [PromoName], [Description], [DiscountType], [DiscountValue], [MinimumBookingAmount], [MaximumDiscountAmount], [ValidFrom], [ValidTo], [UsageLimit], [PerCustomerLimit], [IsPublic], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [UsedCount]) VALUES (N'aaaaaaaa-0000-0000-0000-000000003101', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'STAYMORE', N'Stay More Save More', N'Percentage discount for longer stays', N'Percentage', CAST(10.00 AS Decimal(18, 2)), CAST(10000.00 AS Decimal(18, 2)), CAST(3000.00 AS Decimal(18, 2)), CAST(N'2026-05-04T14:44:16.9316313' AS DateTime2), CAST(N'2026-08-03T14:44:16.9316313' AS DateTime2), 500, 2, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9316313' AS DateTime2), NULL, NULL, 0, NULL)
GO
INSERT [dbo].[PromoCodes] ([Id], [HotelId], [PromoCode], [PromoName], [Description], [DiscountType], [DiscountValue], [MinimumBookingAmount], [MaximumDiscountAmount], [ValidFrom], [ValidTo], [UsageLimit], [PerCustomerLimit], [IsPublic], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [UsedCount]) VALUES (N'aaaaaaaa-0000-0000-0000-000000003102', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'WEEKEND750', N'Weekend Saver', N'Fixed weekend discount', N'FixedAmount', CAST(750.00 AS Decimal(18, 2)), CAST(5000.00 AS Decimal(18, 2)), CAST(750.00 AS Decimal(18, 2)), CAST(N'2026-05-04T14:44:16.9316313' AS DateTime2), CAST(N'2026-07-04T14:44:16.9316313' AS DateTime2), 300, 1, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9316313' AS DateTime2), NULL, NULL, 0, NULL)
GO
SET IDENTITY_INSERT [dbo].[PropertyTypes] ON 
GO
INSERT [dbo].[PropertyTypes] ([Id], [PropertyTypeCode], [PropertyTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (1, N'HOTEL', N'Hotel', N'Full-service hotel property', 1, N'Active', CAST(N'2026-05-05T14:44:16.5194269' AS DateTime2), 0)
GO
INSERT [dbo].[PropertyTypes] ([Id], [PropertyTypeCode], [PropertyTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (2, N'RESORT', N'Resort', N'Leisure resort property', 2, N'Active', CAST(N'2026-05-05T14:44:16.5194269' AS DateTime2), 0)
GO
INSERT [dbo].[PropertyTypes] ([Id], [PropertyTypeCode], [PropertyTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (3, N'BOUTIQUE', N'Boutique Hotel', N'Small premium boutique property', 3, N'Active', CAST(N'2026-05-05T14:44:16.5194269' AS DateTime2), 0)
GO
INSERT [dbo].[PropertyTypes] ([Id], [PropertyTypeCode], [PropertyTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (4, N'SERVICED_APT', N'Serviced Apartment', N'Apartment-style serviced accommodation', 4, N'Active', CAST(N'2026-05-05T14:44:16.5194269' AS DateTime2), 0)
GO
INSERT [dbo].[PropertyTypes] ([Id], [PropertyTypeCode], [PropertyTypeName], [Description], [DisplayOrder], [Status], [CreatedOnUtc], [IsDeleted]) VALUES (5, N'HOMESTAY', N'Homestay', N'Homestay or guest house property', 5, N'Active', CAST(N'2026-05-05T14:44:16.5194269' AS DateTime2), 0)
GO
SET IDENTITY_INSERT [dbo].[PropertyTypes] OFF
GO
INSERT [dbo].[RatePlans] ([Id], [HotelId], [RatePlanCode], [RatePlanName], [Description], [MealPlanId], [CancellationPolicyId], [NoShowPolicyId], [IsRefundable], [PayAtHotelAllowed], [OnlinePaymentRequired], [MinimumStayNights], [MaximumStayNights], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'aaaaaaaa-0000-0000-0000-000000002101', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'FLEX', N'Flexible Rate', N'Best available flexible rate', 1, 1, 3, 1, 1, 0, 1, 30, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9166222' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RatePlans] ([Id], [HotelId], [RatePlanCode], [RatePlanName], [Description], [MealPlanId], [CancellationPolicyId], [NoShowPolicyId], [IsRefundable], [PayAtHotelAllowed], [OnlinePaymentRequired], [MinimumStayNights], [MaximumStayNights], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'aaaaaaaa-0000-0000-0000-000000002102', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'BB', N'Bed and Breakfast', N'Rate inclusive of breakfast', 2, 1, 3, 1, 1, 0, 1, 30, 2, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9166222' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'10000000-0000-0000-0000-000000000001', N'11111111-1111-1111-1111-111111111111', N'seed-admin-refresh-token-expired', CAST(N'2026-05-04T14:44:16.5179254' AS DateTime2), CAST(N'2026-04-27T14:44:16.5179254' AS DateTime2), CAST(N'2026-05-03T14:44:16.5179254' AS DateTime2), NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'10000000-0000-0000-0000-000000000002', N'22222222-2222-2222-2222-222222222222', N'seed-owner-refresh-token-expired', CAST(N'2026-05-04T14:44:16.5179254' AS DateTime2), CAST(N'2026-04-27T14:44:16.5179254' AS DateTime2), CAST(N'2026-05-03T14:44:16.5179254' AS DateTime2), NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'1ea3df32-fa69-4099-9017-01462968f89e', N'11111111-1111-1111-1111-111111111111', N'uE6dOaocrPpBxjHGGJfrVf34OgVCuuzZkiShlrfmSp+y13czl8WEoQawpNNaRPXxM1wDDOas+s43sAS0jWPS0w==', CAST(N'2026-05-15T05:58:06.3452799' AS DateTime2), CAST(N'2026-05-08T05:58:06.3452885' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'cda3b739-de27-4690-8a26-01a425d1171e', N'11111111-1111-1111-1111-111111111111', N'ylWgHux+tx1+OaxgMtt5ybYV9rOQYtfFajo72Gjoi7KjrUx3A2Mj0JNThYCLbW8L5FXeSNXxk+kknTEs/r3/VQ==', CAST(N'2026-05-13T18:15:22.5697415' AS DateTime2), CAST(N'2026-05-06T18:15:22.5697519' AS DateTime2), CAST(N'2026-05-06T18:18:01.2133572' AS DateTime2), NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'4acaf258-5415-484b-b784-020dea9a97f2', N'11111111-1111-1111-1111-111111111111', N'I7N2/+W+Q2AlGd7YLCWwo0fEDaCQT6wgkje1IYIM8LjO7Qt8Tj1HcnmmJTp6WLWa10A2RfMopDEgwQYE1D3bqw==', CAST(N'2026-05-15T04:44:58.7672599' AS DateTime2), CAST(N'2026-05-08T04:44:58.7672761' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'c54a9a3d-d6bc-437d-88cc-063ff21e3918', N'11111111-1111-1111-1111-111111111111', N'DliEy4NsfQABYznh0aYXBlsWU/9Y6U42UkG3sID+bQ/FvVCpafFZuXi40B7jue/ES3HRjuRpk0s/3KnUBMNUJQ==', CAST(N'2026-05-15T16:07:53.3611006' AS DateTime2), CAST(N'2026-05-08T16:07:53.3613695' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'2d5f646a-17d4-4f5d-9139-09c5bc2cca29', N'11111111-1111-1111-1111-111111111111', N'kxQZUsbiP8VpqKP0LlvsGFW61Lx/mCStEvY2RIWtc0QwH3jCuimyUA9uCy2MGheNa/WPCQU8YPOPrylFrEYeDg==', CAST(N'2026-05-13T14:24:38.8977600' AS DateTime2), CAST(N'2026-05-06T14:24:38.8977683' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'77a1153b-7ebe-4fea-a0e5-120487344bec', N'11111111-1111-1111-1111-111111111111', N'OsYvKvj1LcZDnm4WMqQPjyvByyg0QSU/UG9130KDbNA/gkwd+SiyBnK3Z7RA8IIFzXgYoLKY2v1q6JsqvVv3yw==', CAST(N'2026-05-15T08:10:19.9440429' AS DateTime2), CAST(N'2026-05-08T08:10:19.9442122' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'ab6bcf2d-130f-40f0-87ba-1265614e8ccf', N'11111111-1111-1111-1111-111111111111', N'xsQwnBgbAUhbY+Af0RT/OURj/CDwE2ZHjY4CViPtzBpo+mrxjbB5loEJLsLHsm3Rzuo9ewJ/idH4eJZXx57Q4w==', CAST(N'2026-05-12T16:33:51.3332615' AS DateTime2), CAST(N'2026-05-05T16:33:51.3332748' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'f1b91731-ef1b-4e71-a9c7-142020b00f29', N'11111111-1111-1111-1111-111111111111', N'Xg0PFmruq9+CppzHOHcVp84LBtYeLt9/TW/aiozaYygmcjD1iSFUdQiqXAjLmO8MgM5xI73PFdGfDqjEZMdcMw==', CAST(N'2026-05-17T04:53:15.2698288' AS DateTime2), CAST(N'2026-05-10T04:53:15.2701306' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'e903a5cb-7e79-485e-8d4d-157a9325e337', N'11111111-1111-1111-1111-111111111111', N'n8kdUji3CwTxvIC81MmXXySKX9xsqy/N6bz0rBC9oGd0ysJU8q2armJHhqznWRRB9BppVmq8WMoJrqk36LU6rw==', CAST(N'2026-05-15T05:36:34.1701939' AS DateTime2), CAST(N'2026-05-08T05:36:34.1702048' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'dc3c860c-5821-4fa2-8fde-159b892fcce5', N'11111111-1111-1111-1111-111111111111', N'RjUMBqyK8UCNM50VulAZXNNsCscrm0CUiRZDDphRqDPjQPAKz/zVnCckXh6lqjsdAGimKnCnwmG6lp9yUvrQiA==', CAST(N'2026-05-15T16:17:55.8751461' AS DateTime2), CAST(N'2026-05-08T16:17:55.8751525' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'5a314c5b-12d3-445f-93b7-198067efaf10', N'11111111-1111-1111-1111-111111111111', N'P9H2Lp3LHkEt87u3qjLT7m9kXnIbmXTmypH6TSTCuYXwEIsf0n7xsfhFXPPzux3zB6m3V3jlkbKwo/qRGcJKng==', CAST(N'2026-05-13T14:10:51.7119207' AS DateTime2), CAST(N'2026-05-06T14:10:51.7119392' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'c885c4c0-1a09-46d0-a644-1b5c886a5627', N'11111111-1111-1111-1111-111111111111', N'LF4ZS6gAjino1aEwVIqF0tSNRPgbZscW1jRo/CY/saIs4OA9aYQnDUJLV0iCFwcrIds/IrA88wW4vn6BfVNO2A==', CAST(N'2026-05-13T16:52:19.5099607' AS DateTime2), CAST(N'2026-05-06T16:52:19.5099645' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'2bfa6d6e-cfc7-42b8-ad38-26b6700ed906', N'11111111-1111-1111-1111-111111111111', N'gekGNLEtg6i9N8c8Bik3Z3coDBjyO5Cx9Xx2OenbU6xzuQ4p8yc4xs/VguM72lP7uhPWgUC573nepb3DB67fJQ==', CAST(N'2026-05-16T02:29:46.2873349' AS DateTime2), CAST(N'2026-05-09T02:29:46.2873507' AS DateTime2), CAST(N'2026-05-09T02:47:31.1324155' AS DateTime2), N'cXnuIh0o+wDa17HkgL38idhez7ULaama0PKKhRMdK5hbOP7fnJ+rpGELFwOBY05vVJEaPsPwPEgbqtSyW0CCpw==')
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'd2d31365-ea4b-42a1-879d-27fa3d68fc49', N'11111111-1111-1111-1111-111111111111', N'UHxsTeDs2YE1LVkp+7xAicX/V4CGjxqE71MNmGxvXv3Mx02H2UFWhr7/++xrP+mI1Aj6wS41AaY5M5+c/IAAtA==', CAST(N'2026-05-13T16:14:07.8861017' AS DateTime2), CAST(N'2026-05-06T16:14:07.8861396' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'38f8e825-0014-4906-a71b-2c27155efe4a', N'11111111-1111-1111-1111-111111111111', N'ND0oHB802a3VomdqPFSbdN0LdCM8kBjqBHY/9RGzo3pd7m1dc9DlhenuUgMrVsbB57O7UlHDScthehGrO9nlPg==', CAST(N'2026-05-17T07:06:50.4046344' AS DateTime2), CAST(N'2026-05-10T07:06:50.4054714' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'4a91972e-eb7f-44a6-ba99-2deaef93be08', N'11111111-1111-1111-1111-111111111111', N'inlKgWhCIkXASAA8hzTxANoe6m9u36Vv9F4DsxECtQ7kCuYKw9gZVPQoLfJ8eU7AKjn2qs1gbfVrkn2AwRFO3A==', CAST(N'2026-05-12T15:28:15.7921902' AS DateTime2), CAST(N'2026-05-05T15:28:15.7921963' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'9d29453b-1202-4680-89ce-304ab5f54076', N'11111111-1111-1111-1111-111111111111', N'GjiikQK3yZvgITDl+5lH+mvY0f8Bdn9+FwqjC7ijZtaAFy3GSBttD5jiaFpJqAyBJ9J0uIyvi34S8I9vuz5F3w==', CAST(N'2026-05-15T04:24:50.6005669' AS DateTime2), CAST(N'2026-05-08T04:24:50.6005848' AS DateTime2), CAST(N'2026-05-08T04:44:58.7355180' AS DateTime2), N'I7N2/+W+Q2AlGd7YLCWwo0fEDaCQT6wgkje1IYIM8LjO7Qt8Tj1HcnmmJTp6WLWa10A2RfMopDEgwQYE1D3bqw==')
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'2eb393b0-4851-4966-950f-34dc8c45b714', N'11111111-1111-1111-1111-111111111111', N'QWuFhMUkRFmq+7mCf3mffz8DOyuMd671/QMarw9r2QfgyyJdf+ecYMWN1HYQqHbBLB4vMpUmMIuR/BM2QsymvA==', CAST(N'2026-05-13T16:21:09.5595399' AS DateTime2), CAST(N'2026-05-06T16:21:09.5595451' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'61c47777-fe3d-42ec-84e2-357a2aaf3955', N'11111111-1111-1111-1111-111111111111', N'wMVlfSng09IfbRcz5g3DW6z2hxJbIaT9597N+C47mnA2Dk6A8pxnpJgRPTBwxzdaPfkwstnUT0Gwiz6HmhZOVA==', CAST(N'2026-05-15T09:15:16.9557008' AS DateTime2), CAST(N'2026-05-08T09:15:16.9558620' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'7ca53997-84f9-4794-9aa6-3b61bd742883', N'11111111-1111-1111-1111-111111111111', N'ZDsagYIsezXjj7ZH+AK+e9jBqMxLbcjR34akn26SQhAAC8eSHCQc9YXWO12sGo35ICpq4WhbDXRABBQY4a4v+w==', CAST(N'2026-05-13T16:43:17.5393296' AS DateTime2), CAST(N'2026-05-06T16:43:17.5393337' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'036a8564-3fd0-4f18-9f4b-40b65e16a0cf', N'11111111-1111-1111-1111-111111111111', N'A/08qP3R7k906CT4PR/CY/ZMDPMuthumyysAc/6K4tdZaTaebhEu725/TsBpttq2r8NFU7vwmV0tYI79R7MFVQ==', CAST(N'2026-05-16T02:15:58.3674184' AS DateTime2), CAST(N'2026-05-09T02:15:58.3676738' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'0b5e7e87-f266-4570-8eef-465f34de42d5', N'11111111-1111-1111-1111-111111111111', N'O23o5nloZdwLjzbrFbKyP3HBcKzS4myewuzIybdcHd5Z/ggL1dpWXugAUBOgRgPOQUXttYmbGebd358K03g8fA==', CAST(N'2026-05-13T14:21:52.9577096' AS DateTime2), CAST(N'2026-05-06T14:21:52.9577137' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'018ff678-5b09-4849-aec7-4784bead1ac5', N'11111111-1111-1111-1111-111111111111', N'ElVr2Hj2Ic9a2vxwIYSuxr2hYOVbAF/02vJh85VH7Qa/XmSs1YaC9U3M+UlgK6DdqjelJ3KSLjIJGZhN7pvfUg==', CAST(N'2026-05-13T14:27:18.9509202' AS DateTime2), CAST(N'2026-05-06T14:27:18.9509272' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'8bb69812-a866-4633-9b84-4f61d10d7f8b', N'11111111-1111-1111-1111-111111111111', N'5vKeKoniZYnU+UaFpYxxjj6GlPPfmGjHOD3a2WWN3amshcYZoOSTiFa5Yv25bP79yOehivEjxXHdAsIG8+RlFg==', CAST(N'2026-05-13T17:47:43.3989096' AS DateTime2), CAST(N'2026-05-06T17:47:43.3989198' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'200b1c31-e493-479d-9217-4fb1901c7c90', N'11111111-1111-1111-1111-111111111111', N'dl8Mm3EwXS5lTM+CfYvqc7NExH4MTo6pJhOutIuPop1a+mYuiUt7LalTNQsluq+caghI00W2oDtwR5aACD4d8Q==', CAST(N'2026-05-13T01:42:40.5813321' AS DateTime2), CAST(N'2026-05-06T01:42:40.5813545' AS DateTime2), CAST(N'2026-05-06T02:02:44.6601608' AS DateTime2), N'aBK+dirkTwBZGn/1G6PlvGTmD6yzD7kJN9QIxpUp/dMdknSssGtcGTuiZf3KpLBoB347uw8a0mDP9e/sezMaiQ==')
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'66d04dda-1266-4215-9b65-5145cdbb6ea2', N'11111111-1111-1111-1111-111111111111', N'ovZHJ3OS8gTrOL5LvJLlqBUeI248eTP5JWGbYfJjhiPuPAiCfqs4rPFMrQibEZUmMMzUY+URPav03wLZ3YlH5g==', CAST(N'2026-05-13T16:32:06.6271502' AS DateTime2), CAST(N'2026-05-06T16:32:06.6271546' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'7ee24832-0c37-47d0-b118-57faca416aa3', N'11111111-1111-1111-1111-111111111111', N'uYZyqgsVMm3+KVyrjTM9BEfC0RqaoUNiAnwWsHfBr2g5oCxALw9wTQ0cixsgiVO72wMEkqO3bymcRZKarcIsvg==', CAST(N'2026-05-15T18:26:13.8917795' AS DateTime2), CAST(N'2026-05-08T18:26:13.8921133' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'9509a478-a2b2-48bc-86eb-5b4697573422', N'11111111-1111-1111-1111-111111111111', N'WUoF4bubOAP2DQBhCWkJJziX+51Ptmhcyu07otxFLrqmbYEVV7/ZdxuguYesPiYhYo7nnn3j2N+ZgDZ/W6pO8A==', CAST(N'2026-05-16T00:59:34.9118098' AS DateTime2), CAST(N'2026-05-09T00:59:34.9118176' AS DateTime2), CAST(N'2026-05-09T01:01:08.3021120' AS DateTime2), NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'924a8325-77c3-4a9b-b43d-5e507a7d4df7', N'11111111-1111-1111-1111-111111111111', N'FXpptDx4GTLX5oC1g6/FGNr4/+j/YdeTT3xiGGFel3CCWf4ryEHiebI6ZhLh8qpludIKNpHhavzp2NZTb4la7A==', CAST(N'2026-05-15T08:25:50.0942381' AS DateTime2), CAST(N'2026-05-08T08:25:50.0944594' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'eb304c26-1c59-4bbf-872d-5fc56e445349', N'11111111-1111-1111-1111-111111111111', N'ALk6li/LyTRgprCtPffWknSzBUe29Thx9o+FwYugdKBezoGJI9kCyfKXpgxUXu9NQ4ybV2O5e+b1YSL6/3WDlg==', CAST(N'2026-05-13T00:47:23.2771521' AS DateTime2), CAST(N'2026-05-06T00:47:23.2773065' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'98044414-bfa2-4c51-8c2f-6106234556f3', N'11111111-1111-1111-1111-111111111111', N'XGtGxGf/QfCDlz9ZroHPYXIbA0E0/GAADrwDMV20WOPqtVgxTDl94FIGawK18YsdTTfHZgy+RWW1YEOO/Gqo9w==', CAST(N'2026-05-13T01:11:55.8009286' AS DateTime2), CAST(N'2026-05-06T01:11:55.8009356' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'25b0aa7a-37dc-47bd-a416-61900546e984', N'11111111-1111-1111-1111-111111111111', N'iNSRScegTKcHLxbxH36MWUAaLXGHG+778VOc7mbRhRckL7b+XkKQZiUoA3eRk1Oc/gq4DJau1noeOp6mX7Gp2Q==', CAST(N'2026-05-17T05:29:39.3312957' AS DateTime2), CAST(N'2026-05-10T05:29:39.3313234' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'daa95e68-ef31-4bbe-984c-62b5177afce7', N'11111111-1111-1111-1111-111111111111', N'OxCwqH8u+E4ek7WCMgB18hPBaDcWnEiR8gUpcylkjbuAkabPdv2jfe18C1rLBKK2xtEIM5flawauN6GnPve6Ww==', CAST(N'2026-05-15T15:18:33.1695784' AS DateTime2), CAST(N'2026-05-08T15:18:33.1696349' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'89c0a16f-339b-482a-ba8f-6468c1c70fa2', N'11111111-1111-1111-1111-111111111111', N'6lr13QYMPektFAtt4z5ZwV1LUd1xW+B72UYDkDR2trgmEOqpZP9lKWXKvr/hN1qqwREkBUy1Tq0f0rH7qrgkog==', CAST(N'2026-05-15T07:47:38.3838252' AS DateTime2), CAST(N'2026-05-08T07:47:38.3839803' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'3d2c9c9a-f2ed-4252-b280-64b7b12a402c', N'11111111-1111-1111-1111-111111111111', N'vD2yuguJauInHhiyXYnXFDr7Pf1NnEajTAMj0sZS2jhJDkF4hB1mp+0p0+2Dp4iTgb5KuOYVoUvTGf9NE2OYOA==', CAST(N'2026-05-12T15:05:32.8111269' AS DateTime2), CAST(N'2026-05-05T15:05:32.8120015' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'22254cb7-5f87-4add-a711-66121d9083f1', N'11111111-1111-1111-1111-111111111111', N'37KuOM9DW89Wa+66W1UIo1IhPIo0o8ebVI7K1zyUwWWSUboEN7D5UMv6fqPV8mLr17rgYkLLNIUPUjznvrHJaQ==', CAST(N'2026-05-13T17:33:15.9220293' AS DateTime2), CAST(N'2026-05-06T17:33:15.9220364' AS DateTime2), CAST(N'2026-05-06T17:47:01.7493112' AS DateTime2), NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'8c594c16-c4bf-4807-ac53-664f7a8f73f6', N'11111111-1111-1111-1111-111111111111', N'WpxzQR86yeFXx1a2rAiKm0t4OjYu7QIY2nIq5Yx9KQ1DVJMKM8N9yjdXcCrKffX/D6wgOqT7ucyhA6gY7C3EbQ==', CAST(N'2026-05-12T15:30:29.1552962' AS DateTime2), CAST(N'2026-05-05T15:30:29.1553030' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'1c669deb-2be5-4ab1-86a9-6784de9b35a0', N'11111111-1111-1111-1111-111111111111', N'nGqqb1ctzhe0uyAnyF2D0ii4v5AHDnr3spJVsYN0E8YLZQ0UqATKTNGlPPf9MFPYUlc0oV6kcJD8dXlPWXbxqA==', CAST(N'2026-05-15T18:43:34.1116002' AS DateTime2), CAST(N'2026-05-08T18:43:34.1116188' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'86a35c98-a64e-4737-b963-74a48e130ddb', N'11111111-1111-1111-1111-111111111111', N'JlQrql7QS6ijxWcNkKWW3cavN1bF5VxrvleVsAb7SbfIrDtakkpLQsBkZtrFna+qF348S5Fkg3AViyYgvjsp8w==', CAST(N'2026-05-17T07:22:49.2891721' AS DateTime2), CAST(N'2026-05-10T07:22:49.2891887' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'8b0dc70a-2bda-43bf-b1ae-752860ed48d6', N'11111111-1111-1111-1111-111111111111', N'L32QEN0IZ5fdG3jqWof3v4uY9COMWKXulKb8JYYz2pAMVSLnCcOPNyQo62mlR3RHvbbBn84u+Dz0qHKTNTsfPg==', CAST(N'2026-05-13T17:48:07.6776834' AS DateTime2), CAST(N'2026-05-06T17:48:07.6776858' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'f1e21340-72ad-499d-9462-76d5cbf654a6', N'11111111-1111-1111-1111-111111111111', N'5DHPSCxGx+yZ8mZvqKi7P7fRMWzVcSOsZRcshDQUaXf6sVKQcEoHB6iZVg4fcxMHY5sKZNu29LZSnf6QRHKOcA==', CAST(N'2026-05-13T14:13:18.6709050' AS DateTime2), CAST(N'2026-05-06T14:13:18.6709102' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'24327d86-d8de-4acc-9cdb-7c15ec909522', N'11111111-1111-1111-1111-111111111111', N'0r9Rjh7iAw3NbHWPpYl6Zj4YJEr6lzniwyHVVjsqYgJBmP4Ar/lSi6kHWr+ZvvWYRfGqSf/iP7qcOuaNk7/6NA==', CAST(N'2026-05-17T03:53:03.9722030' AS DateTime2), CAST(N'2026-05-10T03:53:03.9722093' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'3ff9e975-85fc-4742-a5eb-7dd3f48cb5c2', N'11111111-1111-1111-1111-111111111111', N'oRipQKhcTGuTqDaqEBB0HcJ+0X6+U1plzuvLRgCLBTv/U/0DlJheoinHp+hFZL/N9z7PXHCXnXwVS77RUUWKnw==', CAST(N'2026-05-12T15:46:35.3943297' AS DateTime2), CAST(N'2026-05-05T15:46:35.3943708' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'38525543-6921-45a5-8e3f-7dec57d3533f', N'11111111-1111-1111-1111-111111111111', N'l9vXdkXYyC5RFtdiijCcZF6I5HD3qBiobAu2cCp4aPe9xVTW9jptiHuNOWbVpu9bNVnZv2akEkl3ceqRp444pA==', CAST(N'2026-05-13T16:57:15.3664822' AS DateTime2), CAST(N'2026-05-06T16:57:15.3664886' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'0e99ce1b-f955-4faa-88f0-80559aa96781', N'11111111-1111-1111-1111-111111111111', N'elP+qMOQK7JMz5fkk6C3u5xzIx+2zDF5G8aEAzzfNeigpGuNhDp4FLllXvjIjo1dsdqVuQlWqTfB8OEopd3hfQ==', CAST(N'2026-05-15T04:09:37.9682847' AS DateTime2), CAST(N'2026-05-08T04:09:37.9688251' AS DateTime2), CAST(N'2026-05-08T04:24:50.5429337' AS DateTime2), N'GjiikQK3yZvgITDl+5lH+mvY0f8Bdn9+FwqjC7ijZtaAFy3GSBttD5jiaFpJqAyBJ9J0uIyvi34S8I9vuz5F3w==')
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'd855f99c-5a35-4301-ada4-8167d4839ecd', N'11111111-1111-1111-1111-111111111111', N'P1eD69LQLfsAr781U1LNmZ8PpYNsCTE2cWhkSjSNGA5nu7eGbGzTG3TRsMo0ZSwfWSwa/RQeepMg6x1knTxfvg==', CAST(N'2026-05-15T20:19:33.2255202' AS DateTime2), CAST(N'2026-05-08T20:19:33.2255270' AS DateTime2), CAST(N'2026-05-08T20:19:41.5558112' AS DateTime2), NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'7d1fe8c4-768d-45f9-8df3-81fd51f63fd9', N'11111111-1111-1111-1111-111111111111', N'KpnPM9e77v1uNwOkVdSGhifIDSPqTUZgYLvYTFC0DUnAO/Oezvg1Hdv0LThckQHLehcomWvx3P3Yeey7X5/F2Q==', CAST(N'2026-05-15T20:17:07.4861106' AS DateTime2), CAST(N'2026-05-08T20:17:07.4861254' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'de8304a5-a157-4dec-9bd3-8370e99e1d7a', N'11111111-1111-1111-1111-111111111111', N'uzrFBO7nHFogDKpMbkMxmeN4pEloDkL9j0eisER6YDqHUgpxphgeAzGDPP9heLgofCV1LcYsKyd//WJoXDls5g==', CAST(N'2026-05-17T05:10:41.9583980' AS DateTime2), CAST(N'2026-05-10T05:10:41.9584083' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'a5625a2d-5632-4d13-9212-857c49949d6b', N'11111111-1111-1111-1111-111111111111', N'e6E2SkQE9I8lS48WlUTrg6GVQkTs1pqrxBHVBe1pBZSDju5xYFfa1oVBa7r32gUN2e5l92I3yA7GEgFNn9YTeQ==', CAST(N'2026-05-16T00:56:42.1541262' AS DateTime2), CAST(N'2026-05-09T00:56:42.1543989' AS DateTime2), CAST(N'2026-05-09T00:59:29.9754054' AS DateTime2), NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'c5e3949f-f748-4b4f-8528-883f35ba1e3d', N'11111111-1111-1111-1111-111111111111', N'GNZE7lwuhlRH2BQ/KfYnnd+Z7bOGbYeDNKlcV7Dh1OQW1b8SldVGC6FgfucKVmH5bM3pyrk7EUXTOesoCbyPow==', CAST(N'2026-05-17T05:15:31.7738408' AS DateTime2), CAST(N'2026-05-10T05:15:31.7738685' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'bda2ccd1-cae1-41da-934d-8ebe90348d94', N'11111111-1111-1111-1111-111111111111', N'F1whfi0wz/3P05ro1CxKnnNF5u4TyXpXj0pQID8qc11OMonrJnvGEoHBO/mnYPquTgs/c0zRj5KdABMRyrZ+hA==', CAST(N'2026-05-15T17:27:49.5923179' AS DateTime2), CAST(N'2026-05-08T17:27:49.5925036' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'd9cc9544-68ed-4926-a3fe-8f57eb36b7f4', N'11111111-1111-1111-1111-111111111111', N'mbP7shnURDmxuUv0rrHsyMqchYq794CISwZ+JVgt/BkOEuu7L+a/LgvfxihKVl5z+nWPrD6s8YBaXAK/CQj4LQ==', CAST(N'2026-05-15T20:11:58.7874406' AS DateTime2), CAST(N'2026-05-08T20:11:58.7874664' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'15021d0a-8f13-4030-b5fd-962c1aff73a3', N'11111111-1111-1111-1111-111111111111', N'Nm7SdJMN4UqtkqFwdbCR8+idm843SPMT3F2nLqMl/RBm0bMsitZ5Pe4WBHpcMfFeiNtjHOlMMtiA+4sLrUmU6w==', CAST(N'2026-05-15T13:47:31.3922255' AS DateTime2), CAST(N'2026-05-08T13:47:31.3922411' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'58c4cf71-2a8e-470f-8881-989379f0b66f', N'11111111-1111-1111-1111-111111111111', N'rLUefZpBmw+vh2TxoO2vp2//TXTLLY8p+MhP+KqMFl3LArLyaRxiCWrfp3wR+JU2Jzhk88mr/MNnQhSicDoOGQ==', CAST(N'2026-05-13T02:27:28.5621226' AS DateTime2), CAST(N'2026-05-06T02:27:28.5621580' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'e6a2aa43-a0d3-4e88-82c7-9a2f4d3092e3', N'11111111-1111-1111-1111-111111111111', N'Os7GhL3D9j2W+nd7SWSzjXKHrLTG8dLLQ+Vc1GhYemWWf+Hb34N5c+rIofm0ZG4NDZKggxrqJHrHVmBVD3at0w==', CAST(N'2026-05-13T14:12:08.9358899' AS DateTime2), CAST(N'2026-05-06T14:12:08.9358996' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'da0aef3c-71d6-4dce-b089-9fd93e999f2c', N'11111111-1111-1111-1111-111111111111', N'3DPdHzLkXVTOQ8jq/ltB5+0VQ/zXtEq8AOlzL5rYYYNe7Elg8rBAoROFmZV2MFFnzOwiYiqW2hHc8bVij5SNjA==', CAST(N'2026-05-13T14:25:00.0485778' AS DateTime2), CAST(N'2026-05-06T14:25:00.0485835' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'42a686cb-7332-44c5-b830-a34920cdf8e1', N'11111111-1111-1111-1111-111111111111', N'kbwi57D4FkfQTMoh+nXDpNb3R57Xbyog0hCiFjT5n+dpA1m7LMsK9kmFUsmh2yj5uwFqt8mNX4qDVPCWXYWgFQ==', CAST(N'2026-05-12T15:36:24.9316157' AS DateTime2), CAST(N'2026-05-05T15:36:24.9316262' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'0b558968-c093-4271-9aa3-a555bd0d8bec', N'11111111-1111-1111-1111-111111111111', N'DrZMrDCk2VGRl0rBkGu2NFpA+xRVlT5vUeEHDekbQ/+/cXetAnkCL5xnIFHizcg3rPcDVFcC/EnmDJuv0j9rnw==', CAST(N'2026-05-13T14:28:30.3427234' AS DateTime2), CAST(N'2026-05-06T14:28:30.3427280' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'4148f72c-6447-4c95-9296-a625f8fd5774', N'11111111-1111-1111-1111-111111111111', N'VCxd8pSTi+H/bjTQKLAepcO4uqGnUpyqhhHMeq05qcJbUJjPs4AuEEf44qqslJVg7jQUHpkcgGPYf/EdfEud9A==', CAST(N'2026-05-17T05:17:09.8191214' AS DateTime2), CAST(N'2026-05-10T05:17:09.8191301' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'52664a57-12ca-4fdf-8908-a8a5124cc70f', N'11111111-1111-1111-1111-111111111111', N'6JqTctJR1YhX/GtwQTwazhFJF2M3DjWAQ/Bv19mhDFC48nGWXm/2/FIC11+CCKLp0hnWzDcgUAAuwTDVFCqlsw==', CAST(N'2026-05-15T19:36:02.3966875' AS DateTime2), CAST(N'2026-05-08T19:36:02.3967153' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'7b1551f2-6234-49ff-8e49-ab37a0ac92e6', N'11111111-1111-1111-1111-111111111111', N'rqow3dPzos6fC/Ne2ByN+Svv3TPY++ilUZs/jb5Wxspjb2QwQA1RDTu32aBKoLRdcE9tU/5NInGHSeXL2JscLQ==', CAST(N'2026-05-15T07:08:55.0708992' AS DateTime2), CAST(N'2026-05-08T07:08:55.0710463' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'75169495-7d12-4238-aeb2-b0670059f65e', N'11111111-1111-1111-1111-111111111111', N'aGsMcfVAVIxyyGVU6We33SF37UGsNdFuWYgvYrqaCmDbObFTyEwtYESnVpoeqtvNkMcvKV96qMuvwxp3lelLyA==', CAST(N'2026-05-12T15:30:01.9430755' AS DateTime2), CAST(N'2026-05-05T15:30:01.9430806' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'b90be340-219f-452e-b668-b3ecedc16b0d', N'11111111-1111-1111-1111-111111111111', N'h7OatCjXR57DlszF937WSo63TtovRfK2gVRJE1hwyjUxoCjH5zO24pepwdTS+tGa5rJqKlO1YVUMmKiOE2h2ug==', CAST(N'2026-05-16T01:02:06.9240883' AS DateTime2), CAST(N'2026-05-09T01:02:06.9240974' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'6a4af7a0-e6e5-4a6f-8d49-b82c3977afc5', N'11111111-1111-1111-1111-111111111111', N'Kh6E41ttFeZvskDVPXz4Lgn1gtjTUtQ3FZixnjbkiTyzvywKBW1QtDRQgAv12tVt/8SoP/tw4dDcRQDr6SLXGQ==', CAST(N'2026-05-15T05:32:08.2231040' AS DateTime2), CAST(N'2026-05-08T05:32:08.2231412' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'dba63fa7-23c3-46fd-8b1f-bae8c45e7490', N'11111111-1111-1111-1111-111111111111', N'hmzU1/FfcnaAVbY3oG3IxE4OpDXdNlfcnn/6LmY5xw67m3YAcSgWiSSmmDf6OBCSp0dOe/OFnelv1MqDDSRVLQ==', CAST(N'2026-05-15T08:00:13.0828741' AS DateTime2), CAST(N'2026-05-08T08:00:13.0828906' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'eb37341e-3d88-4905-9550-bb4ab00722ca', N'11111111-1111-1111-1111-111111111111', N'LVWbiazt6PNGHbKHSL9jkNqpBWJ1g/CvdIyCZji+B94vV9hvIL86AgKFp4hWPWRBTr2tqNAqnwahZXKI6uTnxA==', CAST(N'2026-05-15T18:37:26.5441252' AS DateTime2), CAST(N'2026-05-08T18:37:26.5443652' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'13b0265a-dab4-461f-89a3-bdf45169c573', N'11111111-1111-1111-1111-111111111111', N'XSQXLcHsymiK7O82WXU+QujRX8tvxPFlHHenuAEmuPSpzHzza9eNeVEyxElU83Ow5pzsuSIbxJl2fiqyCS3rWQ==', CAST(N'2026-05-17T03:46:51.8185913' AS DateTime2), CAST(N'2026-05-10T03:46:51.8186040' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'f1034e3b-6f6e-44d5-8c1d-c136b159c4b5', N'11111111-1111-1111-1111-111111111111', N'hYUBRXBhSD0dx8OZhpV7WJPYk1OG0hUSRIbSnCvq+2c6cOkI/2MZzA9frB/mBgLdsUIRbgtmrDcmbu3hVCRkQg==', CAST(N'2026-05-12T15:31:29.9327127' AS DateTime2), CAST(N'2026-05-05T15:31:29.9327244' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'c330ac0b-3d82-464a-81d3-c2a5e139ee1d', N'11111111-1111-1111-1111-111111111111', N'dt9I9NcsxHJplMtUSFthpFeJfqClCCia3XfuqkxMLHYQfrk3J50VkanDrjEblCWDUgUZVe2bsxCDQhIufctsxA==', CAST(N'2026-05-13T16:47:12.6256978' AS DateTime2), CAST(N'2026-05-06T16:47:12.6257047' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'484bb46e-2b43-48a3-9c64-c5087eebb069', N'11111111-1111-1111-1111-111111111111', N'/ZajFfpH1CC7qxx1NZScCm3xrnQx210pAZTnsbunNzXdGioCCbnSq13ZQCNgN5QPvy+RinIuTuMZYlkguQIw+Q==', CAST(N'2026-05-15T17:31:25.9162620' AS DateTime2), CAST(N'2026-05-08T17:31:25.9162752' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'e37cf2bd-5ecb-495d-8ab0-c655713e591c', N'11111111-1111-1111-1111-111111111111', N'/O6O4yifoi6yE7QOftc9ZLvsyEO48PwfnUPh/rdOXrrEWU/HzhNosJO+J03FGGtOb3TBEJcqum1eYp6KNQBiCg==', CAST(N'2026-05-12T15:24:53.0849712' AS DateTime2), CAST(N'2026-05-05T15:24:53.0849876' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'cc965541-ce38-4e94-94d2-c731c88251cd', N'11111111-1111-1111-1111-111111111111', N'Rv/qI0QyoCmnGgs6HivZF0jF0UURmzJ8ykE0s2C5+aZceYhNvDmOeW1Fwa70MWkYxxIaXiJSUFSlR7Ei9m2dAg==', CAST(N'2026-05-15T18:06:46.7827268' AS DateTime2), CAST(N'2026-05-08T18:06:46.7828746' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'9424cfaa-3372-4da3-8aa6-ca037e75e5bb', N'11111111-1111-1111-1111-111111111111', N'JCl9BWYadDZwM+HrVwS+/A48UqzNFiSOnjNQWKcXs1ASfCzwGvFC/lu6sgEuASNfwEnMuYExjjHPphokGwOccA==', CAST(N'2026-05-15T16:28:35.4117686' AS DateTime2), CAST(N'2026-05-08T16:28:35.4117797' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'a634ca3e-0de9-432d-bf79-ca9b8900e85e', N'11111111-1111-1111-1111-111111111111', N'aBK+dirkTwBZGn/1G6PlvGTmD6yzD7kJN9QIxpUp/dMdknSssGtcGTuiZf3KpLBoB347uw8a0mDP9e/sezMaiQ==', CAST(N'2026-05-13T02:02:44.7128833' AS DateTime2), CAST(N'2026-05-06T02:02:44.7129343' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'50e50cab-6873-4087-8953-cb706efe01ad', N'11111111-1111-1111-1111-111111111111', N'cLQ1h68u4wS2TmFhNKOulzwQd+C6d22q7IfFd2T8TjCEt+zF7MiTCUZL9nan3WzAuHepSjJtTAi+jwGlHNsrJA==', CAST(N'2026-05-12T16:33:19.1406669' AS DateTime2), CAST(N'2026-05-05T16:33:19.1408345' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'5e5c0b0c-4269-4088-b35e-cce8d8b76130', N'11111111-1111-1111-1111-111111111111', N'nLC7jlqL+QmEh6rgtTyAoX1POXx0dQFNoGW+JjobeP/DccpsTFDJEHf0WBYMAb77fnHlHWoKB/k17DsvTLYsIQ==', CAST(N'2026-05-13T00:49:55.0632158' AS DateTime2), CAST(N'2026-05-06T00:49:55.0632364' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'189ef326-e9f1-42d6-b895-d1046b3b9a3e', N'11111111-1111-1111-1111-111111111111', N'8OvSPY75PpHw7QTGzX6c24U91lyrZ1hDol23ByEH+K8BR0ZvM9eR2cey50cl77EasxQ3813i1JbNv7BSK2EZUQ==', CAST(N'2026-05-15T20:14:42.3212636' AS DateTime2), CAST(N'2026-05-08T20:14:42.3214873' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'8cbae8a0-1189-416c-90b8-d810ac7cdca3', N'11111111-1111-1111-1111-111111111111', N'l/5behu/saVAxzz+gTqQ1I2y4hN3TMUQypqn9yHv7OQrlBTmHRhBeKtSm0tuxlwwKN1027NQCillSeYDe1DAFg==', CAST(N'2026-05-12T15:07:34.7560535' AS DateTime2), CAST(N'2026-05-05T15:07:34.7560675' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'3e561938-438d-4db2-bebe-d84959eeac18', N'11111111-1111-1111-1111-111111111111', N'ccuj0YBC887TLQZBa2laqLhcovH2SRpAUFXS1w7DphLGfyOXkvu1CLjEt96s59kWqbc67N7VFNniTaHkjPlaIg==', CAST(N'2026-05-15T06:22:08.4568707' AS DateTime2), CAST(N'2026-05-08T06:22:08.4568915' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'5cfa762e-1156-4b40-b66d-d99e78532c76', N'11111111-1111-1111-1111-111111111111', N'CkBp4dmnYGaHooyDc+khIEdhFY0zdo+AqrSgoT52w4uXEM9L0AB60tP/Ic8j8zjgMh+9VGzY6zP+9yj9qYRH+A==', CAST(N'2026-05-17T03:42:12.8946305' AS DateTime2), CAST(N'2026-05-10T03:42:12.8946497' AS DateTime2), CAST(N'2026-05-10T03:46:47.6039056' AS DateTime2), NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'c68ad99a-d4bd-4058-913f-de1243e91a2a', N'11111111-1111-1111-1111-111111111111', N'cga+7Y7v99Oj+uI+MDGvMVzvsXRF9+o7GAooM0WsyOUtnxfau6cTKSSdqbB7J2TDUjn5+bPjgJYOiwxVfkaeEQ==', CAST(N'2026-05-13T13:48:36.8786849' AS DateTime2), CAST(N'2026-05-06T13:48:36.8789816' AS DateTime2), CAST(N'2026-05-06T14:10:51.6975994' AS DateTime2), N'P9H2Lp3LHkEt87u3qjLT7m9kXnIbmXTmypH6TSTCuYXwEIsf0n7xsfhFXPPzux3zB6m3V3jlkbKwo/qRGcJKng==')
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'00232973-a700-471e-8493-e02a67de43f9', N'11111111-1111-1111-1111-111111111111', N'G4ml46ntJQjwYWAGNjNz55Ge4wME0K5aFNBk2hWiA+3jgPgtADzNWg3ezObE+QPW60ik8un+yrlv2jE5k0GS8w==', CAST(N'2026-05-15T13:27:30.6935316' AS DateTime2), CAST(N'2026-05-08T13:27:30.6936981' AS DateTime2), CAST(N'2026-05-08T13:47:31.3672220' AS DateTime2), N'Nm7SdJMN4UqtkqFwdbCR8+idm843SPMT3F2nLqMl/RBm0bMsitZ5Pe4WBHpcMfFeiNtjHOlMMtiA+4sLrUmU6w==')
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'e972781d-3c4f-47da-9528-e2d9fb2705bd', N'11111111-1111-1111-1111-111111111111', N'8mFEGKcuW6j6hR5PpktrJG2/nzvw92WEc4lQJUCEPtUC59O5BjZA26dM8FRNP6mYq3+b7Bv66PslTy2FPwqR/Q==', CAST(N'2026-05-15T05:04:14.9984817' AS DateTime2), CAST(N'2026-05-08T05:04:14.9984975' AS DateTime2), CAST(N'2026-05-08T05:25:24.8281592' AS DateTime2), N'ds0VmCtGcuK5p95+e6kPuLGMITEWPlPMi5gCJ4D42XWSF4SLKN49uZ6b/ln46AS3Bur7ldISa2eoQvW0AP1e0A==')
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'588b9d5c-a96c-4d28-8a59-e6c36ee78eb8', N'11111111-1111-1111-1111-111111111111', N'5wTAYwf5PCGN5JeMfzJhDaIfu7M3xBG6S1ONPXFWKawEUnKd5OB0vlmogbrFcIPHFkmcsMO69SeJiqHWDAkXXw==', CAST(N'2026-05-13T01:09:08.2326512' AS DateTime2), CAST(N'2026-05-06T01:09:08.2329064' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'c2791460-b575-42cc-8eaf-e7b49a891369', N'11111111-1111-1111-1111-111111111111', N'ZaX20ASSA3J4+frKFnnpRzVALQtrE1uXlchwNb2NtqmDzvySHSfkIqTjElQ2CRUtaU6qKUPxpUgb6dz2ycAJGg==', CAST(N'2026-05-17T06:18:51.9855369' AS DateTime2), CAST(N'2026-05-10T06:18:51.9857086' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'2880dfbb-8ffe-4921-b689-e8b7d1274148', N'11111111-1111-1111-1111-111111111111', N'+RF8UT5IdMylwhITLbvahUzjewSTQlkwxX2mRkpZF6qnyBSD7RqDSDMpkN9yLmS4p9HfeKjHNoguNTHK6pyy2Q==', CAST(N'2026-05-17T03:51:47.8898085' AS DateTime2), CAST(N'2026-05-10T03:51:47.8898212' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'df0c85d7-e1f8-4ae3-8ac3-e8fbe049a7cf', N'11111111-1111-1111-1111-111111111111', N'cXnuIh0o+wDa17HkgL38idhez7ULaama0PKKhRMdK5hbOP7fnJ+rpGELFwOBY05vVJEaPsPwPEgbqtSyW0CCpw==', CAST(N'2026-05-16T02:47:31.2094436' AS DateTime2), CAST(N'2026-05-09T02:47:31.2094705' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'1438b53e-2d61-448c-a904-e9e91e9c73bc', N'11111111-1111-1111-1111-111111111111', N'ds0VmCtGcuK5p95+e6kPuLGMITEWPlPMi5gCJ4D42XWSF4SLKN49uZ6b/ln46AS3Bur7ldISa2eoQvW0AP1e0A==', CAST(N'2026-05-15T05:25:24.8468912' AS DateTime2), CAST(N'2026-05-08T05:25:24.8469010' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'eb1a4f23-5cfd-4fb0-bd8d-ed91e9cf8167', N'11111111-1111-1111-1111-111111111111', N'H9x/IDGUpzZEfBKFh+f0T/oHIPtUMEVLqkowHgpKkcFsl/jny+HCO7LBY6tQA0dXeBLaKk6nQtF/9uoZrrgNOA==', CAST(N'2026-05-15T05:42:45.2142236' AS DateTime2), CAST(N'2026-05-08T05:42:45.2142297' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'a1a19e8c-356a-46c4-96d7-eef608bb25f4', N'11111111-1111-1111-1111-111111111111', N'gFptpz4kvNIeqVCoCIH9ksHVMq8T5msK0ZWzz+EkDtAuwAF0kn6lu7Zh/tW2Bm9V2kOIFdpZQgYdivSRd9fE1w==', CAST(N'2026-05-13T16:47:00.6645145' AS DateTime2), CAST(N'2026-05-06T16:47:00.6645188' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'b055c497-eaba-4c44-bfe7-f04e6dbe066c', N'11111111-1111-1111-1111-111111111111', N'gx2fRY7wlLLf70AcY4TL+z7fkmLjFbGMwRV8/a7esBqv7LrQEfh/m892i0+eXjP9HGnJ5s72Vf/rg4UP9kTxZw==', CAST(N'2026-05-16T01:25:19.0852453' AS DateTime2), CAST(N'2026-05-09T01:25:19.0854841' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'ea0ab46d-fd73-4123-8c1a-f21b705378a2', N'11111111-1111-1111-1111-111111111111', N'8fMMLsfTQc5v9UUqM0VdnkxO+zt10DCC1gwa/d5uIixhi7TfEDPaBmQFmuienfoimtT0AQd6CK8K8ccAbTU4kA==', CAST(N'2026-05-15T05:35:32.9459544' AS DateTime2), CAST(N'2026-05-08T05:35:32.9459624' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'e7a90cbd-04da-49e3-9eee-f26d30514624', N'11111111-1111-1111-1111-111111111111', N'mCopVoHjQlgaaiscEeKPP8vrVR7VE+Wg/CIx9kklpc/DdEfDwN5CFgbqo9mgYlL1Kgv9r+8OoD45Cpi+RJVgnQ==', CAST(N'2026-05-17T05:03:05.0044349' AS DateTime2), CAST(N'2026-05-10T05:03:05.0044430' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'a7b4fc25-5938-4198-a9b4-f424a3abfa1a', N'11111111-1111-1111-1111-111111111111', N'k3uh+u8XY4kQDoyhmnXOUdDugaKMTG1iGWDNULu+l64NRCF+qjjQWO6wruP749x3HNstvYXL9pPylVO91S+DGQ==', CAST(N'2026-05-17T03:31:27.6693488' AS DateTime2), CAST(N'2026-05-10T03:31:27.6696159' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'314563fd-afc5-49c3-8c5b-fba3c9259b08', N'11111111-1111-1111-1111-111111111111', N'TdXWj6oV/N9rODYEBk/t5BBEJizEbPA1uGnDsge8HnfcUKXkH8JPOVr/9J2eEU5IXiWZlHVsq8Z5G4XqxqxIIA==', CAST(N'2026-05-15T16:17:44.7612081' AS DateTime2), CAST(N'2026-05-08T16:17:44.7612179' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'37ddb647-e687-4a01-8493-fce97e1a8194', N'11111111-1111-1111-1111-111111111111', N'Vlv5hMlvoGjpERF977i2wEVg5KDHJzro+Wri1HMSveuKza/MjRV4gvD9b+rveldImShb2iZtY/BwrJJEH0fdxA==', CAST(N'2026-05-17T05:24:29.8037282' AS DateTime2), CAST(N'2026-05-10T05:24:29.8037347' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RefreshTokens] ([RefreshTokenId], [UserId], [Token], [ExpiresAt], [CreatedAt], [RevokedAt], [ReplacedBy]) VALUES (N'3cda60a2-0f4c-407f-b314-fd4d3eef728d', N'11111111-1111-1111-1111-111111111111', N'JRNQWbXlMWKx4Z4fj6geqLWUfHCJgnofQBhJZTzzPAAFGSZK2p3NHHq3P5iQegSlOO6fBwmtoE70fpuQJO8fhg==', CAST(N'2026-05-15T06:54:09.2794565' AS DateTime2), CAST(N'2026-05-08T06:54:09.2794728' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[Reviews] ([ReviewId], [BookingId], [HotelId], [UserId], [Rating], [Comment], [CreatedAt]) VALUES (N'dddddddd-dddd-dddd-dddd-dddddddddddd', N'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'33333333-3333-3333-3333-333333333333', 5, N'Clean rooms, smooth check-in, and helpful staff.', CAST(N'2026-05-05T14:44:16.9541200' AS DateTime2))
GO
INSERT [dbo].[Roles] ([RoleId], [RoleName]) VALUES (1, N'Admin')
GO
INSERT [dbo].[Roles] ([RoleId], [RoleName]) VALUES (3, N'Customer')
GO
INSERT [dbo].[Roles] ([RoleId], [RoleName]) VALUES (2, N'Owner')
GO
INSERT [dbo].[Roles] ([RoleId], [RoleName]) VALUES (4, N'Staff')
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'52743ed3-e373-45a8-bc0d-3da0aa72fbd8', N'aaaaaaaa-0000-0000-0000-000000001101', 9, 1, 1, NULL, N'Room-specific verified amenity', N'Active', N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-06T13:51:03.1400823' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'22c52d0e-05bc-41ce-b0c5-953fcedfa42f', N'aaaaaaaa-0000-0000-0000-000000001101', 6, 1, 1, NULL, N'Room-specific verified amenity', N'Inactive', N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-05T15:16:00.3928600' AS DateTime2), N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-06T13:51:03.1400823' AS DateTime2), 1)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'18fd9e13-0b1a-4c5d-81cc-b4bac39d43e2', N'aaaaaaaa-0000-0000-0000-000000001101', 1, 1, 1, NULL, N'Room-specific verified amenity', N'Inactive', N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-05T15:16:00.3928600' AS DateTime2), N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-06T13:51:03.1400823' AS DateTime2), 1)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'b53199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001101', 6, 1, 1, NULL, N'Room-specific verified amenity', N'Inactive', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9063363' AS DateTime2), N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-05T15:16:00.3928600' AS DateTime2), 1)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'b63199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001101', 13, 1, 1, NULL, N'Room-specific verified amenity', N'Inactive', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9063363' AS DateTime2), N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-05T15:16:00.3928600' AS DateTime2), 1)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'b73199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001102', 6, 1, 1, NULL, N'Room-specific verified amenity', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9063363' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'b83199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001102', 13, 1, 1, NULL, N'Room-specific verified amenity', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9063363' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'b93199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001201', 6, 1, 1, NULL, N'Room-specific verified amenity', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9063363' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'ba3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001201', 13, 1, 1, NULL, N'Room-specific verified amenity', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9063363' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'bb3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001301', 6, 1, 1, NULL, N'Room-specific verified amenity', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9063363' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'bc3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001301', 13, 1, 1, NULL, N'Room-specific verified amenity', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9063363' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomAmenities] ([Id], [RoomId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'0dc8da17-871c-46ad-84a0-ef4cb3193b82', N'aaaaaaaa-0000-0000-0000-000000001101', 8, 1, 1, NULL, N'Room-specific verified amenity', N'Active', N'11111111-1111-1111-1111-111111111111', CAST(N'2026-05-06T13:51:03.1400823' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-04-21' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-04-22' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-04-23' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-04-24' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-04-25' AS Date), 1, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-04-26' AS Date), 1, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-04-27' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-04-28' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-04-29' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-04-30' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-01' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-02' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-03' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-04' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-05' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-06' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-07' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-08' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-09' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-10' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-11' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-12' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-13' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-14' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-15' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-16' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-17' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-18' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-19' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-20' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-21' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-22' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-23' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-24' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-25' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-26' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-27' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-28' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-29' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-30' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-05-31' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-01' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-02' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-03' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-04' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-05' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-06' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-07' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-08' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-09' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-10' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-11' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-12' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-13' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-14' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-15' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-16' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-17' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-18' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', CAST(N'2026-06-19' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-04-21' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-04-22' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-04-23' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-04-24' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-04-25' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-04-26' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-04-27' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-04-28' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-04-29' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-04-30' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-01' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-02' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-03' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-04' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-05' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-06' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-07' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-08' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-09' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-10' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-11' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-12' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-13' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-14' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-15' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-16' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-17' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-18' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-19' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-20' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-21' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-22' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-23' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-24' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-25' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-26' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-27' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-28' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-29' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-30' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-05-31' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-01' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-02' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-03' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-04' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-05' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-06' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-07' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-08' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-09' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-10' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-11' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-12' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-13' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-14' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-15' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-16' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-17' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-18' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', CAST(N'2026-06-19' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-04-21' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-04-22' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-04-23' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-04-24' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-04-25' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-04-26' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-04-27' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-04-28' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-04-29' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-04-30' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-01' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-02' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-03' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-04' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-05' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-06' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-07' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-08' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-09' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-10' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-11' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-12' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-13' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-14' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-15' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-16' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-17' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-18' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-19' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-20' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-21' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-22' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-23' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-24' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-25' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-26' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-27' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-28' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-29' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-30' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-05-31' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-01' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-02' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-03' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-04' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-05' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-06' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-07' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-08' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-09' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-10' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-11' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-12' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-13' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-14' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-15' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-16' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-17' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-18' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', CAST(N'2026-06-19' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-04-21' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-04-22' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-04-23' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-04-24' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-04-25' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-04-26' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-04-27' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-04-28' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-04-29' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-04-30' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-01' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-02' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-03' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-04' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-05' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-06' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-07' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-08' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-09' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-10' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-11' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-12' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-13' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-14' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-15' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-16' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-17' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-18' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-19' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-20' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-21' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-22' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-23' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-24' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-25' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-26' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-27' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-28' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-29' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-30' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-05-31' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-01' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-02' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-03' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-04' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-05' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-06' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-07' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-08' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-09' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-10' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-11' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-12' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-13' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-14' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-15' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-16' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-17' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-18' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomAvailability] ([RoomId], [Date], [IsBooked], [PriceOverride]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', CAST(N'2026-06-19' AS Date), 0, NULL)
GO
INSERT [dbo].[RoomImportBatches] ([Id], [HotelId], [SourceType], [FileName], [Status], [TotalRows], [ValidRows], [FailedRows], [CreatedBy], [CreatedOnUtc], [CompletedOnUtc]) VALUES (N'eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'BulkCreate', N'seed-room-import.csv', N'Completed', 4, 4, 0, N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7270012' AS DateTime2), CAST(N'2026-05-05T14:44:16.7270012' AS DateTime2))
GO
INSERT [dbo].[RoomImportRows] ([Id], [BatchId], [RowNumber], [HotelCode], [BuildingCode], [FloorCode], [RoomTypeCode], [RoomNumber], [RoomName], [BedTypeCode], [RoomViewTypeCode], [ValidationStatus], [Message], [CreatedRoomId]) VALUES (N'a03199e3-9048-f111-805d-d46a6aaae202', N'eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee', 1, N'HTL001', N'MAIN', N'MAIN-01', N'DLX', N'101', N'Deluxe 101', N'KING', N'CITY', N'Imported', N'Seed import row created room 101', N'aaaaaaaa-0000-0000-0000-000000001101')
GO
INSERT [dbo].[RoomImportRows] ([Id], [BatchId], [RowNumber], [HotelCode], [BuildingCode], [FloorCode], [RoomTypeCode], [RoomNumber], [RoomName], [BedTypeCode], [RoomViewTypeCode], [ValidationStatus], [Message], [CreatedRoomId]) VALUES (N'a13199e3-9048-f111-805d-d46a6aaae202', N'eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee', 2, N'HTL001', N'MAIN', N'MAIN-02', N'STE', N'201', N'Suite 201', N'KING', N'POOL', N'Imported', N'Seed import row created room 201', N'aaaaaaaa-0000-0000-0000-000000001201')
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'713299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-05' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'723299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-05' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'733299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-05' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'743299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-06' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'753299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-06' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'763299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-06' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'773299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-07' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'783299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-07' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'793299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-07' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'7a3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-08' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'7b3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-08' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'7c3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-08' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'7d3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-09' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'7e3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-09' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'7f3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-09' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'803299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-10' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'813299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-10' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'823299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-10' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'833299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-11' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'843299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-11' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'853299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-11' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'863299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-12' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'873299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-12' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'883299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-12' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'893299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-13' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'8a3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-13' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'8b3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-13' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'8c3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-14' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'8d3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-14' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'8e3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-14' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'8f3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-15' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'903299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-15' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'913299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-15' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'923299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-16' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'933299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-16' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'943299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-16' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'953299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-17' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'963299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-17' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'973299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-17' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'983299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-18' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'993299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-18' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'9a3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-18' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'9b3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-19' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'9c3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-19' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'9d3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-19' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'9e3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-20' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'9f3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-20' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'a03299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-20' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'a13299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-21' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'a23299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-21' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'a33299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-21' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'a43299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-22' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'a53299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-22' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'a63299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-22' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'a73299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-23' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'a83299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-23' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'a93299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-23' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'aa3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-24' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'ab3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-24' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'ac3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-24' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'ad3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-25' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'ae3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-25' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'af3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-25' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'b03299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-26' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'b13299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-26' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'b23299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-26' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'b33299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-27' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'b43299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-27' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'b53299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-27' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'b63299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-28' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'b73299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-28' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'b83299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-28' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'b93299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-29' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'ba3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-29' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'bb3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-29' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'bc3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-30' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'bd3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-30' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'be3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-30' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'bf3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-05-31' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'c03299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-05-31' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'c13299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-05-31' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'c23299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-06-01' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'c33299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-06-01' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'c43299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-06-01' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'c53299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-06-02' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'c63299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-06-02' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'c73299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-06-02' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'c83299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', CAST(N'2026-06-09' AS Date), 2, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, CAST(N'2026-05-08T08:33:15.8763509' AS DateTime2), NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'c93299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', CAST(N'2026-06-03' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomInventories] ([Id], [HotelId], [RoomTypeId], [InventoryDate], [TotalRooms], [BookedRooms], [BlockedRooms], [StopSell], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [Remarks]) VALUES (N'ca3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', CAST(N'2026-06-03' AS Date), 1, 0, 0, 0, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9275873' AS DateTime2), NULL, NULL, NULL)
GO
INSERT [dbo].[RoomMediaAssets] ([Id], [RoomId], [HotelId], [AssetType], [FileName], [FileUrl], [FileStoragePath], [ContentType], [FileSizeInBytes], [AltText], [DisplayOrder], [IsPrimary], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'9e3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001101', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Photo', N'room-101.jpg', N'/uploads/hotels/htl001/rooms/101.jpg', N'hotels/htl001/rooms/101.jpg', N'image/jpeg', 180000, N'Deluxe room 101', 1, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7260036' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomMediaAssets] ([Id], [RoomId], [HotelId], [AssetType], [FileName], [FileUrl], [FileStoragePath], [ContentType], [FileSizeInBytes], [AltText], [DisplayOrder], [IsPrimary], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'9f3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001201', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Photo', N'room-201.jpg', N'/uploads/hotels/htl001/rooms/201.jpg', N'hotels/htl001/rooms/201.jpg', N'image/jpeg', 220000, N'Suite room 201', 1, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7260036' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'bd3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-05' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'be3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-05' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'bf3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-05' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'c03199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-05' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'c13199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-05' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'c23199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-05' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'c33199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-06' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'c43199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-06' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'c53199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-06' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'c63199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-06' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'c73199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-06' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'c83199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-06' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'c93199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-07' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'ca3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-07' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'cb3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-07' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'cc3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-07' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'cd3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-07' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'ce3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-07' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'cf3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-08' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'd03199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-08' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'd13199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-08' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'd23199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-08' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'd33199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-08' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'd43199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-08' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'd53199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-09' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'd63199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-09' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'd73199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-09' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'd83199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-09' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'd93199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-09' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'da3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-09' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'db3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-10' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'dc3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-10' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'dd3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-10' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'de3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-10' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'df3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-10' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'e03199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-10' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'e13199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-11' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'e23199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-11' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'e33199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-11' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'e43199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-11' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'e53199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-11' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'e63199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-11' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'e73199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-12' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'e83199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-12' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'e93199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-12' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'ea3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-12' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'eb3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-12' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'ec3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-12' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'ed3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-13' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'ee3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-13' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'ef3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-13' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'f03199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-13' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'f13199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-13' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'f23199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-13' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'f33199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-14' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'f43199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-14' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'f53199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-14' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'f63199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-14' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'f73199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-14' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'f83199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-14' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'f93199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-15' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'fa3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-15' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'fb3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-15' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'fc3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-15' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'fd3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-15' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'fe3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-15' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'ff3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-16' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'003299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-16' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'013299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-16' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'023299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-16' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'033299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-16' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'043299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-16' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'053299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-17' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'063299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-17' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'073299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-17' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'083299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-17' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'093299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-17' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'0a3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-17' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'0b3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-18' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'0c3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-18' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'0d3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-18' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'0e3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-18' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'0f3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-18' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'103299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-18' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'113299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-19' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'123299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-19' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'133299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-19' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'143299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-19' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'153299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-19' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'163299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-19' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'173299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-20' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'183299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-20' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'193299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-20' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'1a3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-20' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'1b3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-20' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'1c3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-20' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'1d3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-21' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'1e3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-21' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'1f3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-21' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'203299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-21' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'213299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-21' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'223299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-21' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'233299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-22' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'243299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-22' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'253299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-22' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'263299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-22' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'273299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-22' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'283299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-22' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'293299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-23' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'2a3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-23' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'2b3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-23' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'2c3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-23' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'2d3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-23' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'2e3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-23' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'2f3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-24' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'303299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-24' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'313299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-24' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'323299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-24' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'333299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-24' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'343299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-24' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'353299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-25' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'363299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-25' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'373299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-25' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'383299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-25' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'393299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-25' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'3a3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-25' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'3b3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-26' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'3c3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-26' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'3d3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-26' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'3e3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-26' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'3f3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-26' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'403299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-26' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'413299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-27' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'423299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-27' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'433299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-27' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'443299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-27' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'453299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-27' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'463299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-27' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'473299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-28' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'483299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-28' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'493299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-28' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'4a3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-28' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'4b3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-28' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'4c3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-28' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'4d3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-29' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'4e3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-29' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'4f3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-29' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'503299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-29' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'513299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-29' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'523299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-29' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'533299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-30' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'543299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-30' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'553299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-30' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'563299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-30' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'573299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-30' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'583299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-30' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'593299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-31' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'5a3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-31' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'5b3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-05-31' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'5c3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-31' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'5d3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-31' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'5e3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-05-31' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'5f3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-06-01' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'603299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-06-01' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'613299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-06-01' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'623299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-06-01' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'633299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-06-01' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'643299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-06-01' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'653299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-06-02' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'663299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-06-02' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'673299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-06-02' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'683299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-06-02' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'693299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-06-02' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'6a3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-06-02' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'6b3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-06-03' AS Date), CAST(5500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'6c3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-06-03' AS Date), CAST(9500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'6d3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002101', CAST(N'2026-06-03' AS Date), CAST(3500.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'6e3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-06-03' AS Date), CAST(6250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'6f3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-06-03' AS Date), CAST(10250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[RoomRateCalendars] ([Id], [HotelId], [RoomTypeId], [RatePlanId], [RateDate], [BaseRate], [ExtraAdultRate], [ExtraChildRate], [ExtraBedRate], [MinimumStayNights], [MaximumStayNights], [StopSell], [TaxProfileId], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc]) VALUES (N'703299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-0000-0000-0000-000000002102', CAST(N'2026-06-03' AS Date), CAST(4250.00 AS Decimal(18, 2)), CAST(1200.00 AS Decimal(18, 2)), CAST(800.00 AS Decimal(18, 2)), CAST(1500.00 AS Decimal(18, 2)), 1, 30, 0, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9176379' AS DateTime2), NULL, NULL)
GO
INSERT [dbo].[Rooms] ([RoomId], [RoomTypeId], [RoomNumber], [Floor], [IsActive], [HotelId], [BuildingId], [FloorId], [RoomName], [RoomDisplayName], [RoomDescription], [BedTypeId], [RoomViewTypeId], [PhoneExtension], [KeyCardNumber], [DoorLockReference], [AreaSqFt], [AreaSqMtr], [SmokingAllowed], [ExtraBedAllowed], [MaxExtraBeds], [OccupancyStatus], [HousekeepingStatus], [MaintenanceStatus], [OperationalStatus], [IsAvailableForBooking], [IsFeatured], [DisplayOrder], [Remarks], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001101', N'aaaaaaaa-0000-0000-0000-000000000101', N'101', 1, 1, N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 1, 1, N'Deluxe 101', N'Deluxe Room 101', N'Deluxe city-view room', 4, 1, N'1101', N'KC-101', N'DL-101', CAST(320.00 AS Decimal(18, 2)), CAST(29.73 AS Decimal(18, 2)), 0, 1, 1, N'Vacant', N'Clean', N'None', N'Active', 1, 1, 1, N'Seed room', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7126626' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[Rooms] ([RoomId], [RoomTypeId], [RoomNumber], [Floor], [IsActive], [HotelId], [BuildingId], [FloorId], [RoomName], [RoomDisplayName], [RoomDescription], [BedTypeId], [RoomViewTypeId], [PhoneExtension], [KeyCardNumber], [DoorLockReference], [AreaSqFt], [AreaSqMtr], [SmokingAllowed], [ExtraBedAllowed], [MaxExtraBeds], [OccupancyStatus], [HousekeepingStatus], [MaintenanceStatus], [OperationalStatus], [IsAvailableForBooking], [IsFeatured], [DisplayOrder], [Remarks], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001102', N'aaaaaaaa-0000-0000-0000-000000000101', N'102', 1, 1, N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 1, 1, N'Deluxe 102', N'Deluxe Room 102', N'Deluxe pool-view room', 3, 3, N'1102', N'KC-102', N'DL-102', CAST(330.00 AS Decimal(18, 2)), CAST(30.66 AS Decimal(18, 2)), 0, 1, 1, N'Vacant', N'Clean', N'None', N'Active', 1, 0, 2, N'Seed room', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7126626' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[Rooms] ([RoomId], [RoomTypeId], [RoomNumber], [Floor], [IsActive], [HotelId], [BuildingId], [FloorId], [RoomName], [RoomDisplayName], [RoomDescription], [BedTypeId], [RoomViewTypeId], [PhoneExtension], [KeyCardNumber], [DoorLockReference], [AreaSqFt], [AreaSqMtr], [SmokingAllowed], [ExtraBedAllowed], [MaxExtraBeds], [OccupancyStatus], [HousekeepingStatus], [MaintenanceStatus], [OperationalStatus], [IsAvailableForBooking], [IsFeatured], [DisplayOrder], [Remarks], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001201', N'aaaaaaaa-0000-0000-0000-000000000102', N'201', 2, 1, N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 1, 2, N'Suite 201', N'Suite Room 201', N'Premium suite with balcony', 4, 3, N'1201', N'KC-201', N'DL-201', CAST(560.00 AS Decimal(18, 2)), CAST(52.03 AS Decimal(18, 2)), 0, 1, 2, N'Vacant', N'Clean', N'None', N'Active', 1, 1, 3, N'Seed room', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7126626' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[Rooms] ([RoomId], [RoomTypeId], [RoomNumber], [Floor], [IsActive], [HotelId], [BuildingId], [FloorId], [RoomName], [RoomDisplayName], [RoomDescription], [BedTypeId], [RoomViewTypeId], [PhoneExtension], [KeyCardNumber], [DoorLockReference], [AreaSqFt], [AreaSqMtr], [SmokingAllowed], [ExtraBedAllowed], [MaxExtraBeds], [OccupancyStatus], [HousekeepingStatus], [MaintenanceStatus], [OperationalStatus], [IsAvailableForBooking], [IsFeatured], [DisplayOrder], [Remarks], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (N'aaaaaaaa-0000-0000-0000-000000001301', N'aaaaaaaa-0000-0000-0000-000000000103', N'301', 1, 1, N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 2, 3, N'Standard 301', N'Standard Room 301', N'Standard garden-view room', 2, 2, N'1301', N'KC-301', N'DL-301', CAST(250.00 AS Decimal(18, 2)), CAST(23.23 AS Decimal(18, 2)), 0, 0, 0, N'Vacant', N'Clean', N'None', N'Active', 1, 0, 4, N'Seed room', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7126626' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[RoomStatusHistory] ([Id], [RoomId], [PreviousOccupancyStatus], [NewOccupancyStatus], [PreviousHousekeepingStatus], [NewHousekeepingStatus], [PreviousMaintenanceStatus], [NewMaintenanceStatus], [PreviousOperationalStatus], [NewOperationalStatus], [PreviousIsAvailableForBooking], [NewIsAvailableForBooking], [EffectiveFrom], [EffectiveTo], [Reason], [OverrideAllowed], [CreatedBy], [CreatedOnUtc], [CorrelationId]) VALUES (N'9c3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001101', N'Vacant', N'Reserved', N'Clean', N'Clean', N'None', N'None', N'Active', N'Active', 1, 0, CAST(N'2026-04-25' AS Date), CAST(N'2026-04-27' AS Date), N'Seed completed booking hold', 0, N'44444444-4444-4444-4444-444444444444', CAST(N'2026-05-05T14:44:16.7250063' AS DateTime2), N'SEED-ROOM101-RESERVED')
GO
INSERT [dbo].[RoomStatusHistory] ([Id], [RoomId], [PreviousOccupancyStatus], [NewOccupancyStatus], [PreviousHousekeepingStatus], [NewHousekeepingStatus], [PreviousMaintenanceStatus], [NewMaintenanceStatus], [PreviousOperationalStatus], [NewOperationalStatus], [PreviousIsAvailableForBooking], [NewIsAvailableForBooking], [EffectiveFrom], [EffectiveTo], [Reason], [OverrideAllowed], [CreatedBy], [CreatedOnUtc], [CorrelationId]) VALUES (N'9d3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000001201', N'Vacant', N'Vacant', N'Dirty', N'Clean', N'None', N'None', N'Active', N'Active', 1, 1, CAST(N'2026-05-05' AS Date), NULL, N'Seed housekeeping inspection', 0, N'44444444-4444-4444-4444-444444444444', CAST(N'2026-05-05T14:44:16.7250063' AS DateTime2), N'SEED-ROOM201-CLEAN')
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'a83199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000101', 1, 1, 1, NULL, NULL, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8255308' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'a93199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000101', 6, 1, 1, NULL, NULL, 8, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8255308' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'aa3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000101', 7, 1, 0, CAST(500.00 AS Decimal(18, 2)), NULL, 10, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8255308' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'ab3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000101', 13, 1, 1, NULL, NULL, 9, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8255308' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'ac3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000103', 1, 1, 1, NULL, NULL, 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8255308' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'ad3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000103', 6, 1, 1, NULL, NULL, 8, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8255308' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'ae3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000103', 7, 1, 0, CAST(500.00 AS Decimal(18, 2)), NULL, 10, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8255308' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'af3199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000103', 13, 1, 1, NULL, NULL, 9, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8255308' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'b03199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000102', 6, 1, 1, NULL, NULL, 8, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8667189' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'b13199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000102', 7, 1, 1, NULL, NULL, 10, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8667189' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'b23199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000102', 8, 1, 1, NULL, NULL, 12, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8667189' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'b33199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000102', 10, 1, 1, NULL, NULL, 11, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8667189' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypeAmenities] ([Id], [RoomTypeId], [AmenityId], [IsAvailable], [IsFree], [ChargeAmount], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'b43199e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-0000-0000-0000-000000000102', 13, 1, 1, NULL, NULL, 9, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.8667189' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[RoomTypes] ([RoomTypeId], [HotelId], [Name], [MaxAdults], [MaxChildren], [BasePrice], [IsActive], [RoomTypeCode], [RoomTypeName], [Description], [BaseOccupancy], [MaxOccupancy], [BaseRate], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (N'aaaaaaaa-0000-0000-0000-000000000101', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Deluxe Room', 3, 1, CAST(5500.00 AS Decimal(18, 2)), 1, N'DLX', N'Deluxe Room', N'Comfortable room for business and leisure guests', 2, 3, CAST(5500.00 AS Decimal(18, 2)), 1, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7116495' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[RoomTypes] ([RoomTypeId], [HotelId], [Name], [MaxAdults], [MaxChildren], [BasePrice], [IsActive], [RoomTypeCode], [RoomTypeName], [Description], [BaseOccupancy], [MaxOccupancy], [BaseRate], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (N'aaaaaaaa-0000-0000-0000-000000000102', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Suite Room', 4, 2, CAST(9500.00 AS Decimal(18, 2)), 1, N'STE', N'Suite Room', N'Large suite with sitting area', 2, 4, CAST(9500.00 AS Decimal(18, 2)), 2, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7116495' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[RoomTypes] ([RoomTypeId], [HotelId], [Name], [MaxAdults], [MaxChildren], [BasePrice], [IsActive], [RoomTypeCode], [RoomTypeName], [Description], [BaseOccupancy], [MaxOccupancy], [BaseRate], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (N'aaaaaaaa-0000-0000-0000-000000000103', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Standard Room', 2, 1, CAST(3500.00 AS Decimal(18, 2)), 1, N'STD', N'Standard Room', N'Value room with essential amenities', 1, 2, CAST(3500.00 AS Decimal(18, 2)), 3, N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.7116495' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[RoomViewTypes] ON 
GO
INSERT [dbo].[RoomViewTypes] ([Id], [ViewTypeCode], [ViewTypeName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (1, N'CITY', N'City View', N'Room faces the city skyline', 1, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5284647' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[RoomViewTypes] ([Id], [ViewTypeCode], [ViewTypeName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (2, N'GARDEN', N'Garden View', N'Room overlooks garden area', 2, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5284647' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[RoomViewTypes] ([Id], [ViewTypeCode], [ViewTypeName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (3, N'POOL', N'Pool View', N'Room overlooks pool area', 3, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5284647' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
INSERT [dbo].[RoomViewTypes] ([Id], [ViewTypeCode], [ViewTypeName], [Description], [DisplayOrder], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [DeletedBy], [DeletedOnUtc]) VALUES (4, N'SEA', N'Sea View', N'Room faces the sea or waterfront', 4, N'Active', NULL, CAST(N'2026-05-05T14:44:16.5284647' AS DateTime2), NULL, NULL, 0, NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[RoomViewTypes] OFF
GO
SET IDENTITY_INSERT [dbo].[TaxProfiles] ON 
GO
INSERT [dbo].[TaxProfiles] ([Id], [TaxProfileCode], [TaxProfileName], [TaxPercentage], [TaxType], [EffectiveFrom], [EffectiveTo], [Status], [ApplicableOn], [DisplayOrder]) VALUES (1, N'GST_12', N'GST 12%', CAST(12.0000 AS Decimal(7, 4)), N'GST', CAST(N'2024-01-01' AS Date), NULL, N'Active', NULL, NULL)
GO
INSERT [dbo].[TaxProfiles] ([Id], [TaxProfileCode], [TaxProfileName], [TaxPercentage], [TaxType], [EffectiveFrom], [EffectiveTo], [Status], [ApplicableOn], [DisplayOrder]) VALUES (2, N'GST_18', N'GST 18%', CAST(18.0000 AS Decimal(7, 4)), N'GST', CAST(N'2024-01-01' AS Date), NULL, N'Active', NULL, NULL)
GO
INSERT [dbo].[TaxProfiles] ([Id], [TaxProfileCode], [TaxProfileName], [TaxPercentage], [TaxType], [EffectiveFrom], [EffectiveTo], [Status], [ApplicableOn], [DisplayOrder]) VALUES (3, N'GST_EXEMPT', N'GST Exempt', CAST(0.0000 AS Decimal(7, 4)), N'GST', CAST(N'2024-01-01' AS Date), NULL, N'Active', NULL, NULL)
GO
SET IDENTITY_INSERT [dbo].[TaxProfiles] OFF
GO
INSERT [dbo].[Themes] ([Id], [ThemeName], [NormalizedThemeName], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'11111111-1111-1111-1111-111111111115', N'Default', N'DEFAULT', N'Active', NULL, CAST(N'2026-05-08T20:16:10.7565236' AS DateTime2), NULL, NULL, 0)
GO
INSERT [dbo].[Themes] ([Id], [ThemeName], [NormalizedThemeName], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted]) VALUES (N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'Custom Theme', N'CUSTOM THEME', N'Active', NULL, CAST(N'2026-05-09T00:59:18.2205971' AS DateTime2), NULL, CAST(N'2026-05-10T03:46:23.4079939' AS DateTime2), 0)
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'937917f0-3e92-416e-afaf-05a5727b1c03', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.auditLog.background', N'TileBackground', N'#E73EA7', 20, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'9dc8bbca-ae1c-4558-9760-2170c3e5a778', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.devices.background', N'TileBackground', N'#0069B4', 13, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'c71db29a-1f47-433f-a4f2-3a1923315d0f', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.payroll.background', N'TileBackground', N'#F27C22', 19, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'6d55436a-2109-456d-a2c9-3f626f2743a6', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'header.font', N'FontGroup', N'{"Family":"Raleway","Size":"18","Weight":"400","Color":"#ffffff"}', 5, N'Header')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'f602041d-c320-45c5-a88c-45d20372c809', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'submenu.font', N'FontGroup', N'{"Family":"Raleway","Size":"13","Weight":"400","Color":"#606060"}', 9, N'Navigation')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'd0712996-0e7c-43b1-b995-4a35b50a4a2f', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'menu.background.color', N'Color', N'#E0E0E0', 6, N'Navigation')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'04690db6-3a6e-4759-a257-4abf987c9292', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'site.logo', N'Asset', N'/assets/brand/atithi-logo-hz.png', 3, N'Header')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'cb57b6c4-27c2-4f8a-b50f-4d770aa827a7', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'submenu.background.color', N'Color', N'#F3F3F3', 8, N'Navigation')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'5a79651e-2b3c-4248-8331-5397f9498a41', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'header.background.color', N'Color', N'#328cec', 4, N'Header')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'f7702dd7-8dcb-44ca-893d-5479d724ef60', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.privileges.background', N'TileBackground', N'#8FA9C8', 12, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'7d455e8e-55c2-4cdc-8b29-559b4851882a', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'grid.rowAlternate.background.color', N'Color', N'#E0E0E0', 30, N'Grid')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'05c99b59-729f-4df9-9418-5fc39240bccf', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'branding.favicon', N'Asset', N'/favicon.ico', 31, N'Branding')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'b57375dd-ba3b-45e3-8d48-62f7077d2e47', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.roles.background', N'TileBackground', N'#89C69C', 15, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'8cec1498-68a2-434d-8eb0-6c77d19f15d4', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'form.control.border.color', N'Color', N'#A9A9A9', 26, N'Forms')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'a35df1d0-ffc3-4678-b372-6e60089c6a6f', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'site.background.image', N'Asset', NULL, 2, N'Header')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'cdf6a2a1-b28e-4b5a-a5db-6f95c0e86901', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'branding.titleText', N'Text', N'Atithi Suite', 32, N'Branding')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'3687fbe0-dde1-4c5c-886b-70b02a4874ea', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'menu.font', N'FontGroup', N'{"Family":"Raleway","Size":"14","Weight":"400","Color":"#606060"}', 7, N'Navigation')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'1be2ab0c-0267-471d-a103-7e550a371fdc', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'grid.footer.background.color', N'Color', N'#062c55', 28, N'Grid')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'3abcdd86-47be-4c5d-87b8-929933ed79f5', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'grid.row.background.color', N'Color', N'#EEEEEE', 29, N'Grid')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'4294fa1e-0d4f-4794-899e-98b9725e8188', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.tools.background', N'TileBackground', N'#F44336', 18, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'07e1b75e-79c0-4f22-8b2e-9e90ae1b011e', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'form.control.font', N'FontGroup', N'{"Family":"Raleway","Size":"13","Weight":"400","Color":"#282422"}', 24, N'Forms')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'618ae999-8e78-422e-9e76-a35eb7dc20c7', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.appearance.background', N'TileBackground', N'#5B91A5', 17, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'da3ae286-c0bb-4b65-a5db-b607da7e0989', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'site.background.color', N'Color', N'#e13d3d', 1, N'Header')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'805f1f92-bca8-461c-ba0c-b60a02402664', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.help.background', N'TileBackground', N'#F05A28', 21, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'e5b2f232-cbdb-4cd1-bcb8-cf29fce30c6b', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'grid.header.background.color', N'Color', N'#062c55', 27, N'Grid')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'f5006952-c432-41f7-9aae-d3c0e6dbf055', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.administration.background', N'TileBackground', N'#374A59', 16, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'05f39050-48da-448a-ae70-d76f8801f1fb', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.reports.background', N'TileBackground', N'#7E91AA', 14, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'e597cb33-3894-42db-a2d5-e1512302446d', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'form.control.background.color', N'Color', N'#ffffff', 25, N'Forms')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'e48386d0-cd39-4e69-9693-e23458e8ebcb', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'form.header.font', N'FontGroup', N'{"Family":"Raleway","Size":"18","Weight":"600","Color":"#ffffff"}', 22, N'Forms')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'6a8e7c7d-99e9-40b2-9571-e613171d1659', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.clients.background', N'TileBackground', N'#c587a5', 10, N'Dashboard Tiles')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'a725cff8-72e3-4440-8c6f-ea155ea222bc', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'form.label.font', N'FontGroup', N'{"Family":"Raleway","Size":"14","Weight":"400","Color":"#000000"}', 23, N'Forms')
GO
INSERT [dbo].[ThemeSettings] ([Id], [ThemeId], [SettingKey], [SettingType], [SettingValue], [DisplayOrder], [GroupName]) VALUES (N'88399e99-1128-457d-b8c3-ebb89734aa70', N'5a1eb56b-46c9-48c3-8deb-481d9937c138', N'tile.accounts.background', N'TileBackground', N'#008EC4', 11, N'Dashboard Tiles')
GO
SET IDENTITY_INSERT [dbo].[TimeZones] ON 
GO
INSERT [dbo].[TimeZones] ([Id], [TimeZoneCode], [DisplayName], [UtcOffset], [Status]) VALUES (1, N'Asia/Kolkata', N'India Standard Time', N'+05:30', N'Active')
GO
INSERT [dbo].[TimeZones] ([Id], [TimeZoneCode], [DisplayName], [UtcOffset], [Status]) VALUES (2, N'UTC', N'Coordinated Universal Time', N'+00:00', N'Active')
GO
INSERT [dbo].[TimeZones] ([Id], [TimeZoneCode], [DisplayName], [UtcOffset], [Status]) VALUES (3, N'America/New_York', N'Eastern Time', N'-05:00', N'Active')
GO
INSERT [dbo].[TimeZones] ([Id], [TimeZoneCode], [DisplayName], [UtcOffset], [Status]) VALUES (4, N'Europe/London', N'United Kingdom Time', N'+00:00', N'Active')
GO
SET IDENTITY_INSERT [dbo].[TimeZones] OFF
GO
INSERT [dbo].[TravelAgents] ([Id], [HotelId], [AgentCode], [AgentName], [AgentType], [ContactPersonName], [Email], [Phone], [BillingAddress], [TaxRegistrationNumber], [CommissionType], [CommissionValue], [PaymentTermsDays], [ExternalAgentCode], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [Remarks]) VALUES (N'cc3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'OTA-BOOKING', N'Booking.com', N'OTA', N'OTA Connectivity Desk', N'hotel.support@booking.example', N'+91-80000-20000', N'OTA billing address', N'27BBBBB0000B1Z5', N'Percentage', CAST(15.00 AS Decimal(18, 2)), 15, N'BOOKING-SUNSHINE-PUNE', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9346678' AS DateTime2), NULL, NULL, 0, NULL)
GO
INSERT [dbo].[TravelAgents] ([Id], [HotelId], [AgentCode], [AgentName], [AgentType], [ContactPersonName], [Email], [Phone], [BillingAddress], [TaxRegistrationNumber], [CommissionType], [CommissionValue], [PaymentTermsDays], [ExternalAgentCode], [Status], [CreatedBy], [CreatedOnUtc], [ModifiedBy], [ModifiedOnUtc], [IsDeleted], [Remarks]) VALUES (N'cd3299e3-9048-f111-805d-d46a6aaae202', N'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'TA-SKY', N'Skyline Travels', N'TravelAgent', N'Mohan Shah', N'ops@skylinetravels.example', N'+91-80000-30000', N'Skyline Travels, Pune', N'27CCCCC0000C1Z5', N'Percentage', CAST(10.00 AS Decimal(18, 2)), 15, N'SKY-SUN-001', N'Active', N'22222222-2222-2222-2222-222222222222', CAST(N'2026-05-05T14:44:16.9346678' AS DateTime2), NULL, NULL, 0, NULL)
GO
INSERT [dbo].[UserRoles] ([UserId], [RoleId]) VALUES (N'11111111-1111-1111-1111-111111111111', 1)
GO
INSERT [dbo].[UserRoles] ([UserId], [RoleId]) VALUES (N'22222222-2222-2222-2222-222222222222', 2)
GO
INSERT [dbo].[UserRoles] ([UserId], [RoleId]) VALUES (N'33333333-3333-3333-3333-333333333333', 3)
GO
INSERT [dbo].[UserRoles] ([UserId], [RoleId]) VALUES (N'44444444-4444-4444-4444-444444444444', 4)
GO
INSERT [dbo].[Users] ([UserId], [FirstName], [LastName], [Email], [PasswordHash], [Phone], [IsActive], [CreatedAt]) VALUES (N'11111111-1111-1111-1111-111111111111', N'Admin', N'AtithiSuite_V1', N'admin@atithisuite.com', N'$2a$12$/woW/mLj4dI6J8YRT9PSEekIW4r.6ng9bkpchQE4gxNKS9L6Gi1gq', N'+91-90000-00001', 1, CAST(N'2026-05-05T14:44:16.5149177' AS DateTime2))
GO
INSERT [dbo].[Users] ([UserId], [FirstName], [LastName], [Email], [PasswordHash], [Phone], [IsActive], [CreatedAt]) VALUES (N'22222222-2222-2222-2222-222222222222', N'Sharvil', N'Owner', N'owner@AtithiSuite_V1.com', N'$2a$12$aGymqgGmv3UGG6g2pLkms.m.B3eeIMxKauk4vnxnunYk47lMMohsu', N'+91-90000-00002', 1, CAST(N'2026-05-05T14:44:16.5149177' AS DateTime2))
GO
INSERT [dbo].[Users] ([UserId], [FirstName], [LastName], [Email], [PasswordHash], [Phone], [IsActive], [CreatedAt]) VALUES (N'33333333-3333-3333-3333-333333333333', N'Rahul', N'Customer', N'customer@AtithiSuite_V1.com', N'$2a$12$Kq9FfCVqnZgE7E.ptHpJceSyP78M4cTEDrocj9ReVT6ZWt8VpoKii', N'+91-90000-00003', 1, CAST(N'2026-05-05T14:44:16.5149177' AS DateTime2))
GO
INSERT [dbo].[Users] ([UserId], [FirstName], [LastName], [Email], [PasswordHash], [Phone], [IsActive], [CreatedAt]) VALUES (N'44444444-4444-4444-4444-444444444444', N'Anita', N'Desk', N'staff@AtithiSuite_V1.com', N'$2a$12$Kq9FfCVqnZgE7E.ptHpJceSyP78M4cTEDrocj9ReVT6ZWt8VpoKii', N'+91-90000-00004', 1, CAST(N'2026-05-05T14:44:16.5149177' AS DateTime2))
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Amenities_Category]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Amenities_Category] ON [dbo].[Amenities]
(
	[AmenityCategoryId] ASC,
	[Status] ASC,
	[IsDeleted] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_Amenities_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_Amenities_Code_NotDeleted] ON [dbo].[Amenities]
(
	[AmenityCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_AmenityCategories_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_AmenityCategories_Code_NotDeleted] ON [dbo].[AmenityCategories]
(
	[CategoryCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_BedTypes_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_BedTypes_Code_NotDeleted] ON [dbo].[BedTypes]
(
	[BedTypeCode] ASC
)
WHERE ([IsDeleted]=(0) AND [BedTypeCode] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_BookingDailyRates_BookingId_Date]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_BookingDailyRates_BookingId_Date] ON [dbo].[BookingDailyRates]
(
	[BookingId] ASC,
	[RateDate] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_BookingGuests_BookingId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_BookingGuests_BookingId] ON [dbo].[BookingGuests]
(
	[BookingId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_BookingPayments_BookingId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_BookingPayments_BookingId] ON [dbo].[BookingPayments]
(
	[BookingId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_BookingRoomLines_BookingId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_BookingRoomLines_BookingId] ON [dbo].[BookingRoomLines]
(
	[BookingId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_BookingRooms_BookingId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_BookingRooms_BookingId] ON [dbo].[BookingRooms]
(
	[BookingId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_BookingRooms_RoomId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_BookingRooms_RoomId] ON [dbo].[BookingRooms]
(
	[RoomId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Bookings_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Bookings_HotelId] ON [dbo].[Bookings]
(
	[HotelId] ASC,
	[BookingStatus] ASC,
	[CheckInDate] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Bookings_UserId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Bookings_UserId] ON [dbo].[Bookings]
(
	[UserId] ASC,
	[CreatedAt] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_BookingSources_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_BookingSources_Code_NotDeleted] ON [dbo].[BookingSources]
(
	[BookingSourceCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_BookingStatusHistories_BookingId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_BookingStatusHistories_BookingId] ON [dbo].[BookingStatusHistories]
(
	[BookingId] ASC,
	[ChangedOnUtc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UQ_Buildings_HotelId_Id]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UQ_Buildings_HotelId_Id] ON [dbo].[Buildings]
(
	[HotelId] ASC,
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_Buildings_Hotel_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_Buildings_Hotel_Code_NotDeleted] ON [dbo].[Buildings]
(
	[HotelId] ASC,
	[BuildingCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_CancellationPolicies_Code]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_CancellationPolicies_Code] ON [dbo].[CancellationPolicies]
(
	[PolicyCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_CorporateCustomers_Hotel_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_CorporateCustomers_Hotel_Code_NotDeleted] ON [dbo].[CorporateCustomers]
(
	[HotelId] ASC,
	[CorporateCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Customers_Hotel_Phone_Email]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Customers_Hotel_Phone_Email] ON [dbo].[Customers]
(
	[HotelId] ASC,
	[Phone] ASC,
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_CustomerTypes_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_CustomerTypes_Code_NotDeleted] ON [dbo].[CustomerTypes]
(
	[CustomerTypeCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_DocumentTypes_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_DocumentTypes_Code_NotDeleted] ON [dbo].[DocumentTypes]
(
	[DocumentTypeCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UQ_Floors_HotelId_BuildingId_Id]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UQ_Floors_HotelId_BuildingId_Id] ON [dbo].[Floors]
(
	[HotelId] ASC,
	[BuildingId] ASC,
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_Floors_Hotel_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_Floors_Hotel_Code_NotDeleted] ON [dbo].[Floors]
(
	[HotelId] ASC,
	[FloorCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_GuestCategories_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_GuestCategories_Code_NotDeleted] ON [dbo].[GuestCategories]
(
	[GuestCategoryCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Guests_Hotel_Phone_Email]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Guests_Hotel_Phone_Email] ON [dbo].[Guests]
(
	[HotelId] ASC,
	[Phone] ASC,
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_GuestTypes_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_GuestTypes_Code_NotDeleted] ON [dbo].[GuestTypes]
(
	[GuestTypeCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_HotelAddresses_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_HotelAddresses_HotelId] ON [dbo].[HotelAddresses]
(
	[HotelId] ASC,
	[Status] ASC,
	[IsDeleted] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_HotelAddresses_OnePrimary_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_HotelAddresses_OnePrimary_NotDeleted] ON [dbo].[HotelAddresses]
(
	[HotelId] ASC,
	[AddressType] ASC
)
WHERE ([IsPrimary]=(1) AND [IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_HotelAmenities_Hotel_Amenity_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_HotelAmenities_Hotel_Amenity_NotDeleted] ON [dbo].[HotelAmenities]
(
	[HotelId] ASC,
	[AmenityId] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_HotelBillingSettings_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_HotelBillingSettings_HotelId] ON [dbo].[HotelBillingSettings]
(
	[HotelId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_HotelBookingPolicySettings_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_HotelBookingPolicySettings_HotelId] ON [dbo].[HotelBookingPolicySettings]
(
	[HotelId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_HotelContacts_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_HotelContacts_HotelId] ON [dbo].[HotelContacts]
(
	[HotelId] ASC,
	[ContactType] ASC,
	[Status] ASC,
	[IsDeleted] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_HotelContacts_Primary_ByType_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_HotelContacts_Primary_ByType_NotDeleted] ON [dbo].[HotelContacts]
(
	[HotelId] ASC,
	[ContactType] ASC
)
WHERE ([IsPrimary]=(1) AND [IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_HotelDepartments_Hotel_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_HotelDepartments_Hotel_Code_NotDeleted] ON [dbo].[HotelDepartments]
(
	[HotelId] ASC,
	[DepartmentCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_HotelIntegrationSettings_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_HotelIntegrationSettings_HotelId] ON [dbo].[HotelIntegrationSettings]
(
	[HotelId] ASC,
	[IntegrationType] ASC,
	[ProviderName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_HotelMediaAssets_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_HotelMediaAssets_HotelId] ON [dbo].[HotelMediaAssets]
(
	[HotelId] ASC,
	[AssetType] ASC,
	[Status] ASC,
	[IsDeleted] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_HotelNotificationSettings_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_HotelNotificationSettings_HotelId] ON [dbo].[HotelNotificationSettings]
(
	[HotelId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_HotelNumberSequences_Hotel_SequenceType]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_HotelNumberSequences_Hotel_SequenceType] ON [dbo].[HotelNumberSequences]
(
	[HotelId] ASC,
	[SequenceType] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_HotelOperationalSettings_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_HotelOperationalSettings_HotelId] ON [dbo].[HotelOperationalSettings]
(
	[HotelId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Hotels_HotelName]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Hotels_HotelName] ON [dbo].[Hotels]
(
	[HotelName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Hotels_Owner_Status]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Hotels_Owner_Status] ON [dbo].[Hotels]
(
	[OwnerId] ASC,
	[Status] ASC,
	[IsDeleted] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_Hotels_HotelCode_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_Hotels_HotelCode_NotDeleted] ON [dbo].[Hotels]
(
	[HotelCode] ASC
)
WHERE ([IsDeleted]=(0) AND [HotelCode] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_Hotels_Owner_DefaultHotel_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_Hotels_Owner_DefaultHotel_NotDeleted] ON [dbo].[Hotels]
(
	[OwnerId] ASC
)
WHERE ([IsDefaultHotel]=(1) AND [IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_HotelStaffAssignments_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_HotelStaffAssignments_HotelId] ON [dbo].[HotelStaffAssignments]
(
	[HotelId] ASC,
	[Status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_HotelStaffAssignments_UserId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_HotelStaffAssignments_UserId] ON [dbo].[HotelStaffAssignments]
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_HotelTaxRegistrations_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_HotelTaxRegistrations_HotelId] ON [dbo].[HotelTaxRegistrations]
(
	[HotelId] ASC,
	[Status] ASC,
	[IsDeleted] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_HotelTaxRegistrations_Default_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_HotelTaxRegistrations_Default_NotDeleted] ON [dbo].[HotelTaxRegistrations]
(
	[HotelId] ASC,
	[TaxRegistrationType] ASC
)
WHERE ([IsDefault]=(1) AND [IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_MealPlans_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_MealPlans_Code_NotDeleted] ON [dbo].[MealPlans]
(
	[MealPlanCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_NotificationTemplates_Global_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_NotificationTemplates_Global_Code_NotDeleted] ON [dbo].[NotificationTemplates]
(
	[TemplateCode] ASC,
	[Channel] ASC
)
WHERE ([HotelId] IS NULL AND [IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_NotificationTemplates_Hotel_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_NotificationTemplates_Hotel_Code_NotDeleted] ON [dbo].[NotificationTemplates]
(
	[HotelId] ASC,
	[TemplateCode] ASC,
	[Channel] ASC
)
WHERE ([HotelId] IS NOT NULL AND [IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_PaymentMethods_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_PaymentMethods_Code_NotDeleted] ON [dbo].[PaymentMethods]
(
	[PaymentMethodCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_Payments_BookingId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_Payments_BookingId] ON [dbo].[Payments]
(
	[BookingId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UQ_PromoCodes_HotelId_Id]    Script Date: 10/05/2026 1:26:07 PM ******/
ALTER TABLE [dbo].[PromoCodes] ADD  CONSTRAINT [UQ_PromoCodes_HotelId_Id] UNIQUE NONCLUSTERED 
(
	[HotelId] ASC,
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_PromoCodes_AvailabilitySearch]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_PromoCodes_AvailabilitySearch] ON [dbo].[PromoCodes]
(
	[HotelId] ASC,
	[PromoCode] ASC,
	[Status] ASC,
	[IsDeleted] ASC,
	[ValidFrom] ASC,
	[ValidTo] ASC
)
INCLUDE([DiscountType],[DiscountValue],[MinimumBookingAmount],[MaximumDiscountAmount],[UsageLimit],[UsedCount],[IsPublic]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_PromoCodes_Hotel_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_PromoCodes_Hotel_Code_NotDeleted] ON [dbo].[PromoCodes]
(
	[HotelId] ASC,
	[PromoCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_PropertyTypes_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_PropertyTypes_Code_NotDeleted] ON [dbo].[PropertyTypes]
(
	[PropertyTypeCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UQ_RatePlans_HotelId_Id]    Script Date: 10/05/2026 1:26:07 PM ******/
ALTER TABLE [dbo].[RatePlans] ADD  CONSTRAINT [UQ_RatePlans_HotelId_Id] UNIQUE NONCLUSTERED 
(
	[HotelId] ASC,
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_RatePlans_Hotel_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_RatePlans_Hotel_Code_NotDeleted] ON [dbo].[RatePlans]
(
	[HotelId] ASC,
	[RatePlanCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_RefreshTokens_UserId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_RefreshTokens_UserId] ON [dbo].[RefreshTokens]
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_RefreshTokens_Token]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_RefreshTokens_Token] ON [dbo].[RefreshTokens]
(
	[Token] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Reviews_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Reviews_HotelId] ON [dbo].[Reviews]
(
	[HotelId] ASC,
	[CreatedAt] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Reviews_UserId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Reviews_UserId] ON [dbo].[Reviews]
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_Reviews_BookingId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_Reviews_BookingId] ON [dbo].[Reviews]
(
	[BookingId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_Roles_RoleName]    Script Date: 10/05/2026 1:26:07 PM ******/
ALTER TABLE [dbo].[Roles] ADD  CONSTRAINT [UQ_Roles_RoleName] UNIQUE NONCLUSTERED 
(
	[RoleName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_RoomAmenities_Room_Amenity_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_RoomAmenities_Room_Amenity_NotDeleted] ON [dbo].[RoomAmenities]
(
	[RoomId] ASC,
	[AmenityId] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_RoomImportBatches_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_RoomImportBatches_HotelId] ON [dbo].[RoomImportBatches]
(
	[HotelId] ASC,
	[CreatedOnUtc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_RoomImportRows_BatchId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_RoomImportRows_BatchId] ON [dbo].[RoomImportRows]
(
	[BatchId] ASC,
	[RowNumber] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_RoomInventories_AvailabilitySearch]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_RoomInventories_AvailabilitySearch] ON [dbo].[RoomInventories]
(
	[HotelId] ASC,
	[RoomTypeId] ASC,
	[InventoryDate] ASC,
	[Status] ASC,
	[StopSell] ASC
)
INCLUDE([TotalRooms],[BookedRooms],[BlockedRooms]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_RoomInventories_Hotel_RoomType_Date]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_RoomInventories_Hotel_RoomType_Date] ON [dbo].[RoomInventories]
(
	[HotelId] ASC,
	[RoomTypeId] ASC,
	[InventoryDate] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_RoomMediaAssets_HotelId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_RoomMediaAssets_HotelId] ON [dbo].[RoomMediaAssets]
(
	[HotelId] ASC,
	[AssetType] ASC,
	[Status] ASC,
	[IsDeleted] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_RoomMediaAssets_RoomId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_RoomMediaAssets_RoomId] ON [dbo].[RoomMediaAssets]
(
	[RoomId] ASC,
	[Status] ASC,
	[IsDeleted] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_RoomRateCalendars_AvailabilitySearch]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_RoomRateCalendars_AvailabilitySearch] ON [dbo].[RoomRateCalendars]
(
	[HotelId] ASC,
	[RoomTypeId] ASC,
	[RatePlanId] ASC,
	[RateDate] ASC,
	[Status] ASC,
	[StopSell] ASC
)
INCLUDE([BaseRate],[TaxProfileId],[MinimumStayNights],[MaximumStayNights]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_RoomRateCalendars_Hotel_RoomType_RatePlan_Date]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_RoomRateCalendars_Hotel_RoomType_RatePlan_Date] ON [dbo].[RoomRateCalendars]
(
	[HotelId] ASC,
	[RoomTypeId] ASC,
	[RatePlanId] ASC,
	[RateDate] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Rooms_AvailableForBooking]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Rooms_AvailableForBooking] ON [dbo].[Rooms]
(
	[HotelId] ASC,
	[RoomTypeId] ASC,
	[IsAvailableForBooking] ASC,
	[OperationalStatus] ASC,
	[OccupancyStatus] ASC,
	[HousekeepingStatus] ASC,
	[MaintenanceStatus] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Rooms_Hotel_Building_Floor]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Rooms_Hotel_Building_Floor] ON [dbo].[Rooms]
(
	[HotelId] ASC,
	[BuildingId] ASC,
	[FloorId] ASC,
	[IsDeleted] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Rooms_RoomTypeId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_Rooms_RoomTypeId] ON [dbo].[Rooms]
(
	[RoomTypeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_Rooms_Hotel_RoomNumber_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_Rooms_Hotel_RoomNumber_NotDeleted] ON [dbo].[Rooms]
(
	[HotelId] ASC,
	[RoomNumber] ASC
)
WHERE ([IsDeleted]=(0) AND [HotelId] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_RoomStatusHistory_RoomId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_RoomStatusHistory_RoomId] ON [dbo].[RoomStatusHistory]
(
	[RoomId] ASC,
	[CreatedOnUtc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UX_RoomTypeAmenities_RoomType_Amenity_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_RoomTypeAmenities_RoomType_Amenity_NotDeleted] ON [dbo].[RoomTypeAmenities]
(
	[RoomTypeId] ASC,
	[AmenityId] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_RoomTypes_Hotel_Status]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_RoomTypes_Hotel_Status] ON [dbo].[RoomTypes]
(
	[HotelId] ASC,
	[Status] ASC,
	[IsDeleted] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UQ_RoomTypes_HotelId_RoomTypeId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UQ_RoomTypes_HotelId_RoomTypeId] ON [dbo].[RoomTypes]
(
	[HotelId] ASC,
	[RoomTypeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_RoomTypes_Hotel_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_RoomTypes_Hotel_Code_NotDeleted] ON [dbo].[RoomTypes]
(
	[HotelId] ASC,
	[RoomTypeCode] ASC
)
WHERE ([IsDeleted]=(0) AND [RoomTypeCode] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_RoomViewTypes_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_RoomViewTypes_Code_NotDeleted] ON [dbo].[RoomViewTypes]
(
	[ViewTypeCode] ASC
)
WHERE ([IsDeleted]=(0) AND [ViewTypeCode] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_TaxProfiles_Code]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_TaxProfiles_Code] ON [dbo].[TaxProfiles]
(
	[TaxProfileCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_Themes_NormalizedThemeName_Active]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_Themes_NormalizedThemeName_Active] ON [dbo].[Themes]
(
	[NormalizedThemeName] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_ThemeSettings_ThemeId_SettingKey]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_ThemeSettings_ThemeId_SettingKey] ON [dbo].[ThemeSettings]
(
	[ThemeId] ASC,
	[SettingKey] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_ThemeVisualAssets_ThemeId_AssetKey]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_ThemeVisualAssets_ThemeId_AssetKey] ON [dbo].[ThemeVisualAssets]
(
	[ThemeId] ASC,
	[AssetKey] ASC,
	[CreatedOnUtc] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_TimeZones_Code]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_TimeZones_Code] ON [dbo].[TimeZones]
(
	[TimeZoneCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_TravelAgents_Hotel_Code_NotDeleted]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE UNIQUE NONCLUSTERED INDEX [UX_TravelAgents_Hotel_Code_NotDeleted] ON [dbo].[TravelAgents]
(
	[HotelId] ASC,
	[AgentCode] ASC
)
WHERE ([IsDeleted]=(0))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_UserRoles_RoleId]    Script Date: 10/05/2026 1:26:07 PM ******/
CREATE NONCLUSTERED INDEX [IX_UserRoles_RoleId] ON [dbo].[UserRoles]
(
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_Users_Email]    Script Date: 10/05/2026 1:26:07 PM ******/
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [UQ_Users_Email] UNIQUE NONCLUSTERED 
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[Amenities] ADD  CONSTRAINT [DF_Amenities_AmenityLevel]  DEFAULT ('Both') FOR [AmenityLevel]
GO
ALTER TABLE [dbo].[Amenities] ADD  CONSTRAINT [DF_Amenities_IsChargeable]  DEFAULT ((0)) FOR [IsChargeable]
GO
ALTER TABLE [dbo].[Amenities] ADD  CONSTRAINT [DF_Amenities_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[Amenities] ADD  CONSTRAINT [DF_Amenities_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[Amenities] ADD  CONSTRAINT [DF_Amenities_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[Amenities] ADD  CONSTRAINT [DF_Amenities_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[AmenityCategories] ADD  CONSTRAINT [DF_AmenityCategories_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[AmenityCategories] ADD  CONSTRAINT [DF_AmenityCategories_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[AmenityCategories] ADD  CONSTRAINT [DF_AmenityCategories_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[AmenityCategories] ADD  CONSTRAINT [DF_AmenityCategories_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[BedTypes] ADD  CONSTRAINT [DF_BedTypes_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[BedTypes] ADD  CONSTRAINT [DF_BedTypes_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[BedTypes] ADD  CONSTRAINT [DF_BedTypes_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[BedTypes] ADD  CONSTRAINT [DF_BedTypes_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[BookingDailyRates] ADD  CONSTRAINT [DF_BookingDailyRates_Id]  DEFAULT (newsequentialid()) FOR [BookingDailyRateId]
GO
ALTER TABLE [dbo].[BookingGuests] ADD  CONSTRAINT [DF_BookingGuests_Id]  DEFAULT (newsequentialid()) FOR [BookingGuestId]
GO
ALTER TABLE [dbo].[BookingPayments] ADD  CONSTRAINT [DF_BookingPayments_Id]  DEFAULT (newsequentialid()) FOR [BookingPaymentId]
GO
ALTER TABLE [dbo].[BookingPayments] ADD  CONSTRAINT [DF_BookingPayments_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[BookingRoomLines] ADD  CONSTRAINT [DF_BookingRoomLines_Id]  DEFAULT (newsequentialid()) FOR [BookingRoomLineId]
GO
ALTER TABLE [dbo].[BookingRoomLines] ADD  CONSTRAINT [DF_BookingRoomLines_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[BookingRooms] ADD  CONSTRAINT [DF_BookingRooms_BookingRoomId]  DEFAULT (newsequentialid()) FOR [BookingRoomId]
GO
ALTER TABLE [dbo].[Bookings] ADD  CONSTRAINT [DF_Bookings_BookingId]  DEFAULT (newsequentialid()) FOR [BookingId]
GO
ALTER TABLE [dbo].[Bookings] ADD  CONSTRAINT [DF_Bookings_BookingStatus]  DEFAULT ('Draft') FOR [BookingStatus]
GO
ALTER TABLE [dbo].[Bookings] ADD  CONSTRAINT [DF_Bookings_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Bookings] ADD  CONSTRAINT [DF_Bookings_AmountPaid]  DEFAULT ((0)) FOR [AmountPaid]
GO
ALTER TABLE [dbo].[BookingSources] ADD  CONSTRAINT [DF_BookingSources_CommissionApplicable]  DEFAULT ((0)) FOR [CommissionApplicable]
GO
ALTER TABLE [dbo].[BookingSources] ADD  CONSTRAINT [DF_BookingSources_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[BookingSources] ADD  CONSTRAINT [DF_BookingSources_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[BookingSources] ADD  CONSTRAINT [DF_BookingSources_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[BookingSources] ADD  CONSTRAINT [DF_BookingSources_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[BookingStatusHistories] ADD  CONSTRAINT [DF_BookingStatusHistories_Id]  DEFAULT (newsequentialid()) FOR [BookingStatusHistoryId]
GO
ALTER TABLE [dbo].[BookingStatusHistories] ADD  CONSTRAINT [DF_BookingStatusHistories_ChangedOnUtc]  DEFAULT (sysutcdatetime()) FOR [ChangedOnUtc]
GO
ALTER TABLE [dbo].[Buildings] ADD  CONSTRAINT [DF_Buildings_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[Buildings] ADD  CONSTRAINT [DF_Buildings_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[Buildings] ADD  CONSTRAINT [DF_Buildings_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[Buildings] ADD  CONSTRAINT [DF_Buildings_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[CancellationPolicies] ADD  CONSTRAINT [DF_CancellationPolicies_FreeHours]  DEFAULT ((0)) FOR [FreeCancellationBeforeHours]
GO
ALTER TABLE [dbo].[CancellationPolicies] ADD  CONSTRAINT [DF_CancellationPolicies_CancelChargeType]  DEFAULT ('None') FOR [CancellationChargeType]
GO
ALTER TABLE [dbo].[CancellationPolicies] ADD  CONSTRAINT [DF_CancellationPolicies_CancelChargeValue]  DEFAULT ((0)) FOR [CancellationChargeValue]
GO
ALTER TABLE [dbo].[CancellationPolicies] ADD  CONSTRAINT [DF_CancellationPolicies_NoShowChargeType]  DEFAULT ('None') FOR [NoShowChargeType]
GO
ALTER TABLE [dbo].[CancellationPolicies] ADD  CONSTRAINT [DF_CancellationPolicies_NoShowChargeValue]  DEFAULT ((0)) FOR [NoShowChargeValue]
GO
ALTER TABLE [dbo].[CancellationPolicies] ADD  CONSTRAINT [DF_CancellationPolicies_RefundAllowed]  DEFAULT ((1)) FOR [RefundAllowed]
GO
ALTER TABLE [dbo].[CancellationPolicies] ADD  CONSTRAINT [DF_CancellationPolicies_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[CorporateCustomers] ADD  CONSTRAINT [DF_CorporateCustomers_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[CorporateCustomers] ADD  CONSTRAINT [DF_CorporateCustomers_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[CorporateCustomers] ADD  CONSTRAINT [DF_CorporateCustomers_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[CorporateCustomers] ADD  CONSTRAINT [DF_CorporateCustomers_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Currencies] ADD  CONSTRAINT [DF_Currencies_DecimalPlaces]  DEFAULT ((2)) FOR [DecimalPlaces]
GO
ALTER TABLE [dbo].[Currencies] ADD  CONSTRAINT [DF_Currencies_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[Customers] ADD  CONSTRAINT [DF_Customers_CustomerId]  DEFAULT (newsequentialid()) FOR [CustomerId]
GO
ALTER TABLE [dbo].[Customers] ADD  CONSTRAINT [DF_Customers_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[Customers] ADD  CONSTRAINT [DF_Customers_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[CustomerTypes] ADD  CONSTRAINT [DF_CustomerTypes_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[CustomerTypes] ADD  CONSTRAINT [DF_CustomerTypes_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[CustomerTypes] ADD  CONSTRAINT [DF_CustomerTypes_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[CustomerTypes] ADD  CONSTRAINT [DF_CustomerTypes_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[DocumentTypes] ADD  CONSTRAINT [DF_DocumentTypes_IsMandatory]  DEFAULT ((0)) FOR [IsMandatory]
GO
ALTER TABLE [dbo].[DocumentTypes] ADD  CONSTRAINT [DF_DocumentTypes_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[DocumentTypes] ADD  CONSTRAINT [DF_DocumentTypes_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[DocumentTypes] ADD  CONSTRAINT [DF_DocumentTypes_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[DocumentTypes] ADD  CONSTRAINT [DF_DocumentTypes_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Floors] ADD  CONSTRAINT [DF_Floors_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[Floors] ADD  CONSTRAINT [DF_Floors_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[Floors] ADD  CONSTRAINT [DF_Floors_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[Floors] ADD  CONSTRAINT [DF_Floors_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[GuestCategories] ADD  CONSTRAINT [DF_GuestCategories_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[GuestCategories] ADD  CONSTRAINT [DF_GuestCategories_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[GuestCategories] ADD  CONSTRAINT [DF_GuestCategories_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[GuestCategories] ADD  CONSTRAINT [DF_GuestCategories_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Guests] ADD  CONSTRAINT [DF_Guests_GuestId]  DEFAULT (newsequentialid()) FOR [GuestId]
GO
ALTER TABLE [dbo].[Guests] ADD  CONSTRAINT [DF_Guests_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[Guests] ADD  CONSTRAINT [DF_Guests_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[GuestTypes] ADD  CONSTRAINT [DF_GuestTypes_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[GuestTypes] ADD  CONSTRAINT [DF_GuestTypes_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[GuestTypes] ADD  CONSTRAINT [DF_GuestTypes_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[GuestTypes] ADD  CONSTRAINT [DF_GuestTypes_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[HotelAddresses] ADD  CONSTRAINT [DF_HotelAddresses_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelAddresses] ADD  CONSTRAINT [DF_HotelAddresses_AddressType]  DEFAULT ('Physical') FOR [AddressType]
GO
ALTER TABLE [dbo].[HotelAddresses] ADD  CONSTRAINT [DF_HotelAddresses_Country]  DEFAULT ('India') FOR [Country]
GO
ALTER TABLE [dbo].[HotelAddresses] ADD  CONSTRAINT [DF_HotelAddresses_IsPrimary]  DEFAULT ((1)) FOR [IsPrimary]
GO
ALTER TABLE [dbo].[HotelAddresses] ADD  CONSTRAINT [DF_HotelAddresses_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelAddresses] ADD  CONSTRAINT [DF_HotelAddresses_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelAddresses] ADD  CONSTRAINT [DF_HotelAddresses_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[HotelAmenities] ADD  CONSTRAINT [DF_HotelAmenities_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelAmenities] ADD  CONSTRAINT [DF_HotelAmenities_IsAvailable]  DEFAULT ((1)) FOR [IsAvailable]
GO
ALTER TABLE [dbo].[HotelAmenities] ADD  CONSTRAINT [DF_HotelAmenities_IsFree]  DEFAULT ((1)) FOR [IsFree]
GO
ALTER TABLE [dbo].[HotelAmenities] ADD  CONSTRAINT [DF_HotelAmenities_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[HotelAmenities] ADD  CONSTRAINT [DF_HotelAmenities_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelAmenities] ADD  CONSTRAINT [DF_HotelAmenities_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelAmenities] ADD  CONSTRAINT [DF_HotelAmenities_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[HotelBillingSettings] ADD  CONSTRAINT [DF_HotelBillingSettings_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelBillingSettings] ADD  CONSTRAINT [DF_HotelBillingSettings_TaxApplicable]  DEFAULT ((1)) FOR [TaxApplicable]
GO
ALTER TABLE [dbo].[HotelBillingSettings] ADD  CONSTRAINT [DF_HotelBillingSettings_AdvanceRequired]  DEFAULT ((0)) FOR [AdvancePaymentRequired]
GO
ALTER TABLE [dbo].[HotelBillingSettings] ADD  CONSTRAINT [DF_HotelBillingSettings_AllowPayAtHotel]  DEFAULT ((1)) FOR [AllowPayAtHotel]
GO
ALTER TABLE [dbo].[HotelBillingSettings] ADD  CONSTRAINT [DF_HotelBillingSettings_AllowOnlinePayment]  DEFAULT ((1)) FOR [AllowOnlinePayment]
GO
ALTER TABLE [dbo].[HotelBillingSettings] ADD  CONSTRAINT [DF_HotelBillingSettings_AllowPartialPayment]  DEFAULT ((0)) FOR [AllowPartialPayment]
GO
ALTER TABLE [dbo].[HotelBillingSettings] ADD  CONSTRAINT [DF_HotelBillingSettings_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelBillingSettings] ADD  CONSTRAINT [DF_HotelBillingSettings_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_IdProofRequired]  DEFAULT ((0)) FOR [IdProofRequired]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_IdProofRequiredAt]  DEFAULT ('CheckIn') FOR [IdProofRequiredAt]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_MinimumGuestAge]  DEFAULT ((18)) FOR [MinimumGuestAge]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_ChildrenAllowed]  DEFAULT ((1)) FOR [ChildrenAllowed]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_PetsAllowed]  DEFAULT ((0)) FOR [PetsAllowed]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_SmokingAllowed]  DEFAULT ((0)) FOR [SmokingAllowed]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_UnmarriedAllowed]  DEFAULT ((0)) FOR [UnmarriedCouplesAllowed]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_LocalIdAllowed]  DEFAULT ((1)) FOR [LocalIdAllowed]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] ADD  CONSTRAINT [DF_HotelBookingPolicySettings_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelContacts] ADD  CONSTRAINT [DF_HotelContacts_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelContacts] ADD  CONSTRAINT [DF_HotelContacts_IsPrimary]  DEFAULT ((0)) FOR [IsPrimary]
GO
ALTER TABLE [dbo].[HotelContacts] ADD  CONSTRAINT [DF_HotelContacts_IsVerified]  DEFAULT ((0)) FOR [IsVerified]
GO
ALTER TABLE [dbo].[HotelContacts] ADD  CONSTRAINT [DF_HotelContacts_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[HotelContacts] ADD  CONSTRAINT [DF_HotelContacts_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelContacts] ADD  CONSTRAINT [DF_HotelContacts_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelContacts] ADD  CONSTRAINT [DF_HotelContacts_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[HotelDepartments] ADD  CONSTRAINT [DF_HotelDepartments_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelDepartments] ADD  CONSTRAINT [DF_HotelDepartments_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelDepartments] ADD  CONSTRAINT [DF_HotelDepartments_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelDepartments] ADD  CONSTRAINT [DF_HotelDepartments_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[HotelIntegrationSettings] ADD  CONSTRAINT [DF_HotelIntegrationSettings_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelIntegrationSettings] ADD  CONSTRAINT [DF_HotelIntegrationSettings_Environment]  DEFAULT ('Sandbox') FOR [Environment]
GO
ALTER TABLE [dbo].[HotelIntegrationSettings] ADD  CONSTRAINT [DF_HotelIntegrationSettings_IsEnabled]  DEFAULT ((0)) FOR [IsEnabled]
GO
ALTER TABLE [dbo].[HotelIntegrationSettings] ADD  CONSTRAINT [DF_HotelIntegrationSettings_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelIntegrationSettings] ADD  CONSTRAINT [DF_HotelIntegrationSettings_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelMediaAssets] ADD  CONSTRAINT [DF_HotelMediaAssets_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelMediaAssets] ADD  CONSTRAINT [DF_HotelMediaAssets_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[HotelMediaAssets] ADD  CONSTRAINT [DF_HotelMediaAssets_IsPrimary]  DEFAULT ((0)) FOR [IsPrimary]
GO
ALTER TABLE [dbo].[HotelMediaAssets] ADD  CONSTRAINT [DF_HotelMediaAssets_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelMediaAssets] ADD  CONSTRAINT [DF_HotelMediaAssets_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelMediaAssets] ADD  CONSTRAINT [DF_HotelMediaAssets_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[HotelNotificationSettings] ADD  CONSTRAINT [DF_HotelNotificationSettings_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelNotificationSettings] ADD  CONSTRAINT [DF_HotelNotificationSettings_ConfirmationEmail]  DEFAULT ((1)) FOR [SendBookingConfirmationEmail]
GO
ALTER TABLE [dbo].[HotelNotificationSettings] ADD  CONSTRAINT [DF_HotelNotificationSettings_ConfirmationSms]  DEFAULT ((0)) FOR [SendBookingConfirmationSms]
GO
ALTER TABLE [dbo].[HotelNotificationSettings] ADD  CONSTRAINT [DF_HotelNotificationSettings_ConfirmationWhatsApp]  DEFAULT ((0)) FOR [SendBookingConfirmationWhatsApp]
GO
ALTER TABLE [dbo].[HotelNotificationSettings] ADD  CONSTRAINT [DF_HotelNotificationSettings_CheckInReminder]  DEFAULT ((1)) FOR [SendCheckInReminder]
GO
ALTER TABLE [dbo].[HotelNotificationSettings] ADD  CONSTRAINT [DF_HotelNotificationSettings_CheckoutReminder]  DEFAULT ((1)) FOR [SendCheckoutReminder]
GO
ALTER TABLE [dbo].[HotelNotificationSettings] ADD  CONSTRAINT [DF_HotelNotificationSettings_Cancellation]  DEFAULT ((1)) FOR [SendCancellationNotification]
GO
ALTER TABLE [dbo].[HotelNotificationSettings] ADD  CONSTRAINT [DF_HotelNotificationSettings_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelNotificationSettings] ADD  CONSTRAINT [DF_HotelNotificationSettings_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelNumberSequences] ADD  CONSTRAINT [DF_HotelNumberSequences_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelNumberSequences] ADD  CONSTRAINT [DF_HotelNumberSequences_StartingNumber]  DEFAULT ((1)) FOR [StartingNumber]
GO
ALTER TABLE [dbo].[HotelNumberSequences] ADD  CONSTRAINT [DF_HotelNumberSequences_CurrentNumber]  DEFAULT ((0)) FOR [CurrentNumber]
GO
ALTER TABLE [dbo].[HotelNumberSequences] ADD  CONSTRAINT [DF_HotelNumberSequences_NumberLength]  DEFAULT ((6)) FOR [NumberLength]
GO
ALTER TABLE [dbo].[HotelNumberSequences] ADD  CONSTRAINT [DF_HotelNumberSequences_ResetFrequency]  DEFAULT ('Never') FOR [ResetFrequency]
GO
ALTER TABLE [dbo].[HotelNumberSequences] ADD  CONSTRAINT [DF_HotelNumberSequences_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelNumberSequences] ADD  CONSTRAINT [DF_HotelNumberSequences_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_DefaultCheckInTime]  DEFAULT ('14:00') FOR [DefaultCheckInTime]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_DefaultCheckoutTime]  DEFAULT ('11:00') FOR [DefaultCheckoutTime]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_EarlyCheckInAllowed]  DEFAULT ((0)) FOR [EarlyCheckInAllowed]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_LateCheckoutAllowed]  DEFAULT ((0)) FOR [LateCheckoutAllowed]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_MinimumBookingNights]  DEFAULT ((1)) FOR [MinimumBookingNights]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_SameDayBookingAllowed]  DEFAULT ((1)) FOR [SameDayBookingAllowed]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_AutoRoomAssignment]  DEFAULT ((1)) FOR [AutoRoomAssignment]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_OverbookingAllowed]  DEFAULT ((0)) FOR [OverbookingAllowed]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_HousekeepingRequired]  DEFAULT ((1)) FOR [HousekeepingRequiredBeforeCheckIn]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_DefaultRoomStatus]  DEFAULT ('Dirty') FOR [DefaultRoomStatusOnCheckout]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelOperationalSettings] ADD  CONSTRAINT [DF_HotelOperationalSettings_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[Hotels] ADD  CONSTRAINT [DF_Hotels_HotelId]  DEFAULT (newsequentialid()) FOR [HotelId]
GO
ALTER TABLE [dbo].[Hotels] ADD  CONSTRAINT [DF_Hotels_DefaultCurrencyCode]  DEFAULT ('INR') FOR [DefaultCurrencyCode]
GO
ALTER TABLE [dbo].[Hotels] ADD  CONSTRAINT [DF_Hotels_DefaultLanguageCode]  DEFAULT ('en-IN') FOR [DefaultLanguageCode]
GO
ALTER TABLE [dbo].[Hotels] ADD  CONSTRAINT [DF_Hotels_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[Hotels] ADD  CONSTRAINT [DF_Hotels_IsDefaultHotel]  DEFAULT ((0)) FOR [IsDefaultHotel]
GO
ALTER TABLE [dbo].[Hotels] ADD  CONSTRAINT [DF_Hotels_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[Hotels] ADD  CONSTRAINT [DF_Hotels_IsActive]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[Hotels] ADD  CONSTRAINT [DF_Hotels_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[Hotels] ADD  CONSTRAINT [DF_Hotels_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[HotelStaffAssignments] ADD  CONSTRAINT [DF_HotelStaffAssignments_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelStaffAssignments] ADD  CONSTRAINT [DF_HotelStaffAssignments_CanAccessHotel]  DEFAULT ((1)) FOR [CanAccessHotel]
GO
ALTER TABLE [dbo].[HotelStaffAssignments] ADD  CONSTRAINT [DF_HotelStaffAssignments_IsPrimaryHotel]  DEFAULT ((0)) FOR [IsPrimaryHotel]
GO
ALTER TABLE [dbo].[HotelStaffAssignments] ADD  CONSTRAINT [DF_HotelStaffAssignments_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelStaffAssignments] ADD  CONSTRAINT [DF_HotelStaffAssignments_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelTaxRegistrations] ADD  CONSTRAINT [DF_HotelTaxRegistrations_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[HotelTaxRegistrations] ADD  CONSTRAINT [DF_HotelTaxRegistrations_IsDefault]  DEFAULT ((0)) FOR [IsDefault]
GO
ALTER TABLE [dbo].[HotelTaxRegistrations] ADD  CONSTRAINT [DF_HotelTaxRegistrations_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[HotelTaxRegistrations] ADD  CONSTRAINT [DF_HotelTaxRegistrations_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[HotelTaxRegistrations] ADD  CONSTRAINT [DF_HotelTaxRegistrations_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[MealPlans] ADD  CONSTRAINT [DF_MealPlans_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[MealPlans] ADD  CONSTRAINT [DF_MealPlans_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[MealPlans] ADD  CONSTRAINT [DF_MealPlans_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[MealPlans] ADD  CONSTRAINT [DF_MealPlans_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[NotificationTemplates] ADD  CONSTRAINT [DF_NotificationTemplates_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[NotificationTemplates] ADD  CONSTRAINT [DF_NotificationTemplates_IsDefault]  DEFAULT ((0)) FOR [IsDefault]
GO
ALTER TABLE [dbo].[NotificationTemplates] ADD  CONSTRAINT [DF_NotificationTemplates_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[NotificationTemplates] ADD  CONSTRAINT [DF_NotificationTemplates_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[NotificationTemplates] ADD  CONSTRAINT [DF_NotificationTemplates_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[PaymentMethods] ADD  CONSTRAINT [DF_PaymentMethods_RequiresReferenceNumber]  DEFAULT ((0)) FOR [RequiresReferenceNumber]
GO
ALTER TABLE [dbo].[PaymentMethods] ADD  CONSTRAINT [DF_PaymentMethods_IsOnline]  DEFAULT ((0)) FOR [IsOnline]
GO
ALTER TABLE [dbo].[PaymentMethods] ADD  CONSTRAINT [DF_PaymentMethods_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[PaymentMethods] ADD  CONSTRAINT [DF_PaymentMethods_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[PaymentMethods] ADD  CONSTRAINT [DF_PaymentMethods_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[PaymentMethods] ADD  CONSTRAINT [DF_PaymentMethods_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Payments] ADD  CONSTRAINT [DF_Payments_PaymentId]  DEFAULT (newsequentialid()) FOR [PaymentId]
GO
ALTER TABLE [dbo].[Payments] ADD  CONSTRAINT [DF_Payments_Status]  DEFAULT ('Pending') FOR [Status]
GO
ALTER TABLE [dbo].[PromoCodes] ADD  CONSTRAINT [DF_PromoCodes_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[PromoCodes] ADD  CONSTRAINT [DF_PromoCodes_IsPublic]  DEFAULT ((1)) FOR [IsPublic]
GO
ALTER TABLE [dbo].[PromoCodes] ADD  CONSTRAINT [DF_PromoCodes_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[PromoCodes] ADD  CONSTRAINT [DF_PromoCodes_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[PromoCodes] ADD  CONSTRAINT [DF_PromoCodes_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[PropertyTypes] ADD  CONSTRAINT [DF_PropertyTypes_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[PropertyTypes] ADD  CONSTRAINT [DF_PropertyTypes_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[PropertyTypes] ADD  CONSTRAINT [DF_PropertyTypes_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[PropertyTypes] ADD  CONSTRAINT [DF_PropertyTypes_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[RatePlans] ADD  CONSTRAINT [DF_RatePlans_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[RatePlans] ADD  CONSTRAINT [DF_RatePlans_IsRefundable]  DEFAULT ((1)) FOR [IsRefundable]
GO
ALTER TABLE [dbo].[RatePlans] ADD  CONSTRAINT [DF_RatePlans_PayAtHotelAllowed]  DEFAULT ((1)) FOR [PayAtHotelAllowed]
GO
ALTER TABLE [dbo].[RatePlans] ADD  CONSTRAINT [DF_RatePlans_OnlinePaymentRequired]  DEFAULT ((0)) FOR [OnlinePaymentRequired]
GO
ALTER TABLE [dbo].[RatePlans] ADD  CONSTRAINT [DF_RatePlans_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[RatePlans] ADD  CONSTRAINT [DF_RatePlans_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[RatePlans] ADD  CONSTRAINT [DF_RatePlans_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[RatePlans] ADD  CONSTRAINT [DF_RatePlans_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[RefreshTokens] ADD  CONSTRAINT [DF_RefreshTokens_RefreshTokenId]  DEFAULT (newsequentialid()) FOR [RefreshTokenId]
GO
ALTER TABLE [dbo].[RefreshTokens] ADD  CONSTRAINT [DF_RefreshTokens_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Reviews] ADD  CONSTRAINT [DF_Reviews_ReviewId]  DEFAULT (newsequentialid()) FOR [ReviewId]
GO
ALTER TABLE [dbo].[Reviews] ADD  CONSTRAINT [DF_Reviews_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[RoomAmenities] ADD  CONSTRAINT [DF_RoomAmenities_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[RoomAmenities] ADD  CONSTRAINT [DF_RoomAmenities_IsAvailable]  DEFAULT ((1)) FOR [IsAvailable]
GO
ALTER TABLE [dbo].[RoomAmenities] ADD  CONSTRAINT [DF_RoomAmenities_IsFree]  DEFAULT ((1)) FOR [IsFree]
GO
ALTER TABLE [dbo].[RoomAmenities] ADD  CONSTRAINT [DF_RoomAmenities_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[RoomAmenities] ADD  CONSTRAINT [DF_RoomAmenities_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[RoomAmenities] ADD  CONSTRAINT [DF_RoomAmenities_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[RoomAvailability] ADD  CONSTRAINT [DF_RoomAvailability_IsBooked]  DEFAULT ((0)) FOR [IsBooked]
GO
ALTER TABLE [dbo].[RoomImportBatches] ADD  CONSTRAINT [DF_RoomImportBatches_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[RoomImportBatches] ADD  CONSTRAINT [DF_RoomImportBatches_SourceType]  DEFAULT ('BulkCreate') FOR [SourceType]
GO
ALTER TABLE [dbo].[RoomImportBatches] ADD  CONSTRAINT [DF_RoomImportBatches_Status]  DEFAULT ('Draft') FOR [Status]
GO
ALTER TABLE [dbo].[RoomImportBatches] ADD  CONSTRAINT [DF_RoomImportBatches_TotalRows]  DEFAULT ((0)) FOR [TotalRows]
GO
ALTER TABLE [dbo].[RoomImportBatches] ADD  CONSTRAINT [DF_RoomImportBatches_ValidRows]  DEFAULT ((0)) FOR [ValidRows]
GO
ALTER TABLE [dbo].[RoomImportBatches] ADD  CONSTRAINT [DF_RoomImportBatches_FailedRows]  DEFAULT ((0)) FOR [FailedRows]
GO
ALTER TABLE [dbo].[RoomImportBatches] ADD  CONSTRAINT [DF_RoomImportBatches_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[RoomImportRows] ADD  CONSTRAINT [DF_RoomImportRows_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[RoomImportRows] ADD  CONSTRAINT [DF_RoomImportRows_ValidationStatus]  DEFAULT ('Valid') FOR [ValidationStatus]
GO
ALTER TABLE [dbo].[RoomInventories] ADD  CONSTRAINT [DF_RoomInventories_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[RoomInventories] ADD  CONSTRAINT [DF_RoomInventories_TotalRooms]  DEFAULT ((0)) FOR [TotalRooms]
GO
ALTER TABLE [dbo].[RoomInventories] ADD  CONSTRAINT [DF_RoomInventories_BookedRooms]  DEFAULT ((0)) FOR [BookedRooms]
GO
ALTER TABLE [dbo].[RoomInventories] ADD  CONSTRAINT [DF_RoomInventories_BlockedRooms]  DEFAULT ((0)) FOR [BlockedRooms]
GO
ALTER TABLE [dbo].[RoomInventories] ADD  CONSTRAINT [DF_RoomInventories_StopSell]  DEFAULT ((0)) FOR [StopSell]
GO
ALTER TABLE [dbo].[RoomInventories] ADD  CONSTRAINT [DF_RoomInventories_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[RoomInventories] ADD  CONSTRAINT [DF_RoomInventories_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[RoomMediaAssets] ADD  CONSTRAINT [DF_RoomMediaAssets_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[RoomMediaAssets] ADD  CONSTRAINT [DF_RoomMediaAssets_AssetType]  DEFAULT ('Photo') FOR [AssetType]
GO
ALTER TABLE [dbo].[RoomMediaAssets] ADD  CONSTRAINT [DF_RoomMediaAssets_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[RoomMediaAssets] ADD  CONSTRAINT [DF_RoomMediaAssets_IsPrimary]  DEFAULT ((0)) FOR [IsPrimary]
GO
ALTER TABLE [dbo].[RoomMediaAssets] ADD  CONSTRAINT [DF_RoomMediaAssets_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[RoomMediaAssets] ADD  CONSTRAINT [DF_RoomMediaAssets_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[RoomMediaAssets] ADD  CONSTRAINT [DF_RoomMediaAssets_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[RoomRateCalendars] ADD  CONSTRAINT [DF_RoomRateCalendars_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[RoomRateCalendars] ADD  CONSTRAINT [DF_RoomRateCalendars_ExtraAdultRate]  DEFAULT ((0)) FOR [ExtraAdultRate]
GO
ALTER TABLE [dbo].[RoomRateCalendars] ADD  CONSTRAINT [DF_RoomRateCalendars_ExtraChildRate]  DEFAULT ((0)) FOR [ExtraChildRate]
GO
ALTER TABLE [dbo].[RoomRateCalendars] ADD  CONSTRAINT [DF_RoomRateCalendars_ExtraBedRate]  DEFAULT ((0)) FOR [ExtraBedRate]
GO
ALTER TABLE [dbo].[RoomRateCalendars] ADD  CONSTRAINT [DF_RoomRateCalendars_StopSell]  DEFAULT ((0)) FOR [StopSell]
GO
ALTER TABLE [dbo].[RoomRateCalendars] ADD  CONSTRAINT [DF_RoomRateCalendars_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[RoomRateCalendars] ADD  CONSTRAINT [DF_RoomRateCalendars_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_RoomId]  DEFAULT (newsequentialid()) FOR [RoomId]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_IsActive]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_SmokingAllowed]  DEFAULT ((0)) FOR [SmokingAllowed]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_ExtraBedAllowed]  DEFAULT ((0)) FOR [ExtraBedAllowed]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_MaxExtraBeds]  DEFAULT ((0)) FOR [MaxExtraBeds]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_OccupancyStatus]  DEFAULT ('Vacant') FOR [OccupancyStatus]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_HousekeepingStatus]  DEFAULT ('Clean') FOR [HousekeepingStatus]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_MaintenanceStatus]  DEFAULT ('None') FOR [MaintenanceStatus]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_OperationalStatus]  DEFAULT ('Active') FOR [OperationalStatus]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_IsAvailableForBooking]  DEFAULT ((1)) FOR [IsAvailableForBooking]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_IsFeatured]  DEFAULT ((0)) FOR [IsFeatured]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[Rooms] ADD  CONSTRAINT [DF_Rooms_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[RoomStatusHistory] ADD  CONSTRAINT [DF_RoomStatusHistory_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[RoomStatusHistory] ADD  CONSTRAINT [DF_RoomStatusHistory_OverrideAllowed]  DEFAULT ((0)) FOR [OverrideAllowed]
GO
ALTER TABLE [dbo].[RoomStatusHistory] ADD  CONSTRAINT [DF_RoomStatusHistory_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[RoomTypeAmenities] ADD  CONSTRAINT [DF_RoomTypeAmenities_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[RoomTypeAmenities] ADD  CONSTRAINT [DF_RoomTypeAmenities_IsAvailable]  DEFAULT ((1)) FOR [IsAvailable]
GO
ALTER TABLE [dbo].[RoomTypeAmenities] ADD  CONSTRAINT [DF_RoomTypeAmenities_IsFree]  DEFAULT ((1)) FOR [IsFree]
GO
ALTER TABLE [dbo].[RoomTypeAmenities] ADD  CONSTRAINT [DF_RoomTypeAmenities_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[RoomTypeAmenities] ADD  CONSTRAINT [DF_RoomTypeAmenities_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[RoomTypeAmenities] ADD  CONSTRAINT [DF_RoomTypeAmenities_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[RoomTypeAmenities] ADD  CONSTRAINT [DF_RoomTypeAmenities_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_RoomTypeId]  DEFAULT (newsequentialid()) FOR [RoomTypeId]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_MaxAdults]  DEFAULT ((2)) FOR [MaxAdults]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_MaxChildren]  DEFAULT ((0)) FOR [MaxChildren]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_BasePrice]  DEFAULT ((0)) FOR [BasePrice]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_IsActive]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_BaseOccupancy]  DEFAULT ((1)) FOR [BaseOccupancy]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_MaxOccupancy]  DEFAULT ((1)) FOR [MaxOccupancy]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[RoomTypes] ADD  CONSTRAINT [DF_RoomTypes_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[RoomViewTypes] ADD  CONSTRAINT [DF_RoomViewTypes_DisplayOrder]  DEFAULT ((0)) FOR [DisplayOrder]
GO
ALTER TABLE [dbo].[RoomViewTypes] ADD  CONSTRAINT [DF_RoomViewTypes_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[RoomViewTypes] ADD  CONSTRAINT [DF_RoomViewTypes_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[RoomViewTypes] ADD  CONSTRAINT [DF_RoomViewTypes_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[TaxProfiles] ADD  CONSTRAINT [DF_TaxProfiles_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[Themes] ADD  CONSTRAINT [DF_Themes_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[Themes] ADD  CONSTRAINT [DF_Themes_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[Themes] ADD  CONSTRAINT [DF_Themes_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[ThemeVisualAssets] ADD  CONSTRAINT [DF_ThemeVisualAssets_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[TimeZones] ADD  CONSTRAINT [DF_TimeZones_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[TravelAgents] ADD  CONSTRAINT [DF_TravelAgents_Id]  DEFAULT (newsequentialid()) FOR [Id]
GO
ALTER TABLE [dbo].[TravelAgents] ADD  CONSTRAINT [DF_TravelAgents_Status]  DEFAULT ('Active') FOR [Status]
GO
ALTER TABLE [dbo].[TravelAgents] ADD  CONSTRAINT [DF_TravelAgents_CreatedOnUtc]  DEFAULT (sysutcdatetime()) FOR [CreatedOnUtc]
GO
ALTER TABLE [dbo].[TravelAgents] ADD  CONSTRAINT [DF_TravelAgents_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF_Users_UserId]  DEFAULT (newsequentialid()) FOR [UserId]
GO
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF_Users_IsActive]  DEFAULT ((1)) FOR [IsActive]
GO
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [DF_Users_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Amenities]  WITH CHECK ADD  CONSTRAINT [FK_Amenities_AmenityCategories] FOREIGN KEY([AmenityCategoryId])
REFERENCES [dbo].[AmenityCategories] ([Id])
GO
ALTER TABLE [dbo].[Amenities] CHECK CONSTRAINT [FK_Amenities_AmenityCategories]
GO
ALTER TABLE [dbo].[BookingRooms]  WITH CHECK ADD  CONSTRAINT [FK_BookingRooms_Bookings] FOREIGN KEY([BookingId])
REFERENCES [dbo].[Bookings] ([BookingId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[BookingRooms] CHECK CONSTRAINT [FK_BookingRooms_Bookings]
GO
ALTER TABLE [dbo].[BookingRooms]  WITH CHECK ADD  CONSTRAINT [FK_BookingRooms_Rooms] FOREIGN KEY([RoomId])
REFERENCES [dbo].[Rooms] ([RoomId])
GO
ALTER TABLE [dbo].[BookingRooms] CHECK CONSTRAINT [FK_BookingRooms_Rooms]
GO
ALTER TABLE [dbo].[Bookings]  WITH CHECK ADD  CONSTRAINT [FK_Bookings_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
GO
ALTER TABLE [dbo].[Bookings] CHECK CONSTRAINT [FK_Bookings_Hotels]
GO
ALTER TABLE [dbo].[Bookings]  WITH CHECK ADD  CONSTRAINT [FK_Bookings_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Bookings] CHECK CONSTRAINT [FK_Bookings_Users]
GO
ALTER TABLE [dbo].[Buildings]  WITH CHECK ADD  CONSTRAINT [FK_Buildings_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Buildings] CHECK CONSTRAINT [FK_Buildings_Hotels]
GO
ALTER TABLE [dbo].[CorporateCustomers]  WITH CHECK ADD  CONSTRAINT [FK_CorporateCustomers_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[CorporateCustomers] CHECK CONSTRAINT [FK_CorporateCustomers_Hotels]
GO
ALTER TABLE [dbo].[CorporateCustomers]  WITH CHECK ADD  CONSTRAINT [FK_CorporateCustomers_RatePlans] FOREIGN KEY([HotelId], [ContractRatePlanId])
REFERENCES [dbo].[RatePlans] ([HotelId], [Id])
GO
ALTER TABLE [dbo].[CorporateCustomers] CHECK CONSTRAINT [FK_CorporateCustomers_RatePlans]
GO
ALTER TABLE [dbo].[CurrentThemeSelections]  WITH CHECK ADD  CONSTRAINT [FK_CurrentThemeSelections_Themes] FOREIGN KEY([ThemeId])
REFERENCES [dbo].[Themes] ([Id])
GO
ALTER TABLE [dbo].[CurrentThemeSelections] CHECK CONSTRAINT [FK_CurrentThemeSelections_Themes]
GO
ALTER TABLE [dbo].[Floors]  WITH CHECK ADD  CONSTRAINT [FK_Floors_Buildings] FOREIGN KEY([HotelId], [BuildingId])
REFERENCES [dbo].[Buildings] ([HotelId], [Id])
GO
ALTER TABLE [dbo].[Floors] CHECK CONSTRAINT [FK_Floors_Buildings]
GO
ALTER TABLE [dbo].[Floors]  WITH CHECK ADD  CONSTRAINT [FK_Floors_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Floors] CHECK CONSTRAINT [FK_Floors_Hotels]
GO
ALTER TABLE [dbo].[HotelAddresses]  WITH CHECK ADD  CONSTRAINT [FK_HotelAddresses_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelAddresses] CHECK CONSTRAINT [FK_HotelAddresses_Hotels]
GO
ALTER TABLE [dbo].[HotelAmenities]  WITH CHECK ADD  CONSTRAINT [FK_HotelAmenities_Amenities] FOREIGN KEY([AmenityId])
REFERENCES [dbo].[Amenities] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelAmenities] CHECK CONSTRAINT [FK_HotelAmenities_Amenities]
GO
ALTER TABLE [dbo].[HotelAmenities]  WITH CHECK ADD  CONSTRAINT [FK_HotelAmenities_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelAmenities] CHECK CONSTRAINT [FK_HotelAmenities_Hotels]
GO
ALTER TABLE [dbo].[HotelBillingSettings]  WITH CHECK ADD  CONSTRAINT [FK_HotelBillingSettings_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelBillingSettings] CHECK CONSTRAINT [FK_HotelBillingSettings_Hotels]
GO
ALTER TABLE [dbo].[HotelBillingSettings]  WITH CHECK ADD  CONSTRAINT [FK_HotelBillingSettings_PaymentMethods] FOREIGN KEY([DefaultPaymentMethodId])
REFERENCES [dbo].[PaymentMethods] ([Id])
GO
ALTER TABLE [dbo].[HotelBillingSettings] CHECK CONSTRAINT [FK_HotelBillingSettings_PaymentMethods]
GO
ALTER TABLE [dbo].[HotelBillingSettings]  WITH CHECK ADD  CONSTRAINT [FK_HotelBillingSettings_TaxProfiles] FOREIGN KEY([DefaultTaxProfileId])
REFERENCES [dbo].[TaxProfiles] ([Id])
GO
ALTER TABLE [dbo].[HotelBillingSettings] CHECK CONSTRAINT [FK_HotelBillingSettings_TaxProfiles]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings]  WITH CHECK ADD  CONSTRAINT [FK_HotelBookingPolicySettings_DefaultCancellation] FOREIGN KEY([DefaultCancellationPolicyId])
REFERENCES [dbo].[CancellationPolicies] ([Id])
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] CHECK CONSTRAINT [FK_HotelBookingPolicySettings_DefaultCancellation]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings]  WITH CHECK ADD  CONSTRAINT [FK_HotelBookingPolicySettings_DefaultNoShow] FOREIGN KEY([DefaultNoShowPolicyId])
REFERENCES [dbo].[CancellationPolicies] ([Id])
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] CHECK CONSTRAINT [FK_HotelBookingPolicySettings_DefaultNoShow]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings]  WITH CHECK ADD  CONSTRAINT [FK_HotelBookingPolicySettings_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] CHECK CONSTRAINT [FK_HotelBookingPolicySettings_Hotels]
GO
ALTER TABLE [dbo].[HotelContacts]  WITH CHECK ADD  CONSTRAINT [FK_HotelContacts_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelContacts] CHECK CONSTRAINT [FK_HotelContacts_Hotels]
GO
ALTER TABLE [dbo].[HotelDepartments]  WITH CHECK ADD  CONSTRAINT [FK_HotelDepartments_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelDepartments] CHECK CONSTRAINT [FK_HotelDepartments_Hotels]
GO
ALTER TABLE [dbo].[HotelIntegrationSettings]  WITH CHECK ADD  CONSTRAINT [FK_HotelIntegrationSettings_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelIntegrationSettings] CHECK CONSTRAINT [FK_HotelIntegrationSettings_Hotels]
GO
ALTER TABLE [dbo].[HotelMediaAssets]  WITH CHECK ADD  CONSTRAINT [FK_HotelMediaAssets_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelMediaAssets] CHECK CONSTRAINT [FK_HotelMediaAssets_Hotels]
GO
ALTER TABLE [dbo].[HotelNotificationSettings]  WITH CHECK ADD  CONSTRAINT [FK_HotelNotificationSettings_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelNotificationSettings] CHECK CONSTRAINT [FK_HotelNotificationSettings_Hotels]
GO
ALTER TABLE [dbo].[HotelNumberSequences]  WITH CHECK ADD  CONSTRAINT [FK_HotelNumberSequences_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelNumberSequences] CHECK CONSTRAINT [FK_HotelNumberSequences_Hotels]
GO
ALTER TABLE [dbo].[HotelOperationalSettings]  WITH CHECK ADD  CONSTRAINT [FK_HotelOperationalSettings_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelOperationalSettings] CHECK CONSTRAINT [FK_HotelOperationalSettings_Hotels]
GO
ALTER TABLE [dbo].[Hotels]  WITH CHECK ADD  CONSTRAINT [FK_Hotels_Currencies] FOREIGN KEY([DefaultCurrencyCode])
REFERENCES [dbo].[Currencies] ([CurrencyCode])
GO
ALTER TABLE [dbo].[Hotels] CHECK CONSTRAINT [FK_Hotels_Currencies]
GO
ALTER TABLE [dbo].[Hotels]  WITH CHECK ADD  CONSTRAINT [FK_Hotels_PropertyTypes] FOREIGN KEY([PropertyTypeId])
REFERENCES [dbo].[PropertyTypes] ([Id])
GO
ALTER TABLE [dbo].[Hotels] CHECK CONSTRAINT [FK_Hotels_PropertyTypes]
GO
ALTER TABLE [dbo].[Hotels]  WITH CHECK ADD  CONSTRAINT [FK_Hotels_TimeZones] FOREIGN KEY([TimeZoneId])
REFERENCES [dbo].[TimeZones] ([Id])
GO
ALTER TABLE [dbo].[Hotels] CHECK CONSTRAINT [FK_Hotels_TimeZones]
GO
ALTER TABLE [dbo].[Hotels]  WITH CHECK ADD  CONSTRAINT [FK_Hotels_Users_Owner] FOREIGN KEY([OwnerId])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Hotels] CHECK CONSTRAINT [FK_Hotels_Users_Owner]
GO
ALTER TABLE [dbo].[HotelStaffAssignments]  WITH CHECK ADD  CONSTRAINT [FK_HotelStaffAssignments_Departments] FOREIGN KEY([DepartmentId])
REFERENCES [dbo].[HotelDepartments] ([Id])
GO
ALTER TABLE [dbo].[HotelStaffAssignments] CHECK CONSTRAINT [FK_HotelStaffAssignments_Departments]
GO
ALTER TABLE [dbo].[HotelStaffAssignments]  WITH CHECK ADD  CONSTRAINT [FK_HotelStaffAssignments_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelStaffAssignments] CHECK CONSTRAINT [FK_HotelStaffAssignments_Hotels]
GO
ALTER TABLE [dbo].[HotelStaffAssignments]  WITH CHECK ADD  CONSTRAINT [FK_HotelStaffAssignments_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[HotelStaffAssignments] CHECK CONSTRAINT [FK_HotelStaffAssignments_Users]
GO
ALTER TABLE [dbo].[HotelTaxRegistrations]  WITH CHECK ADD  CONSTRAINT [FK_HotelTaxRegistrations_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[HotelTaxRegistrations] CHECK CONSTRAINT [FK_HotelTaxRegistrations_Hotels]
GO
ALTER TABLE [dbo].[NotificationTemplates]  WITH CHECK ADD  CONSTRAINT [FK_NotificationTemplates_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[NotificationTemplates] CHECK CONSTRAINT [FK_NotificationTemplates_Hotels]
GO
ALTER TABLE [dbo].[Payments]  WITH CHECK ADD  CONSTRAINT [FK_Payments_Bookings] FOREIGN KEY([BookingId])
REFERENCES [dbo].[Bookings] ([BookingId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Payments] CHECK CONSTRAINT [FK_Payments_Bookings]
GO
ALTER TABLE [dbo].[PromoCodeRatePlans]  WITH CHECK ADD  CONSTRAINT [FK_PromoCodeRatePlans_PromoCodes] FOREIGN KEY([HotelId], [PromoCodeId])
REFERENCES [dbo].[PromoCodes] ([HotelId], [Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[PromoCodeRatePlans] CHECK CONSTRAINT [FK_PromoCodeRatePlans_PromoCodes]
GO
ALTER TABLE [dbo].[PromoCodeRatePlans]  WITH CHECK ADD  CONSTRAINT [FK_PromoCodeRatePlans_RatePlans] FOREIGN KEY([HotelId], [RatePlanId])
REFERENCES [dbo].[RatePlans] ([HotelId], [Id])
GO
ALTER TABLE [dbo].[PromoCodeRatePlans] CHECK CONSTRAINT [FK_PromoCodeRatePlans_RatePlans]
GO
ALTER TABLE [dbo].[PromoCodeRoomTypes]  WITH CHECK ADD  CONSTRAINT [FK_PromoCodeRoomTypes_PromoCodes] FOREIGN KEY([HotelId], [PromoCodeId])
REFERENCES [dbo].[PromoCodes] ([HotelId], [Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[PromoCodeRoomTypes] CHECK CONSTRAINT [FK_PromoCodeRoomTypes_PromoCodes]
GO
ALTER TABLE [dbo].[PromoCodeRoomTypes]  WITH CHECK ADD  CONSTRAINT [FK_PromoCodeRoomTypes_RoomTypes] FOREIGN KEY([HotelId], [RoomTypeId])
REFERENCES [dbo].[RoomTypes] ([HotelId], [RoomTypeId])
GO
ALTER TABLE [dbo].[PromoCodeRoomTypes] CHECK CONSTRAINT [FK_PromoCodeRoomTypes_RoomTypes]
GO
ALTER TABLE [dbo].[PromoCodes]  WITH CHECK ADD  CONSTRAINT [FK_PromoCodes_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[PromoCodes] CHECK CONSTRAINT [FK_PromoCodes_Hotels]
GO
ALTER TABLE [dbo].[RatePlans]  WITH CHECK ADD  CONSTRAINT [FK_RatePlans_CancellationPolicies] FOREIGN KEY([CancellationPolicyId])
REFERENCES [dbo].[CancellationPolicies] ([Id])
GO
ALTER TABLE [dbo].[RatePlans] CHECK CONSTRAINT [FK_RatePlans_CancellationPolicies]
GO
ALTER TABLE [dbo].[RatePlans]  WITH CHECK ADD  CONSTRAINT [FK_RatePlans_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RatePlans] CHECK CONSTRAINT [FK_RatePlans_Hotels]
GO
ALTER TABLE [dbo].[RatePlans]  WITH CHECK ADD  CONSTRAINT [FK_RatePlans_MealPlans] FOREIGN KEY([MealPlanId])
REFERENCES [dbo].[MealPlans] ([Id])
GO
ALTER TABLE [dbo].[RatePlans] CHECK CONSTRAINT [FK_RatePlans_MealPlans]
GO
ALTER TABLE [dbo].[RatePlans]  WITH CHECK ADD  CONSTRAINT [FK_RatePlans_NoShowPolicies] FOREIGN KEY([NoShowPolicyId])
REFERENCES [dbo].[CancellationPolicies] ([Id])
GO
ALTER TABLE [dbo].[RatePlans] CHECK CONSTRAINT [FK_RatePlans_NoShowPolicies]
GO
ALTER TABLE [dbo].[RefreshTokens]  WITH CHECK ADD  CONSTRAINT [FK_RefreshTokens_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([UserId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RefreshTokens] CHECK CONSTRAINT [FK_RefreshTokens_Users]
GO
ALTER TABLE [dbo].[Reviews]  WITH CHECK ADD  CONSTRAINT [FK_Reviews_Bookings] FOREIGN KEY([BookingId])
REFERENCES [dbo].[Bookings] ([BookingId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Reviews] CHECK CONSTRAINT [FK_Reviews_Bookings]
GO
ALTER TABLE [dbo].[Reviews]  WITH CHECK ADD  CONSTRAINT [FK_Reviews_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
GO
ALTER TABLE [dbo].[Reviews] CHECK CONSTRAINT [FK_Reviews_Hotels]
GO
ALTER TABLE [dbo].[Reviews]  WITH CHECK ADD  CONSTRAINT [FK_Reviews_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([UserId])
GO
ALTER TABLE [dbo].[Reviews] CHECK CONSTRAINT [FK_Reviews_Users]
GO
ALTER TABLE [dbo].[RoomAmenities]  WITH CHECK ADD  CONSTRAINT [FK_RoomAmenities_Amenities] FOREIGN KEY([AmenityId])
REFERENCES [dbo].[Amenities] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomAmenities] CHECK CONSTRAINT [FK_RoomAmenities_Amenities]
GO
ALTER TABLE [dbo].[RoomAmenities]  WITH CHECK ADD  CONSTRAINT [FK_RoomAmenities_Rooms] FOREIGN KEY([RoomId])
REFERENCES [dbo].[Rooms] ([RoomId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomAmenities] CHECK CONSTRAINT [FK_RoomAmenities_Rooms]
GO
ALTER TABLE [dbo].[RoomAvailability]  WITH CHECK ADD  CONSTRAINT [FK_RoomAvailability_Rooms] FOREIGN KEY([RoomId])
REFERENCES [dbo].[Rooms] ([RoomId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomAvailability] CHECK CONSTRAINT [FK_RoomAvailability_Rooms]
GO
ALTER TABLE [dbo].[RoomImportBatches]  WITH CHECK ADD  CONSTRAINT [FK_RoomImportBatches_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomImportBatches] CHECK CONSTRAINT [FK_RoomImportBatches_Hotels]
GO
ALTER TABLE [dbo].[RoomImportRows]  WITH CHECK ADD  CONSTRAINT [FK_RoomImportRows_Batches] FOREIGN KEY([BatchId])
REFERENCES [dbo].[RoomImportBatches] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomImportRows] CHECK CONSTRAINT [FK_RoomImportRows_Batches]
GO
ALTER TABLE [dbo].[RoomInventories]  WITH CHECK ADD  CONSTRAINT [FK_RoomInventories_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomInventories] CHECK CONSTRAINT [FK_RoomInventories_Hotels]
GO
ALTER TABLE [dbo].[RoomInventories]  WITH CHECK ADD  CONSTRAINT [FK_RoomInventories_RoomTypes] FOREIGN KEY([HotelId], [RoomTypeId])
REFERENCES [dbo].[RoomTypes] ([HotelId], [RoomTypeId])
GO
ALTER TABLE [dbo].[RoomInventories] CHECK CONSTRAINT [FK_RoomInventories_RoomTypes]
GO
ALTER TABLE [dbo].[RoomMediaAssets]  WITH CHECK ADD  CONSTRAINT [FK_RoomMediaAssets_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
GO
ALTER TABLE [dbo].[RoomMediaAssets] CHECK CONSTRAINT [FK_RoomMediaAssets_Hotels]
GO
ALTER TABLE [dbo].[RoomMediaAssets]  WITH CHECK ADD  CONSTRAINT [FK_RoomMediaAssets_Rooms] FOREIGN KEY([RoomId])
REFERENCES [dbo].[Rooms] ([RoomId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomMediaAssets] CHECK CONSTRAINT [FK_RoomMediaAssets_Rooms]
GO
ALTER TABLE [dbo].[RoomRateCalendars]  WITH CHECK ADD  CONSTRAINT [FK_RoomRateCalendars_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomRateCalendars] CHECK CONSTRAINT [FK_RoomRateCalendars_Hotels]
GO
ALTER TABLE [dbo].[RoomRateCalendars]  WITH CHECK ADD  CONSTRAINT [FK_RoomRateCalendars_RatePlans] FOREIGN KEY([HotelId], [RatePlanId])
REFERENCES [dbo].[RatePlans] ([HotelId], [Id])
GO
ALTER TABLE [dbo].[RoomRateCalendars] CHECK CONSTRAINT [FK_RoomRateCalendars_RatePlans]
GO
ALTER TABLE [dbo].[RoomRateCalendars]  WITH CHECK ADD  CONSTRAINT [FK_RoomRateCalendars_RoomTypes] FOREIGN KEY([HotelId], [RoomTypeId])
REFERENCES [dbo].[RoomTypes] ([HotelId], [RoomTypeId])
GO
ALTER TABLE [dbo].[RoomRateCalendars] CHECK CONSTRAINT [FK_RoomRateCalendars_RoomTypes]
GO
ALTER TABLE [dbo].[RoomRateCalendars]  WITH CHECK ADD  CONSTRAINT [FK_RoomRateCalendars_TaxProfiles] FOREIGN KEY([TaxProfileId])
REFERENCES [dbo].[TaxProfiles] ([Id])
GO
ALTER TABLE [dbo].[RoomRateCalendars] CHECK CONSTRAINT [FK_RoomRateCalendars_TaxProfiles]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [FK_Rooms_BedTypes] FOREIGN KEY([BedTypeId])
REFERENCES [dbo].[BedTypes] ([Id])
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [FK_Rooms_BedTypes]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [FK_Rooms_Buildings] FOREIGN KEY([HotelId], [BuildingId])
REFERENCES [dbo].[Buildings] ([HotelId], [Id])
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [FK_Rooms_Buildings]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [FK_Rooms_Floors] FOREIGN KEY([HotelId], [BuildingId], [FloorId])
REFERENCES [dbo].[Floors] ([HotelId], [BuildingId], [Id])
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [FK_Rooms_Floors]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [FK_Rooms_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [FK_Rooms_Hotels]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [FK_Rooms_RoomTypes] FOREIGN KEY([RoomTypeId])
REFERENCES [dbo].[RoomTypes] ([RoomTypeId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [FK_Rooms_RoomTypes]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [FK_Rooms_RoomViewTypes] FOREIGN KEY([RoomViewTypeId])
REFERENCES [dbo].[RoomViewTypes] ([Id])
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [FK_Rooms_RoomViewTypes]
GO
ALTER TABLE [dbo].[RoomStatusHistory]  WITH CHECK ADD  CONSTRAINT [FK_RoomStatusHistory_Rooms] FOREIGN KEY([RoomId])
REFERENCES [dbo].[Rooms] ([RoomId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomStatusHistory] CHECK CONSTRAINT [FK_RoomStatusHistory_Rooms]
GO
ALTER TABLE [dbo].[RoomTypeAmenities]  WITH CHECK ADD  CONSTRAINT [FK_RoomTypeAmenities_Amenities] FOREIGN KEY([AmenityId])
REFERENCES [dbo].[Amenities] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomTypeAmenities] CHECK CONSTRAINT [FK_RoomTypeAmenities_Amenities]
GO
ALTER TABLE [dbo].[RoomTypeAmenities]  WITH CHECK ADD  CONSTRAINT [FK_RoomTypeAmenities_RoomTypes] FOREIGN KEY([RoomTypeId])
REFERENCES [dbo].[RoomTypes] ([RoomTypeId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomTypeAmenities] CHECK CONSTRAINT [FK_RoomTypeAmenities_RoomTypes]
GO
ALTER TABLE [dbo].[RoomTypes]  WITH CHECK ADD  CONSTRAINT [FK_RoomTypes_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[RoomTypes] CHECK CONSTRAINT [FK_RoomTypes_Hotels]
GO
ALTER TABLE [dbo].[ThemeSettings]  WITH CHECK ADD  CONSTRAINT [FK_ThemeSettings_Themes] FOREIGN KEY([ThemeId])
REFERENCES [dbo].[Themes] ([Id])
GO
ALTER TABLE [dbo].[ThemeSettings] CHECK CONSTRAINT [FK_ThemeSettings_Themes]
GO
ALTER TABLE [dbo].[ThemeVisualAssets]  WITH CHECK ADD  CONSTRAINT [FK_ThemeVisualAssets_Themes] FOREIGN KEY([ThemeId])
REFERENCES [dbo].[Themes] ([Id])
GO
ALTER TABLE [dbo].[ThemeVisualAssets] CHECK CONSTRAINT [FK_ThemeVisualAssets_Themes]
GO
ALTER TABLE [dbo].[TravelAgents]  WITH CHECK ADD  CONSTRAINT [FK_TravelAgents_Hotels] FOREIGN KEY([HotelId])
REFERENCES [dbo].[Hotels] ([HotelId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[TravelAgents] CHECK CONSTRAINT [FK_TravelAgents_Hotels]
GO
ALTER TABLE [dbo].[UserRoles]  WITH CHECK ADD  CONSTRAINT [FK_UserRoles_Roles] FOREIGN KEY([RoleId])
REFERENCES [dbo].[Roles] ([RoleId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[UserRoles] CHECK CONSTRAINT [FK_UserRoles_Roles]
GO
ALTER TABLE [dbo].[UserRoles]  WITH CHECK ADD  CONSTRAINT [FK_UserRoles_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([UserId])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[UserRoles] CHECK CONSTRAINT [FK_UserRoles_Users]
GO
ALTER TABLE [dbo].[Amenities]  WITH CHECK ADD  CONSTRAINT [CK_Amenities_DefaultCharge] CHECK  (([DefaultChargeAmount] IS NULL OR [DefaultChargeAmount]>=(0)))
GO
ALTER TABLE [dbo].[Amenities] CHECK CONSTRAINT [CK_Amenities_DefaultCharge]
GO
ALTER TABLE [dbo].[Amenities]  WITH CHECK ADD  CONSTRAINT [CK_Amenities_Level] CHECK  (([AmenityLevel]='Both' OR [AmenityLevel]='Room' OR [AmenityLevel]='RoomType' OR [AmenityLevel]='Hotel'))
GO
ALTER TABLE [dbo].[Amenities] CHECK CONSTRAINT [CK_Amenities_Level]
GO
ALTER TABLE [dbo].[Amenities]  WITH CHECK ADD  CONSTRAINT [CK_Amenities_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[Amenities] CHECK CONSTRAINT [CK_Amenities_Status]
GO
ALTER TABLE [dbo].[AmenityCategories]  WITH CHECK ADD  CONSTRAINT [CK_AmenityCategories_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[AmenityCategories] CHECK CONSTRAINT [CK_AmenityCategories_Status]
GO
ALTER TABLE [dbo].[BedTypes]  WITH CHECK ADD  CONSTRAINT [CK_BedTypes_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[BedTypes] CHECK CONSTRAINT [CK_BedTypes_Status]
GO
ALTER TABLE [dbo].[BookingRooms]  WITH CHECK ADD  CONSTRAINT [CK_BookingRooms_Price] CHECK  (([PricePerNight]>=(0)))
GO
ALTER TABLE [dbo].[BookingRooms] CHECK CONSTRAINT [CK_BookingRooms_Price]
GO
ALTER TABLE [dbo].[Bookings]  WITH CHECK ADD  CONSTRAINT [CK_Bookings_Amounts] CHECK  (([BaseAmount]>=(0) AND [GstAmount]>=(0) AND [TotalAmount]>=(0)))
GO
ALTER TABLE [dbo].[Bookings] CHECK CONSTRAINT [CK_Bookings_Amounts]
GO
ALTER TABLE [dbo].[Bookings]  WITH CHECK ADD  CONSTRAINT [CK_Bookings_Dates] CHECK  (([CheckOutDate]>[CheckInDate]))
GO
ALTER TABLE [dbo].[Bookings] CHECK CONSTRAINT [CK_Bookings_Dates]
GO
ALTER TABLE [dbo].[Bookings]  WITH CHECK ADD  CONSTRAINT [CK_Bookings_BookingStatus] CHECK  (([BookingStatus]='Expired' OR [BookingStatus]='Failed' OR [BookingStatus]='NoShow' OR [BookingStatus]='CheckedOut' OR [BookingStatus]='CheckedIn' OR [BookingStatus]='Cancelled' OR [BookingStatus]='Confirmed' OR [BookingStatus]='Hold' OR [BookingStatus]='PendingPayment' OR [BookingStatus]='Draft'))
GO
ALTER TABLE [dbo].[Bookings] CHECK CONSTRAINT [CK_Bookings_BookingStatus]
GO
ALTER TABLE [dbo].[BookingSources]  WITH CHECK ADD  CONSTRAINT [CK_BookingSources_SourceType] CHECK  (([SourceType]='Internal' OR [SourceType]='Corporate' OR [SourceType]='Agent' OR [SourceType]='OTA' OR [SourceType]='Direct'))
GO
ALTER TABLE [dbo].[BookingSources] CHECK CONSTRAINT [CK_BookingSources_SourceType]
GO
ALTER TABLE [dbo].[BookingSources]  WITH CHECK ADD  CONSTRAINT [CK_BookingSources_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[BookingSources] CHECK CONSTRAINT [CK_BookingSources_Status]
GO
ALTER TABLE [dbo].[Buildings]  WITH CHECK ADD  CONSTRAINT [CK_Buildings_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[Buildings] CHECK CONSTRAINT [CK_Buildings_Status]
GO
ALTER TABLE [dbo].[CancellationPolicies]  WITH CHECK ADD  CONSTRAINT [CK_CancellationPolicies_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[CancellationPolicies] CHECK CONSTRAINT [CK_CancellationPolicies_Status]
GO
ALTER TABLE [dbo].[CancellationPolicies]  WITH CHECK ADD  CONSTRAINT [CK_CancellationPolicies_Values] CHECK  (([FreeCancellationBeforeHours]>=(0) AND [CancellationChargeValue]>=(0) AND [NoShowChargeValue]>=(0)))
GO
ALTER TABLE [dbo].[CancellationPolicies] CHECK CONSTRAINT [CK_CancellationPolicies_Values]
GO
ALTER TABLE [dbo].[CorporateCustomers]  WITH CHECK ADD  CONSTRAINT [CK_CorporateCustomers_CreditLimit] CHECK  (([CreditLimit] IS NULL OR [CreditLimit]>=(0)))
GO
ALTER TABLE [dbo].[CorporateCustomers] CHECK CONSTRAINT [CK_CorporateCustomers_CreditLimit]
GO
ALTER TABLE [dbo].[CorporateCustomers]  WITH CHECK ADD  CONSTRAINT [CK_CorporateCustomers_Status] CHECK  (([Status]='Blocked' OR [Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[CorporateCustomers] CHECK CONSTRAINT [CK_CorporateCustomers_Status]
GO
ALTER TABLE [dbo].[Currencies]  WITH CHECK ADD  CONSTRAINT [CK_Currencies_DecimalPlaces] CHECK  (([DecimalPlaces]>=(0) AND [DecimalPlaces]<=(4)))
GO
ALTER TABLE [dbo].[Currencies] CHECK CONSTRAINT [CK_Currencies_DecimalPlaces]
GO
ALTER TABLE [dbo].[Currencies]  WITH CHECK ADD  CONSTRAINT [CK_Currencies_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[Currencies] CHECK CONSTRAINT [CK_Currencies_Status]
GO
ALTER TABLE [dbo].[CustomerTypes]  WITH CHECK ADD  CONSTRAINT [CK_CustomerTypes_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[CustomerTypes] CHECK CONSTRAINT [CK_CustomerTypes_Status]
GO
ALTER TABLE [dbo].[DocumentTypes]  WITH CHECK ADD  CONSTRAINT [CK_DocumentTypes_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[DocumentTypes] CHECK CONSTRAINT [CK_DocumentTypes_Status]
GO
ALTER TABLE [dbo].[Floors]  WITH CHECK ADD  CONSTRAINT [CK_Floors_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[Floors] CHECK CONSTRAINT [CK_Floors_Status]
GO
ALTER TABLE [dbo].[GuestCategories]  WITH CHECK ADD  CONSTRAINT [CK_GuestCategories_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[GuestCategories] CHECK CONSTRAINT [CK_GuestCategories_Status]
GO
ALTER TABLE [dbo].[GuestTypes]  WITH CHECK ADD  CONSTRAINT [CK_GuestTypes_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[GuestTypes] CHECK CONSTRAINT [CK_GuestTypes_Status]
GO
ALTER TABLE [dbo].[HotelAddresses]  WITH CHECK ADD  CONSTRAINT [CK_HotelAddresses_AddressType] CHECK  (([AddressType]='Mailing' OR [AddressType]='Corporate' OR [AddressType]='Billing' OR [AddressType]='Physical'))
GO
ALTER TABLE [dbo].[HotelAddresses] CHECK CONSTRAINT [CK_HotelAddresses_AddressType]
GO
ALTER TABLE [dbo].[HotelAddresses]  WITH CHECK ADD  CONSTRAINT [CK_HotelAddresses_Latitude] CHECK  (([Latitude] IS NULL OR [Latitude]>=(-90) AND [Latitude]<=(90)))
GO
ALTER TABLE [dbo].[HotelAddresses] CHECK CONSTRAINT [CK_HotelAddresses_Latitude]
GO
ALTER TABLE [dbo].[HotelAddresses]  WITH CHECK ADD  CONSTRAINT [CK_HotelAddresses_Longitude] CHECK  (([Longitude] IS NULL OR [Longitude]>=(-180) AND [Longitude]<=(180)))
GO
ALTER TABLE [dbo].[HotelAddresses] CHECK CONSTRAINT [CK_HotelAddresses_Longitude]
GO
ALTER TABLE [dbo].[HotelAddresses]  WITH CHECK ADD  CONSTRAINT [CK_HotelAddresses_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelAddresses] CHECK CONSTRAINT [CK_HotelAddresses_Status]
GO
ALTER TABLE [dbo].[HotelAmenities]  WITH CHECK ADD  CONSTRAINT [CK_HotelAmenities_ChargeAmount] CHECK  (([ChargeAmount] IS NULL OR [ChargeAmount]>=(0)))
GO
ALTER TABLE [dbo].[HotelAmenities] CHECK CONSTRAINT [CK_HotelAmenities_ChargeAmount]
GO
ALTER TABLE [dbo].[HotelAmenities]  WITH CHECK ADD  CONSTRAINT [CK_HotelAmenities_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelAmenities] CHECK CONSTRAINT [CK_HotelAmenities_Status]
GO
ALTER TABLE [dbo].[HotelBillingSettings]  WITH CHECK ADD  CONSTRAINT [CK_HotelBillingSettings_AdvancePercentage] CHECK  (([DefaultAdvancePercentage] IS NULL OR [DefaultAdvancePercentage]>=(0) AND [DefaultAdvancePercentage]<=(100)))
GO
ALTER TABLE [dbo].[HotelBillingSettings] CHECK CONSTRAINT [CK_HotelBillingSettings_AdvancePercentage]
GO
ALTER TABLE [dbo].[HotelBillingSettings]  WITH CHECK ADD  CONSTRAINT [CK_HotelBillingSettings_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelBillingSettings] CHECK CONSTRAINT [CK_HotelBillingSettings_Status]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings]  WITH CHECK ADD  CONSTRAINT [CK_HotelBookingPolicySettings_Age] CHECK  (([MinimumGuestAge]>=(0) AND ([ChildAgeLimit] IS NULL OR [ChildAgeLimit]>=(0))))
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] CHECK CONSTRAINT [CK_HotelBookingPolicySettings_Age]
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings]  WITH CHECK ADD  CONSTRAINT [CK_HotelBookingPolicySettings_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelBookingPolicySettings] CHECK CONSTRAINT [CK_HotelBookingPolicySettings_Status]
GO
ALTER TABLE [dbo].[HotelContacts]  WITH CHECK ADD  CONSTRAINT [CK_HotelContacts_ContactType] CHECK  (([ContactType]='ManagerMobile' OR [ContactType]='Website' OR [ContactType]='SupportEmail' OR [ContactType]='ReservationEmail' OR [ContactType]='PrimaryEmail' OR [ContactType]='WhatsApp' OR [ContactType]='AlternatePhone' OR [ContactType]='PrimaryPhone'))
GO
ALTER TABLE [dbo].[HotelContacts] CHECK CONSTRAINT [CK_HotelContacts_ContactType]
GO
ALTER TABLE [dbo].[HotelContacts]  WITH CHECK ADD  CONSTRAINT [CK_HotelContacts_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelContacts] CHECK CONSTRAINT [CK_HotelContacts_Status]
GO
ALTER TABLE [dbo].[HotelDepartments]  WITH CHECK ADD  CONSTRAINT [CK_HotelDepartments_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelDepartments] CHECK CONSTRAINT [CK_HotelDepartments_Status]
GO
ALTER TABLE [dbo].[HotelIntegrationSettings]  WITH CHECK ADD  CONSTRAINT [CK_HotelIntegrationSettings_Environment] CHECK  (([Environment]='Production' OR [Environment]='Sandbox'))
GO
ALTER TABLE [dbo].[HotelIntegrationSettings] CHECK CONSTRAINT [CK_HotelIntegrationSettings_Environment]
GO
ALTER TABLE [dbo].[HotelIntegrationSettings]  WITH CHECK ADD  CONSTRAINT [CK_HotelIntegrationSettings_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelIntegrationSettings] CHECK CONSTRAINT [CK_HotelIntegrationSettings_Status]
GO
ALTER TABLE [dbo].[HotelMediaAssets]  WITH CHECK ADD  CONSTRAINT [CK_HotelMediaAssets_FileSize] CHECK  (([FileSizeInBytes] IS NULL OR [FileSizeInBytes]>=(0)))
GO
ALTER TABLE [dbo].[HotelMediaAssets] CHECK CONSTRAINT [CK_HotelMediaAssets_FileSize]
GO
ALTER TABLE [dbo].[HotelMediaAssets]  WITH CHECK ADD  CONSTRAINT [CK_HotelMediaAssets_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelMediaAssets] CHECK CONSTRAINT [CK_HotelMediaAssets_Status]
GO
ALTER TABLE [dbo].[HotelNotificationSettings]  WITH CHECK ADD  CONSTRAINT [CK_HotelNotificationSettings_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelNotificationSettings] CHECK CONSTRAINT [CK_HotelNotificationSettings_Status]
GO
ALTER TABLE [dbo].[HotelNumberSequences]  WITH CHECK ADD  CONSTRAINT [CK_HotelNumberSequences_Numbers] CHECK  (([StartingNumber]>=(0) AND [CurrentNumber]>=(0) AND ([NumberLength]>=(1) AND [NumberLength]<=(20))))
GO
ALTER TABLE [dbo].[HotelNumberSequences] CHECK CONSTRAINT [CK_HotelNumberSequences_Numbers]
GO
ALTER TABLE [dbo].[HotelNumberSequences]  WITH CHECK ADD  CONSTRAINT [CK_HotelNumberSequences_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelNumberSequences] CHECK CONSTRAINT [CK_HotelNumberSequences_Status]
GO
ALTER TABLE [dbo].[HotelOperationalSettings]  WITH CHECK ADD  CONSTRAINT [CK_HotelOperationalSettings_Nights] CHECK  (([MinimumBookingNights]>=(1) AND ([MaximumBookingNights] IS NULL OR [MaximumBookingNights]>=[MinimumBookingNights])))
GO
ALTER TABLE [dbo].[HotelOperationalSettings] CHECK CONSTRAINT [CK_HotelOperationalSettings_Nights]
GO
ALTER TABLE [dbo].[HotelOperationalSettings]  WITH CHECK ADD  CONSTRAINT [CK_HotelOperationalSettings_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelOperationalSettings] CHECK CONSTRAINT [CK_HotelOperationalSettings_Status]
GO
ALTER TABLE [dbo].[Hotels]  WITH CHECK ADD  CONSTRAINT [CK_Hotels_StarRating] CHECK  (([StarRating] IS NULL OR [StarRating]>=(1) AND [StarRating]<=(5)))
GO
ALTER TABLE [dbo].[Hotels] CHECK CONSTRAINT [CK_Hotels_StarRating]
GO
ALTER TABLE [dbo].[Hotels]  WITH CHECK ADD  CONSTRAINT [CK_Hotels_Status] CHECK  (([Status]='Suspended' OR [Status]='Inactive' OR [Status]='Active' OR [Status]='Draft'))
GO
ALTER TABLE [dbo].[Hotels] CHECK CONSTRAINT [CK_Hotels_Status]
GO
ALTER TABLE [dbo].[HotelStaffAssignments]  WITH CHECK ADD  CONSTRAINT [CK_HotelStaffAssignments_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelStaffAssignments] CHECK CONSTRAINT [CK_HotelStaffAssignments_Status]
GO
ALTER TABLE [dbo].[HotelTaxRegistrations]  WITH CHECK ADD  CONSTRAINT [CK_HotelTaxRegistrations_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[HotelTaxRegistrations] CHECK CONSTRAINT [CK_HotelTaxRegistrations_Status]
GO
ALTER TABLE [dbo].[MealPlans]  WITH CHECK ADD  CONSTRAINT [CK_MealPlans_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[MealPlans] CHECK CONSTRAINT [CK_MealPlans_Status]
GO
ALTER TABLE [dbo].[NotificationTemplates]  WITH CHECK ADD  CONSTRAINT [CK_NotificationTemplates_Channel] CHECK  (([Channel]='Push' OR [Channel]='WhatsApp' OR [Channel]='Sms' OR [Channel]='Email'))
GO
ALTER TABLE [dbo].[NotificationTemplates] CHECK CONSTRAINT [CK_NotificationTemplates_Channel]
GO
ALTER TABLE [dbo].[NotificationTemplates]  WITH CHECK ADD  CONSTRAINT [CK_NotificationTemplates_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[NotificationTemplates] CHECK CONSTRAINT [CK_NotificationTemplates_Status]
GO
ALTER TABLE [dbo].[PaymentMethods]  WITH CHECK ADD  CONSTRAINT [CK_PaymentMethods_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[PaymentMethods] CHECK CONSTRAINT [CK_PaymentMethods_Status]
GO
ALTER TABLE [dbo].[Payments]  WITH CHECK ADD  CONSTRAINT [CK_Payments_Amount] CHECK  (([Amount]>=(0)))
GO
ALTER TABLE [dbo].[Payments] CHECK CONSTRAINT [CK_Payments_Amount]
GO
ALTER TABLE [dbo].[Payments]  WITH CHECK ADD  CONSTRAINT [CK_Payments_Status] CHECK  (([Status]='Refunded' OR [Status]='Failed' OR [Status]='Success' OR [Status]='Pending'))
GO
ALTER TABLE [dbo].[Payments] CHECK CONSTRAINT [CK_Payments_Status]
GO
ALTER TABLE [dbo].[PromoCodes]  WITH CHECK ADD  CONSTRAINT [CK_PromoCodes_Dates] CHECK  (([ValidTo]>=[ValidFrom]))
GO
ALTER TABLE [dbo].[PromoCodes] CHECK CONSTRAINT [CK_PromoCodes_Dates]
GO
ALTER TABLE [dbo].[PromoCodes]  WITH CHECK ADD  CONSTRAINT [CK_PromoCodes_DiscountType] CHECK  (([DiscountType]='FreeNight' OR [DiscountType]='FixedAmount' OR [DiscountType]='Percentage'))
GO
ALTER TABLE [dbo].[PromoCodes] CHECK CONSTRAINT [CK_PromoCodes_DiscountType]
GO
ALTER TABLE [dbo].[PromoCodes]  WITH CHECK ADD  CONSTRAINT [CK_PromoCodes_DiscountValue] CHECK  (([DiscountValue]>=(0)))
GO
ALTER TABLE [dbo].[PromoCodes] CHECK CONSTRAINT [CK_PromoCodes_DiscountValue]
GO
ALTER TABLE [dbo].[PromoCodes]  WITH CHECK ADD  CONSTRAINT [CK_PromoCodes_Status] CHECK  (([Status]='Expired' OR [Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[PromoCodes] CHECK CONSTRAINT [CK_PromoCodes_Status]
GO
ALTER TABLE [dbo].[PropertyTypes]  WITH CHECK ADD  CONSTRAINT [CK_PropertyTypes_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[PropertyTypes] CHECK CONSTRAINT [CK_PropertyTypes_Status]
GO
ALTER TABLE [dbo].[RatePlans]  WITH CHECK ADD  CONSTRAINT [CK_RatePlans_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[RatePlans] CHECK CONSTRAINT [CK_RatePlans_Status]
GO
ALTER TABLE [dbo].[RatePlans]  WITH CHECK ADD  CONSTRAINT [CK_RatePlans_StayNights] CHECK  ((([MinimumStayNights] IS NULL OR [MinimumStayNights]>=(1)) AND ([MaximumStayNights] IS NULL OR [MinimumStayNights] IS NULL OR [MaximumStayNights]>=[MinimumStayNights])))
GO
ALTER TABLE [dbo].[RatePlans] CHECK CONSTRAINT [CK_RatePlans_StayNights]
GO
ALTER TABLE [dbo].[Reviews]  WITH CHECK ADD  CONSTRAINT [CK_Reviews_Rating] CHECK  (([Rating]>=(1) AND [Rating]<=(5)))
GO
ALTER TABLE [dbo].[Reviews] CHECK CONSTRAINT [CK_Reviews_Rating]
GO
ALTER TABLE [dbo].[RoomAmenities]  WITH CHECK ADD  CONSTRAINT [CK_RoomAmenities_ChargeAmount] CHECK  (([ChargeAmount] IS NULL OR [ChargeAmount]>=(0)))
GO
ALTER TABLE [dbo].[RoomAmenities] CHECK CONSTRAINT [CK_RoomAmenities_ChargeAmount]
GO
ALTER TABLE [dbo].[RoomAmenities]  WITH CHECK ADD  CONSTRAINT [CK_RoomAmenities_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[RoomAmenities] CHECK CONSTRAINT [CK_RoomAmenities_Status]
GO
ALTER TABLE [dbo].[RoomAvailability]  WITH CHECK ADD  CONSTRAINT [CK_RoomAvailability_PriceOverride] CHECK  (([PriceOverride] IS NULL OR [PriceOverride]>=(0)))
GO
ALTER TABLE [dbo].[RoomAvailability] CHECK CONSTRAINT [CK_RoomAvailability_PriceOverride]
GO
ALTER TABLE [dbo].[RoomImportBatches]  WITH CHECK ADD  CONSTRAINT [CK_RoomImportBatches_Counts] CHECK  (([TotalRows]>=(0) AND [ValidRows]>=(0) AND [FailedRows]>=(0)))
GO
ALTER TABLE [dbo].[RoomImportBatches] CHECK CONSTRAINT [CK_RoomImportBatches_Counts]
GO
ALTER TABLE [dbo].[RoomImportBatches]  WITH CHECK ADD  CONSTRAINT [CK_RoomImportBatches_Status] CHECK  (([Status]='Failed' OR [Status]='Completed' OR [Status]='Processing' OR [Status]='Draft'))
GO
ALTER TABLE [dbo].[RoomImportBatches] CHECK CONSTRAINT [CK_RoomImportBatches_Status]
GO
ALTER TABLE [dbo].[RoomImportRows]  WITH CHECK ADD  CONSTRAINT [CK_RoomImportRows_RowNumber] CHECK  (([RowNumber]>(0)))
GO
ALTER TABLE [dbo].[RoomImportRows] CHECK CONSTRAINT [CK_RoomImportRows_RowNumber]
GO
ALTER TABLE [dbo].[RoomImportRows]  WITH CHECK ADD  CONSTRAINT [CK_RoomImportRows_ValidationStatus] CHECK  (([ValidationStatus]='Skipped' OR [ValidationStatus]='Imported' OR [ValidationStatus]='Invalid' OR [ValidationStatus]='Valid'))
GO
ALTER TABLE [dbo].[RoomImportRows] CHECK CONSTRAINT [CK_RoomImportRows_ValidationStatus]
GO
ALTER TABLE [dbo].[RoomInventories]  WITH CHECK ADD  CONSTRAINT [CK_RoomInventories_Counts] CHECK  (([TotalRooms]>=(0) AND [BookedRooms]>=(0) AND [BlockedRooms]>=(0) AND ([BookedRooms]+[BlockedRooms])<=[TotalRooms]))
GO
ALTER TABLE [dbo].[RoomInventories] CHECK CONSTRAINT [CK_RoomInventories_Counts]
GO
ALTER TABLE [dbo].[RoomInventories]  WITH CHECK ADD  CONSTRAINT [CK_RoomInventories_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[RoomInventories] CHECK CONSTRAINT [CK_RoomInventories_Status]
GO
ALTER TABLE [dbo].[RoomMediaAssets]  WITH CHECK ADD  CONSTRAINT [CK_RoomMediaAssets_FileSize] CHECK  (([FileSizeInBytes] IS NULL OR [FileSizeInBytes]>=(0)))
GO
ALTER TABLE [dbo].[RoomMediaAssets] CHECK CONSTRAINT [CK_RoomMediaAssets_FileSize]
GO
ALTER TABLE [dbo].[RoomMediaAssets]  WITH CHECK ADD  CONSTRAINT [CK_RoomMediaAssets_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[RoomMediaAssets] CHECK CONSTRAINT [CK_RoomMediaAssets_Status]
GO
ALTER TABLE [dbo].[RoomRateCalendars]  WITH CHECK ADD  CONSTRAINT [CK_RoomRateCalendars_Rates] CHECK  (([BaseRate]>=(0) AND [ExtraAdultRate]>=(0) AND [ExtraChildRate]>=(0) AND [ExtraBedRate]>=(0)))
GO
ALTER TABLE [dbo].[RoomRateCalendars] CHECK CONSTRAINT [CK_RoomRateCalendars_Rates]
GO
ALTER TABLE [dbo].[RoomRateCalendars]  WITH CHECK ADD  CONSTRAINT [CK_RoomRateCalendars_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[RoomRateCalendars] CHECK CONSTRAINT [CK_RoomRateCalendars_Status]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [CK_Rooms_Area] CHECK  ((([AreaSqFt] IS NULL OR [AreaSqFt]>(0)) AND ([AreaSqMtr] IS NULL OR [AreaSqMtr]>(0))))
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [CK_Rooms_Area]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [CK_Rooms_HousekeepingStatus] CHECK  (([HousekeepingStatus]='Blocked' OR [HousekeepingStatus]='Inspected' OR [HousekeepingStatus]='InCleaning' OR [HousekeepingStatus]='Dirty' OR [HousekeepingStatus]='Clean'))
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [CK_Rooms_HousekeepingStatus]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [CK_Rooms_MaintenanceStatus] CHECK  (([MaintenanceStatus]='OutOfOrder' OR [MaintenanceStatus]='OutOfService' OR [MaintenanceStatus]='UnderMaintenance' OR [MaintenanceStatus]='None'))
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [CK_Rooms_MaintenanceStatus]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [CK_Rooms_MaxExtraBeds] CHECK  (([MaxExtraBeds]>=(0)))
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [CK_Rooms_MaxExtraBeds]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [CK_Rooms_OccupancyStatus] CHECK  (([OccupancyStatus]='CheckedOut' OR [OccupancyStatus]='DueOut' OR [OccupancyStatus]='DueIn' OR [OccupancyStatus]='Reserved' OR [OccupancyStatus]='Occupied' OR [OccupancyStatus]='Vacant'))
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [CK_Rooms_OccupancyStatus]
GO
ALTER TABLE [dbo].[Rooms]  WITH CHECK ADD  CONSTRAINT [CK_Rooms_OperationalStatus] CHECK  (([OperationalStatus]='Inactive' OR [OperationalStatus]='Active'))
GO
ALTER TABLE [dbo].[Rooms] CHECK CONSTRAINT [CK_Rooms_OperationalStatus]
GO
ALTER TABLE [dbo].[RoomStatusHistory]  WITH CHECK ADD  CONSTRAINT [CK_RoomStatusHistory_Dates] CHECK  (([EffectiveTo] IS NULL OR [EffectiveFrom] IS NULL OR [EffectiveTo]>=[EffectiveFrom]))
GO
ALTER TABLE [dbo].[RoomStatusHistory] CHECK CONSTRAINT [CK_RoomStatusHistory_Dates]
GO
ALTER TABLE [dbo].[RoomTypeAmenities]  WITH CHECK ADD  CONSTRAINT [CK_RoomTypeAmenities_ChargeAmount] CHECK  (([ChargeAmount] IS NULL OR [ChargeAmount]>=(0)))
GO
ALTER TABLE [dbo].[RoomTypeAmenities] CHECK CONSTRAINT [CK_RoomTypeAmenities_ChargeAmount]
GO
ALTER TABLE [dbo].[RoomTypeAmenities]  WITH CHECK ADD  CONSTRAINT [CK_RoomTypeAmenities_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[RoomTypeAmenities] CHECK CONSTRAINT [CK_RoomTypeAmenities_Status]
GO
ALTER TABLE [dbo].[RoomTypes]  WITH CHECK ADD  CONSTRAINT [CK_RoomTypes_Occupancy] CHECK  (([BaseOccupancy]>=(1) AND [MaxOccupancy]>=[BaseOccupancy] AND [MaxAdults]>=(1)))
GO
ALTER TABLE [dbo].[RoomTypes] CHECK CONSTRAINT [CK_RoomTypes_Occupancy]
GO
ALTER TABLE [dbo].[RoomTypes]  WITH CHECK ADD  CONSTRAINT [CK_RoomTypes_Rates] CHECK  (([BasePrice]>=(0) AND ([BaseRate] IS NULL OR [BaseRate]>=(0))))
GO
ALTER TABLE [dbo].[RoomTypes] CHECK CONSTRAINT [CK_RoomTypes_Rates]
GO
ALTER TABLE [dbo].[RoomTypes]  WITH CHECK ADD  CONSTRAINT [CK_RoomTypes_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[RoomTypes] CHECK CONSTRAINT [CK_RoomTypes_Status]
GO
ALTER TABLE [dbo].[RoomViewTypes]  WITH CHECK ADD  CONSTRAINT [CK_RoomViewTypes_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[RoomViewTypes] CHECK CONSTRAINT [CK_RoomViewTypes_Status]
GO
ALTER TABLE [dbo].[TaxProfiles]  WITH CHECK ADD  CONSTRAINT [CK_TaxProfiles_Dates] CHECK  (([EffectiveTo] IS NULL OR [EffectiveTo]>=[EffectiveFrom]))
GO
ALTER TABLE [dbo].[TaxProfiles] CHECK CONSTRAINT [CK_TaxProfiles_Dates]
GO
ALTER TABLE [dbo].[TaxProfiles]  WITH CHECK ADD  CONSTRAINT [CK_TaxProfiles_Percentage] CHECK  (([TaxPercentage]>=(0)))
GO
ALTER TABLE [dbo].[TaxProfiles] CHECK CONSTRAINT [CK_TaxProfiles_Percentage]
GO
ALTER TABLE [dbo].[TaxProfiles]  WITH CHECK ADD  CONSTRAINT [CK_TaxProfiles_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[TaxProfiles] CHECK CONSTRAINT [CK_TaxProfiles_Status]
GO
ALTER TABLE [dbo].[TimeZones]  WITH CHECK ADD  CONSTRAINT [CK_TimeZones_Status] CHECK  (([Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[TimeZones] CHECK CONSTRAINT [CK_TimeZones_Status]
GO
ALTER TABLE [dbo].[TravelAgents]  WITH CHECK ADD  CONSTRAINT [CK_TravelAgents_AgentType] CHECK  (([AgentType]='OTA' OR [AgentType]='TravelAgent'))
GO
ALTER TABLE [dbo].[TravelAgents] CHECK CONSTRAINT [CK_TravelAgents_AgentType]
GO
ALTER TABLE [dbo].[TravelAgents]  WITH CHECK ADD  CONSTRAINT [CK_TravelAgents_Status] CHECK  (([Status]='Blocked' OR [Status]='Inactive' OR [Status]='Active'))
GO
ALTER TABLE [dbo].[TravelAgents] CHECK CONSTRAINT [CK_TravelAgents_Status]
GO
/****** New Reservation / Booking schema alignment for fresh database builds ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/*
    Company-standard booking schema migration.

    This script is intentionally additive for existing AtithiSuite_V1 databases:
    - If a booking table does not exist, it creates the company-standard shape.
    - If a legacy table exists, it adds missing company-standard columns and indexes.
    - Legacy primary key names such as BookingRoomLineId are preserved for compatibility;
      new code should use the company-standard columns where present.
*/

IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customers
    (
        CustomerId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Customers_CustomerId DEFAULT NEWSEQUENTIALID(),
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        CustomerTypeId INT NOT NULL,
        LinkedUserId UNIQUEIDENTIFIER NULL,
        CustomerCode NVARCHAR(30) NULL,
        FirstName NVARCHAR(100) NULL,
        LastName NVARCHAR(100) NULL,
        CompanyName NVARCHAR(200) NULL,
        MobileNumber NVARCHAR(30) NOT NULL,
        Email NVARCHAR(254) NULL,
        TaxRegistrationNumber NVARCHAR(80) NULL,
        BillingName NVARCHAR(250) NULL,
        BillingAddress NVARCHAR(1000) NULL,
        IsVip BIT NOT NULL CONSTRAINT DF_Customers_IsVip DEFAULT 0,
        IsBlacklisted BIT NOT NULL CONSTRAINT DF_Customers_IsBlacklisted DEFAULT 0,
        BlacklistReason NVARCHAR(500) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Customers_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Customers_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        IsDeleted BIT NOT NULL CONSTRAINT DF_Customers_IsDeleted DEFAULT 0,
        DeletedBy UNIQUEIDENTIFIER NULL,
        DeletedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_Customers PRIMARY KEY CLUSTERED (CustomerId),
        CONSTRAINT FK_Customers_Owner FOREIGN KEY (OwnerId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_Customers_CustomerTypes FOREIGN KEY (CustomerTypeId) REFERENCES dbo.CustomerTypes (Id),
        CONSTRAINT FK_Customers_LinkedUser FOREIGN KEY (LinkedUserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_Customers_Status CHECK (Status IN ('Active', 'Inactive', 'Blocked'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.Customers', 'OwnerId') IS NULL ALTER TABLE dbo.Customers ADD OwnerId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Customers', 'CustomerTypeId') IS NULL ALTER TABLE dbo.Customers ADD CustomerTypeId INT NULL;
    IF COL_LENGTH('dbo.Customers', 'LinkedUserId') IS NULL ALTER TABLE dbo.Customers ADD LinkedUserId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Customers', 'CustomerCode') IS NULL ALTER TABLE dbo.Customers ADD CustomerCode NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Customers', 'CompanyName') IS NULL ALTER TABLE dbo.Customers ADD CompanyName NVARCHAR(200) NULL;
    IF COL_LENGTH('dbo.Customers', 'MobileNumber') IS NULL ALTER TABLE dbo.Customers ADD MobileNumber NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Customers', 'Phone') IS NOT NULL AND COL_LENGTH('dbo.Customers', 'MobileNumber') IS NOT NULL
        EXEC(N'UPDATE dbo.Customers SET MobileNumber = COALESCE(MobileNumber, Phone) WHERE MobileNumber IS NULL;');
    IF COL_LENGTH('dbo.Customers', 'TaxRegistrationNumber') IS NULL ALTER TABLE dbo.Customers ADD TaxRegistrationNumber NVARCHAR(80) NULL;
    IF COL_LENGTH('dbo.Customers', 'BillingName') IS NULL ALTER TABLE dbo.Customers ADD BillingName NVARCHAR(250) NULL;
    IF COL_LENGTH('dbo.Customers', 'BillingAddress') IS NULL ALTER TABLE dbo.Customers ADD BillingAddress NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Customers', 'IsVip') IS NULL ALTER TABLE dbo.Customers ADD IsVip BIT NOT NULL CONSTRAINT DF_Customers_IsVip DEFAULT 0;
    IF COL_LENGTH('dbo.Customers', 'IsBlacklisted') IS NULL ALTER TABLE dbo.Customers ADD IsBlacklisted BIT NOT NULL CONSTRAINT DF_Customers_IsBlacklisted DEFAULT 0;
    IF COL_LENGTH('dbo.Customers', 'BlacklistReason') IS NULL ALTER TABLE dbo.Customers ADD BlacklistReason NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.Customers', 'CreatedBy') IS NULL ALTER TABLE dbo.Customers ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Customers', 'ModifiedBy') IS NULL ALTER TABLE dbo.Customers ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Customers', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.Customers ADD ModifiedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Customers', 'IsDeleted') IS NULL ALTER TABLE dbo.Customers ADD IsDeleted BIT NOT NULL CONSTRAINT DF_Customers_IsDeleted DEFAULT 0;
    IF COL_LENGTH('dbo.Customers', 'DeletedBy') IS NULL ALTER TABLE dbo.Customers ADD DeletedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Customers', 'DeletedOnUtc') IS NULL ALTER TABLE dbo.Customers ADD DeletedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Customers', 'RowVersion') IS NULL ALTER TABLE dbo.Customers ADD RowVersion ROWVERSION NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.UX_Customers_Owner_CustomerCode_NotDeleted', N'UQ') IS NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Customers_Owner_CustomerCode_NotDeleted' AND object_id = OBJECT_ID(N'dbo.Customers'))
   AND COL_LENGTH('dbo.Customers', 'OwnerId') IS NOT NULL
   AND COL_LENGTH('dbo.Customers', 'CustomerCode') IS NOT NULL
   AND COL_LENGTH('dbo.Customers', 'IsDeleted') IS NOT NULL
    CREATE UNIQUE INDEX UX_Customers_Owner_CustomerCode_NotDeleted ON dbo.Customers (OwnerId, CustomerCode) WHERE CustomerCode IS NOT NULL AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Customers_Owner_Mobile' AND object_id = OBJECT_ID(N'dbo.Customers'))
   AND COL_LENGTH('dbo.Customers', 'OwnerId') IS NOT NULL
   AND COL_LENGTH('dbo.Customers', 'MobileNumber') IS NOT NULL
    CREATE INDEX IX_Customers_Owner_Mobile ON dbo.Customers (OwnerId, MobileNumber, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Customers_Owner_Email' AND object_id = OBJECT_ID(N'dbo.Customers'))
   AND COL_LENGTH('dbo.Customers', 'OwnerId') IS NOT NULL
    CREATE INDEX IX_Customers_Owner_Email ON dbo.Customers (OwnerId, Email, IsDeleted);
GO

IF OBJECT_ID(N'dbo.Guests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Guests
    (
        GuestId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Guests_GuestId DEFAULT NEWSEQUENTIALID(),
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        GuestCode NVARCHAR(30) NULL,
        GuestCategoryId INT NULL,
        FirstName NVARCHAR(100) NOT NULL,
        LastName NVARCHAR(100) NULL,
        Gender NVARCHAR(20) NULL,
        DateOfBirth DATE NULL,
        MobileNumber NVARCHAR(30) NULL,
        Email NVARCHAR(254) NULL,
        Nationality NVARCHAR(100) NULL,
        AddressLine NVARCHAR(1000) NULL,
        City NVARCHAR(100) NULL,
        State NVARCHAR(100) NULL,
        Country NVARCHAR(100) NULL,
        PostalCode NVARCHAR(20) NULL,
        IsVip BIT NOT NULL CONSTRAINT DF_Guests_IsVip DEFAULT 0,
        IsBlacklisted BIT NOT NULL CONSTRAINT DF_Guests_IsBlacklisted DEFAULT 0,
        BlacklistReason NVARCHAR(500) NULL,
        Preferences NVARCHAR(1000) NULL,
        Remarks NVARCHAR(1000) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Guests_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Guests_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        IsDeleted BIT NOT NULL CONSTRAINT DF_Guests_IsDeleted DEFAULT 0,
        DeletedBy UNIQUEIDENTIFIER NULL,
        DeletedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_Guests PRIMARY KEY CLUSTERED (GuestId),
        CONSTRAINT FK_Guests_Owner FOREIGN KEY (OwnerId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_Guests_GuestCategories FOREIGN KEY (GuestCategoryId) REFERENCES dbo.GuestCategories (Id),
        CONSTRAINT CK_Guests_Gender CHECK (Gender IS NULL OR Gender IN ('Male', 'Female', 'Other', 'PreferNotToSay')),
        CONSTRAINT CK_Guests_Status CHECK (Status IN ('Active', 'Inactive', 'Blocked'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.Guests', 'OwnerId') IS NULL ALTER TABLE dbo.Guests ADD OwnerId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Guests', 'GuestCode') IS NULL ALTER TABLE dbo.Guests ADD GuestCode NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Guests', 'GuestCategoryId') IS NULL ALTER TABLE dbo.Guests ADD GuestCategoryId INT NULL;
    IF COL_LENGTH('dbo.Guests', 'DateOfBirth') IS NULL ALTER TABLE dbo.Guests ADD DateOfBirth DATE NULL;
    IF COL_LENGTH('dbo.Guests', 'MobileNumber') IS NULL ALTER TABLE dbo.Guests ADD MobileNumber NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Guests', 'Phone') IS NOT NULL AND COL_LENGTH('dbo.Guests', 'MobileNumber') IS NOT NULL
        EXEC(N'UPDATE dbo.Guests SET MobileNumber = COALESCE(MobileNumber, Phone) WHERE MobileNumber IS NULL;');
    IF COL_LENGTH('dbo.Guests', 'Nationality') IS NULL ALTER TABLE dbo.Guests ADD Nationality NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.Guests', 'AddressLine') IS NULL ALTER TABLE dbo.Guests ADD AddressLine NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Guests', 'City') IS NULL ALTER TABLE dbo.Guests ADD City NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.Guests', 'State') IS NULL ALTER TABLE dbo.Guests ADD State NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.Guests', 'Country') IS NULL ALTER TABLE dbo.Guests ADD Country NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.Guests', 'PostalCode') IS NULL ALTER TABLE dbo.Guests ADD PostalCode NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Guests', 'IsVip') IS NULL ALTER TABLE dbo.Guests ADD IsVip BIT NOT NULL CONSTRAINT DF_Guests_IsVip DEFAULT 0;
    IF COL_LENGTH('dbo.Guests', 'IsBlacklisted') IS NULL ALTER TABLE dbo.Guests ADD IsBlacklisted BIT NOT NULL CONSTRAINT DF_Guests_IsBlacklisted DEFAULT 0;
    IF COL_LENGTH('dbo.Guests', 'BlacklistReason') IS NULL ALTER TABLE dbo.Guests ADD BlacklistReason NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.Guests', 'Preferences') IS NULL ALTER TABLE dbo.Guests ADD Preferences NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Guests', 'Remarks') IS NULL ALTER TABLE dbo.Guests ADD Remarks NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Guests', 'CreatedBy') IS NULL ALTER TABLE dbo.Guests ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Guests', 'ModifiedBy') IS NULL ALTER TABLE dbo.Guests ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Guests', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.Guests ADD ModifiedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Guests', 'IsDeleted') IS NULL ALTER TABLE dbo.Guests ADD IsDeleted BIT NOT NULL CONSTRAINT DF_Guests_IsDeleted DEFAULT 0;
    IF COL_LENGTH('dbo.Guests', 'DeletedBy') IS NULL ALTER TABLE dbo.Guests ADD DeletedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Guests', 'DeletedOnUtc') IS NULL ALTER TABLE dbo.Guests ADD DeletedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Guests', 'RowVersion') IS NULL ALTER TABLE dbo.Guests ADD RowVersion ROWVERSION NOT NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Guests_Owner_Mobile' AND object_id = OBJECT_ID(N'dbo.Guests'))
   AND COL_LENGTH('dbo.Guests', 'OwnerId') IS NOT NULL
   AND COL_LENGTH('dbo.Guests', 'MobileNumber') IS NOT NULL
    CREATE INDEX IX_Guests_Owner_Mobile ON dbo.Guests (OwnerId, MobileNumber, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Guests_Owner_Email' AND object_id = OBJECT_ID(N'dbo.Guests'))
   AND COL_LENGTH('dbo.Guests', 'OwnerId') IS NOT NULL
    CREATE INDEX IX_Guests_Owner_Email ON dbo.Guests (OwnerId, Email, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Guests_Name' AND object_id = OBJECT_ID(N'dbo.Guests'))
    CREATE INDEX IX_Guests_Name ON dbo.Guests (FirstName, LastName);
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GuestDocuments
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_GuestDocuments_Id DEFAULT NEWSEQUENTIALID(),
        GuestId UNIQUEIDENTIFIER NOT NULL,
        DocumentTypeId INT NOT NULL,
        DocumentNumber NVARCHAR(100) NOT NULL,
        IssuingCountry NVARCHAR(100) NULL,
        IssueDate DATE NULL,
        ExpiryDate DATE NULL,
        FileName NVARCHAR(255) NULL,
        FileUrl NVARCHAR(1000) NULL,
        FileStoragePath NVARCHAR(1000) NULL,
        IsVerified BIT NOT NULL CONSTRAINT DF_GuestDocuments_IsVerified DEFAULT 0,
        VerifiedBy UNIQUEIDENTIFIER NULL,
        VerifiedOnUtc DATETIME2(7) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_GuestDocuments_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_GuestDocuments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        IsDeleted BIT NOT NULL CONSTRAINT DF_GuestDocuments_IsDeleted DEFAULT 0,
        CONSTRAINT PK_GuestDocuments PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_GuestDocuments_Guests FOREIGN KEY (GuestId) REFERENCES dbo.Guests (GuestId),
        CONSTRAINT FK_GuestDocuments_DocumentTypes FOREIGN KEY (DocumentTypeId) REFERENCES dbo.DocumentTypes (Id),
        CONSTRAINT FK_GuestDocuments_VerifiedBy FOREIGN KEY (VerifiedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_GuestDocuments_Status CHECK (Status IN ('Active', 'Inactive', 'Expired'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestDocuments_GuestId' AND object_id = OBJECT_ID(N'dbo.GuestDocuments'))
    CREATE INDEX IX_GuestDocuments_GuestId ON dbo.GuestDocuments (GuestId, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestDocuments_DocumentNumber' AND object_id = OBJECT_ID(N'dbo.GuestDocuments'))
    CREATE INDEX IX_GuestDocuments_DocumentNumber ON dbo.GuestDocuments (DocumentNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestDocuments_DocumentType' AND object_id = OBJECT_ID(N'dbo.GuestDocuments'))
    CREATE INDEX IX_GuestDocuments_DocumentType ON dbo.GuestDocuments (DocumentTypeId, Status);
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bookings
    (
        BookingId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Bookings_BookingId DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        CustomerId UNIQUEIDENTIFIER NULL,
        PrimaryGuestId UNIQUEIDENTIFIER NULL,
        BookingNumber NVARCHAR(50) NOT NULL,
        BookingType NVARCHAR(30) NOT NULL,
        BookingSourceId INT NOT NULL,
        CorporateCustomerId UNIQUEIDENTIFIER NULL,
        TravelAgentId UNIQUEIDENTIFIER NULL,
        SourceReferenceNumber NVARCHAR(100) NULL,
        CheckInDate DATE NOT NULL,
        CheckoutDate DATE NOT NULL,
        TotalNights AS DATEDIFF(DAY, CheckInDate, CheckoutDate) PERSISTED,
        Adults INT NOT NULL,
        Children INT NOT NULL CONSTRAINT DF_Bookings_Children DEFAULT 0,
        Infants INT NOT NULL CONSTRAINT DF_Bookings_Infants DEFAULT 0,
        TotalGuests AS (Adults + Children + Infants) PERSISTED,
        TotalRooms INT NOT NULL,
        CurrencyCode CHAR(3) NOT NULL,
        SubTotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_SubTotalAmount DEFAULT 0,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_DiscountAmount DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_TaxAmount DEFAULT 0,
        GrandTotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_GrandTotalAmount DEFAULT 0,
        PaidAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_PaidAmount DEFAULT 0,
        BalanceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_BalanceAmount DEFAULT 0,
        RefundDueAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_RefundDueAmount DEFAULT 0,
        PromoCodeId UNIQUEIDENTIFIER NULL,
        PromoCode NVARCHAR(50) NULL,
        CancellationPolicyId INT NULL,
        NoShowPolicyId INT NULL,
        ExpectedArrivalTime TIME(7) NULL,
        SpecialRequest NVARCHAR(1000) NULL,
        PaymentOption NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_PaymentOption DEFAULT 'PayAtHotel',
        BookingStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_BookingStatus DEFAULT 'Draft',
        PaymentStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_PaymentStatus DEFAULT 'Unpaid',
        HoldExpiresOnUtc DATETIME2(7) NULL,
        ConfirmedOnUtc DATETIME2(7) NULL,
        CancelledOnUtc DATETIME2(7) NULL,
        NoShowOnUtc DATETIME2(7) NULL,
        CheckedInOnUtc DATETIME2(7) NULL,
        CheckedOutOnUtc DATETIME2(7) NULL,
        CancellationReason NVARCHAR(500) NULL,
        NoShowReason NVARCHAR(500) NULL,
        Remarks NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Bookings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        IsDeleted BIT NOT NULL CONSTRAINT DF_Bookings_IsDeleted DEFAULT 0,
        DeletedBy UNIQUEIDENTIFIER NULL,
        DeletedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_Bookings PRIMARY KEY CLUSTERED (BookingId),
        CONSTRAINT CK_Bookings_Dates CHECK (CheckoutDate > CheckInDate),
        CONSTRAINT CK_Bookings_Party CHECK (Adults >= 1 AND Children >= 0 AND Infants >= 0 AND TotalRooms >= 1),
        CONSTRAINT CK_Bookings_Amounts CHECK (SubTotalAmount >= 0 AND DiscountAmount >= 0 AND TaxAmount >= 0 AND GrandTotalAmount >= 0 AND PaidAmount >= 0 AND BalanceAmount >= 0 AND RefundDueAmount >= 0),
        CONSTRAINT CK_Bookings_BookingType CHECK (BookingType IN ('Online','WalkIn','Phone','Corporate','TravelAgent','OTA','StaffBooking')),
        CONSTRAINT CK_Bookings_PaymentOption CHECK (PaymentOption IN ('PayNow','PayAtHotel','Hold','CorporateCredit','TravelAgentCredit','NoPayment')),
        CONSTRAINT CK_Bookings_BookingStatus CHECK (BookingStatus IN ('Draft','PendingPayment','Hold','Confirmed','Cancelled','CheckedIn','CheckedOut','NoShow','Failed','Expired')),
        CONSTRAINT CK_Bookings_PaymentStatus CHECK (PaymentStatus IN ('Unpaid','PartiallyPaid','Paid','RefundDue','Refunded','Failed'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.Bookings', 'PrimaryGuestId') IS NULL ALTER TABLE dbo.Bookings ADD PrimaryGuestId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'BookingType') IS NULL ALTER TABLE dbo.Bookings ADD BookingType NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Bookings', 'BookingSourceId') IS NULL ALTER TABLE dbo.Bookings ADD BookingSourceId INT NULL;
    IF COL_LENGTH('dbo.Bookings', 'CorporateCustomerId') IS NULL ALTER TABLE dbo.Bookings ADD CorporateCustomerId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'TravelAgentId') IS NULL ALTER TABLE dbo.Bookings ADD TravelAgentId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'SourceReferenceNumber') IS NULL ALTER TABLE dbo.Bookings ADD SourceReferenceNumber NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.Bookings', 'Adults') IS NULL ALTER TABLE dbo.Bookings ADD Adults INT NOT NULL CONSTRAINT DF_Bookings_Adults DEFAULT 1;
    IF COL_LENGTH('dbo.Bookings', 'Children') IS NULL ALTER TABLE dbo.Bookings ADD Children INT NOT NULL CONSTRAINT DF_Bookings_Children DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'Infants') IS NULL ALTER TABLE dbo.Bookings ADD Infants INT NOT NULL CONSTRAINT DF_Bookings_Infants DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'TotalRooms') IS NULL ALTER TABLE dbo.Bookings ADD TotalRooms INT NOT NULL CONSTRAINT DF_Bookings_TotalRooms DEFAULT 1;
    IF COL_LENGTH('dbo.Bookings', 'SubTotalAmount') IS NULL ALTER TABLE dbo.Bookings ADD SubTotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_SubTotalAmount DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'PaidAmount') IS NULL ALTER TABLE dbo.Bookings ADD PaidAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_PaidAmount DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'AmountPaid') IS NOT NULL AND COL_LENGTH('dbo.Bookings', 'PaidAmount') IS NOT NULL
        EXEC(N'UPDATE dbo.Bookings SET PaidAmount = COALESCE(NULLIF(PaidAmount, 0), AmountPaid) WHERE AmountPaid IS NOT NULL;');
    IF COL_LENGTH('dbo.Bookings', 'RefundDueAmount') IS NULL ALTER TABLE dbo.Bookings ADD RefundDueAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_RefundDueAmount DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'PromoCodeId') IS NULL ALTER TABLE dbo.Bookings ADD PromoCodeId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'PromoCode') IS NULL ALTER TABLE dbo.Bookings ADD PromoCode NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CancellationPolicyId') IS NULL ALTER TABLE dbo.Bookings ADD CancellationPolicyId INT NULL;
    IF COL_LENGTH('dbo.Bookings', 'NoShowPolicyId') IS NULL ALTER TABLE dbo.Bookings ADD NoShowPolicyId INT NULL;
    IF COL_LENGTH('dbo.Bookings', 'ExpectedArrivalTime') IS NULL ALTER TABLE dbo.Bookings ADD ExpectedArrivalTime TIME(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'SpecialRequest') IS NULL ALTER TABLE dbo.Bookings ADD SpecialRequest NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Bookings', 'PaymentOption') IS NULL ALTER TABLE dbo.Bookings ADD PaymentOption NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_PaymentOption DEFAULT 'PayAtHotel';
    IF COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NULL ALTER TABLE dbo.Bookings ADD BookingStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_BookingStatus DEFAULT 'Draft';
    IF COL_LENGTH('dbo.Bookings', 'Status') IS NOT NULL AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.Bookings SET BookingStatus = CASE WHEN Status = ''Pending'' THEN ''PendingPayment'' WHEN Status = ''Reserved'' THEN ''Hold'' WHEN Status = ''Completed'' THEN ''CheckedOut'' ELSE Status END WHERE BookingStatus = ''Draft'' AND Status IS NOT NULL;');
    IF COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.Bookings SET BookingStatus = CASE WHEN BookingStatus = ''Pending'' THEN ''PendingPayment'' WHEN BookingStatus = ''Reserved'' THEN ''Hold'' WHEN BookingStatus = ''Completed'' THEN ''CheckedOut'' ELSE BookingStatus END WHERE BookingStatus IN (''Pending'', ''Reserved'', ''Completed'');');
    IF COL_LENGTH('dbo.Bookings', 'PaymentStatus') IS NULL ALTER TABLE dbo.Bookings ADD PaymentStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_PaymentStatus DEFAULT 'Unpaid';
    IF COL_LENGTH('dbo.Bookings', 'HoldExpiresOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD HoldExpiresOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'ConfirmedOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD ConfirmedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CancelledOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD CancelledOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'NoShowOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD NoShowOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CheckedInOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD CheckedInOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CheckedOutOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD CheckedOutOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CancellationReason') IS NULL ALTER TABLE dbo.Bookings ADD CancellationReason NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.Bookings', 'NoShowReason') IS NULL ALTER TABLE dbo.Bookings ADD NoShowReason NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.Bookings', 'Remarks') IS NULL ALTER TABLE dbo.Bookings ADD Remarks NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CreatedBy') IS NULL ALTER TABLE dbo.Bookings ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'CreatedOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Bookings_CreatedOnUtc DEFAULT SYSUTCDATETIME();
    IF COL_LENGTH('dbo.Bookings', 'ModifiedBy') IS NULL ALTER TABLE dbo.Bookings ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NULL ALTER TABLE dbo.Bookings ADD IsDeleted BIT NOT NULL CONSTRAINT DF_Bookings_IsDeleted DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'DeletedBy') IS NULL ALTER TABLE dbo.Bookings ADD DeletedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'DeletedOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD DeletedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'RowVersion') IS NULL ALTER TABLE dbo.Bookings ADD RowVersion ROWVERSION NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'Status') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_Status' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
        ALTER TABLE dbo.Bookings DROP CONSTRAINT CK_Bookings_Status;

    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_HotelId' AND object_id = OBJECT_ID(N'dbo.Bookings'))
        DROP INDEX IX_Bookings_HotelId ON dbo.Bookings;

    DECLARE @BookingsStatusDefaultConstraint sysname;
    SELECT @BookingsStatusDefaultConstraint = dc.name
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Bookings')
      AND c.name = N'Status';

    IF @BookingsStatusDefaultConstraint IS NOT NULL
        EXEC(N'ALTER TABLE dbo.Bookings DROP CONSTRAINT [' + @BookingsStatusDefaultConstraint + N']');

    ALTER TABLE dbo.Bookings DROP COLUMN Status;
END
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_HotelId' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_HotelId ON dbo.Bookings (HotelId, BookingStatus, CheckInDate);
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_Dates' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'CheckoutDate') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'CheckInDate') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_Dates CHECK (CheckoutDate > CheckInDate);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_Party' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'Adults') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'Children') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'Infants') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'TotalRooms') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_Party CHECK (Adults >= 1 AND Children >= 0 AND Infants >= 0 AND TotalRooms >= 1);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_Amounts' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'SubTotalAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'DiscountAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'TaxAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'GrandTotalAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'PaidAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BalanceAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'RefundDueAmount') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_Amounts CHECK (SubTotalAmount >= 0 AND DiscountAmount >= 0 AND TaxAmount >= 0 AND GrandTotalAmount >= 0 AND PaidAmount >= 0 AND BalanceAmount >= 0 AND RefundDueAmount >= 0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_BookingType' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'BookingType') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_BookingType CHECK (BookingType IN ('Online','WalkIn','Phone','Corporate','TravelAgent','OTA','StaffBooking'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_PaymentOption' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'PaymentOption') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_PaymentOption CHECK (PaymentOption IN ('PayNow','PayAtHotel','Hold','CorporateCredit','TravelAgentCredit','NoPayment'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_BookingStatus' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_BookingStatus CHECK (BookingStatus IN ('Draft','PendingPayment','Hold','Confirmed','Cancelled','CheckedIn','CheckedOut','NoShow','Failed','Expired'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_PaymentStatus' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'PaymentStatus') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_PaymentStatus CHECK (PaymentStatus IN ('Unpaid','PartiallyPaid','Paid','RefundDue','Refunded','Failed'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Bookings_Hotel_BookingNumber_NotDeleted' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NOT NULL
    CREATE UNIQUE INDEX UX_Bookings_Hotel_BookingNumber_NotDeleted ON dbo.Bookings (HotelId, BookingNumber) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Bookings_Hotel_SourceReference_NotDeleted' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'BookingSourceId') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'SourceReferenceNumber') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NOT NULL
    CREATE UNIQUE INDEX UX_Bookings_Hotel_SourceReference_NotDeleted ON dbo.Bookings (HotelId, BookingSourceId, SourceReferenceNumber) WHERE SourceReferenceNumber IS NOT NULL AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_CheckIn' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Hotel_CheckIn ON dbo.Bookings (HotelId, CheckInDate, BookingStatus, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_Checkout' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Hotel_Checkout ON dbo.Bookings (HotelId, CheckOutDate, BookingStatus, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Hotel_Status ON dbo.Bookings (HotelId, BookingStatus, PaymentStatus, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_CancelledOn' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'CancelledOnUtc') IS NOT NULL
    CREATE INDEX IX_Bookings_Hotel_CancelledOn ON dbo.Bookings (HotelId, BookingStatus, CancelledOnUtc, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_NoShowOn' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'NoShowOnUtc') IS NOT NULL
    CREATE INDEX IX_Bookings_Hotel_NoShowOn ON dbo.Bookings (HotelId, BookingStatus, NoShowOnUtc, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_PlannerOverlap' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_PlannerOverlap ON dbo.Bookings (HotelId, CheckInDate, CheckOutDate, BookingStatus) WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'dbo.BookingRoomLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingRoomLines
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingRoomLines_CompanyId DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LineNumber INT NOT NULL CONSTRAINT DF_BookingRoomLines_LineNumber DEFAULT 1,
        RoomTypeId UNIQUEIDENTIFIER NOT NULL,
        RatePlanId UNIQUEIDENTIFIER NOT NULL,
        RoomTypeNameSnapshot NVARCHAR(150) NULL,
        RatePlanNameSnapshot NVARCHAR(150) NULL,
        NumberOfRooms INT NOT NULL,
        Adults INT NOT NULL,
        Children INT NOT NULL CONSTRAINT DF_BookingRoomLines_Children DEFAULT 0,
        ExtraBedRequired BIT NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedRequired DEFAULT 0,
        ExtraBedCount INT NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedCount DEFAULT 0,
        RoomPreference NVARCHAR(250) NULL,
        BaseAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_BaseAmount DEFAULT 0,
        ExtraAdultAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraAdultAmount DEFAULT 0,
        ExtraChildAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraChildAmount DEFAULT 0,
        ExtraBedAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedAmount DEFAULT 0,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_DiscountAmount DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_TaxAmount DEFAULT 0,
        LineTotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_LineTotalAmount DEFAULT 0,
        LineStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingRoomLines_LineStatus DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingRoomLines_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_BookingRoomLines PRIMARY KEY CLUSTERED (Id)
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingRoomLines', 'Id') IS NULL ALTER TABLE dbo.BookingRoomLines ADD Id UNIQUEIDENTIFIER NULL CONSTRAINT DF_BookingRoomLines_CompanyId DEFAULT NEWSEQUENTIALID();
    IF COL_LENGTH('dbo.BookingRoomLines', 'LineNumber') IS NULL ALTER TABLE dbo.BookingRoomLines ADD LineNumber INT NOT NULL CONSTRAINT DF_BookingRoomLines_LineNumber DEFAULT 1;
    IF COL_LENGTH('dbo.BookingRoomLines', 'RoomTypeNameSnapshot') IS NULL ALTER TABLE dbo.BookingRoomLines ADD RoomTypeNameSnapshot NVARCHAR(150) NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'RatePlanNameSnapshot') IS NULL ALTER TABLE dbo.BookingRoomLines ADD RatePlanNameSnapshot NVARCHAR(150) NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'NumberOfRooms') IS NULL ALTER TABLE dbo.BookingRoomLines ADD NumberOfRooms INT NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'Rooms') IS NOT NULL AND COL_LENGTH('dbo.BookingRoomLines', 'NumberOfRooms') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingRoomLines SET NumberOfRooms = COALESCE(NumberOfRooms, Rooms) WHERE NumberOfRooms IS NULL;');
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraBedRequired') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ExtraBedRequired BIT NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedRequired DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraBedCount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ExtraBedCount INT NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedCount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraBeds') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingRoomLines SET ExtraBedCount = COALESCE(NULLIF(ExtraBedCount, 0), ExtraBeds), ExtraBedRequired = CASE WHEN ExtraBeds > 0 THEN 1 ELSE ExtraBedRequired END;');
    IF COL_LENGTH('dbo.BookingRoomLines', 'RoomPreference') IS NULL ALTER TABLE dbo.BookingRoomLines ADD RoomPreference NVARCHAR(250) NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'BaseAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD BaseAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_BaseAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraAdultAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ExtraAdultAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraAdultAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraChildAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ExtraChildAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraChildAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraBedAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ExtraBedAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'DiscountAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_DiscountAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'TaxAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_TaxAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'LineStatus') IS NULL ALTER TABLE dbo.BookingRoomLines ADD LineStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingRoomLines_LineStatus DEFAULT 'Active';
    IF COL_LENGTH('dbo.BookingRoomLines', 'CreatedBy') IS NULL ALTER TABLE dbo.BookingRoomLines ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ModifiedBy') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ModifiedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'RowVersion') IS NULL ALTER TABLE dbo.BookingRoomLines ADD RowVersion ROWVERSION NOT NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomLines_BookingId_Status' AND object_id = OBJECT_ID(N'dbo.BookingRoomLines'))
    CREATE INDEX IX_BookingRoomLines_BookingId_Status ON dbo.BookingRoomLines (BookingId, LineStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomLines_Hotel_RoomType' AND object_id = OBJECT_ID(N'dbo.BookingRoomLines'))
    CREATE INDEX IX_BookingRoomLines_Hotel_RoomType ON dbo.BookingRoomLines (HotelId, RoomTypeId, LineStatus);
GO

IF OBJECT_ID(N'dbo.BookingRoomAssignments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingRoomAssignments
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingRoomAssignments_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        BookingRoomLineId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        AssignedFromDate DATE NULL,
        AssignedToDate DATE NULL,
        AssignmentStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_BookingRoomAssignments_Status DEFAULT 'Active',
        AssignedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingRoomAssignments_AssignedOnUtc DEFAULT SYSUTCDATETIME(),
        AssignedBy UNIQUEIDENTIFIER NULL,
        ReleasedOnUtc DATETIME2(7) NULL,
        ReleasedBy UNIQUEIDENTIFIER NULL,
        ReleaseReason NVARCHAR(250) NULL,
        Remarks NVARCHAR(500) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingRoomAssignments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_BookingRoomAssignments PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_BookingRoomAssignments_Status CHECK (AssignmentStatus IN ('Active','Assigned','CheckedIn','Changed','Released','CheckedOut','Cancelled'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'GuestId') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD GuestId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'AssignedFromDate') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD AssignedFromDate DATE NULL;
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'AssignedToDate') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD AssignedToDate DATE NULL;
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'CreatedBy') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'ModifiedBy') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD ModifiedOnUtc DATETIME2(7) NULL;
END
GO
DECLARE @BookingRoomAssignmentsStatusConstraint sysname;
SELECT @BookingRoomAssignmentsStatusConstraint = cc.name
FROM sys.check_constraints cc
WHERE cc.parent_object_id = OBJECT_ID(N'dbo.BookingRoomAssignments')
  AND cc.name = N'CK_BookingRoomAssignments_Status';

IF @BookingRoomAssignmentsStatusConstraint IS NOT NULL
    EXEC(N'ALTER TABLE dbo.BookingRoomAssignments DROP CONSTRAINT ' + QUOTENAME(@BookingRoomAssignmentsStatusConstraint));

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.BookingRoomAssignments')
      AND name = N'CK_BookingRoomAssignments_Status'
)
    ALTER TABLE dbo.BookingRoomAssignments WITH NOCHECK
    ADD CONSTRAINT CK_BookingRoomAssignments_Status CHECK (AssignmentStatus IN ('Active','Assigned','CheckedIn','Changed','Released','CheckedOut','Cancelled'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomAssignments_Booking_Line' AND object_id = OBJECT_ID(N'dbo.BookingRoomAssignments'))
    CREATE INDEX IX_BookingRoomAssignments_Booking_Line ON dbo.BookingRoomAssignments (BookingId, BookingRoomLineId, AssignmentStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomAssignments_Room_Active' AND object_id = OBJECT_ID(N'dbo.BookingRoomAssignments'))
    CREATE INDEX IX_BookingRoomAssignments_Room_Active ON dbo.BookingRoomAssignments (RoomId, AssignmentStatus, BookingId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomAssignments_Room_Dates' AND object_id = OBJECT_ID(N'dbo.BookingRoomAssignments'))
    CREATE INDEX IX_BookingRoomAssignments_Room_Dates ON dbo.BookingRoomAssignments (RoomId, AssignedFromDate, AssignedToDate, AssignmentStatus);
GO

IF OBJECT_ID(N'dbo.BookingDailyRates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingDailyRates
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingDailyRates_CompanyId DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        BookingRoomLineId UNIQUEIDENTIFIER NOT NULL,
        StayDate DATE NOT NULL,
        RoomRate DECIMAL(18,2) NOT NULL,
        ExtraAdultRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraAdultRate DEFAULT 0,
        ExtraChildRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraChildRate DEFAULT 0,
        ExtraBedRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraBedRate DEFAULT 0,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_DiscountAmount DEFAULT 0,
        TaxProfileId INT NULL,
        TaxPercentage DECIMAL(7,4) NOT NULL CONSTRAINT DF_BookingDailyRates_TaxPercentage DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_TaxAmount DEFAULT 0,
        TotalAmount DECIMAL(18,2) NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingDailyRates_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_BookingDailyRates PRIMARY KEY CLUSTERED (Id)
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingDailyRates', 'Id') IS NULL ALTER TABLE dbo.BookingDailyRates ADD Id UNIQUEIDENTIFIER NULL CONSTRAINT DF_BookingDailyRates_CompanyId DEFAULT NEWSEQUENTIALID();
    IF COL_LENGTH('dbo.BookingDailyRates', 'StayDate') IS NULL ALTER TABLE dbo.BookingDailyRates ADD StayDate DATE NULL;
    IF COL_LENGTH('dbo.BookingDailyRates', 'RateDate') IS NOT NULL AND COL_LENGTH('dbo.BookingDailyRates', 'StayDate') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingDailyRates SET StayDate = COALESCE(StayDate, RateDate) WHERE StayDate IS NULL;');
    IF COL_LENGTH('dbo.BookingDailyRates', 'RoomRate') IS NULL ALTER TABLE dbo.BookingDailyRates ADD RoomRate DECIMAL(18,2) NULL;
    IF COL_LENGTH('dbo.BookingDailyRates', 'BaseRate') IS NOT NULL AND COL_LENGTH('dbo.BookingDailyRates', 'RoomRate') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingDailyRates SET RoomRate = COALESCE(RoomRate, BaseRate) WHERE RoomRate IS NULL;');
    IF COL_LENGTH('dbo.BookingDailyRates', 'ExtraAdultRate') IS NULL ALTER TABLE dbo.BookingDailyRates ADD ExtraAdultRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraAdultRate DEFAULT 0;
    IF COL_LENGTH('dbo.BookingDailyRates', 'ExtraChildRate') IS NULL ALTER TABLE dbo.BookingDailyRates ADD ExtraChildRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraChildRate DEFAULT 0;
    IF COL_LENGTH('dbo.BookingDailyRates', 'ExtraBedRate') IS NULL ALTER TABLE dbo.BookingDailyRates ADD ExtraBedRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraBedRate DEFAULT 0;
    IF COL_LENGTH('dbo.BookingDailyRates', 'TaxPercentage') IS NULL ALTER TABLE dbo.BookingDailyRates ADD TaxPercentage DECIMAL(7,4) NOT NULL CONSTRAINT DF_BookingDailyRates_TaxPercentage DEFAULT 0;
    IF COL_LENGTH('dbo.BookingDailyRates', 'CreatedOnUtc') IS NULL ALTER TABLE dbo.BookingDailyRates ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingDailyRates_CreatedOnUtc DEFAULT SYSUTCDATETIME();
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BookingDailyRates_Line_StayDate' AND object_id = OBJECT_ID(N'dbo.BookingDailyRates'))
   AND COL_LENGTH('dbo.BookingDailyRates', 'StayDate') IS NOT NULL
    CREATE UNIQUE INDEX UX_BookingDailyRates_Line_StayDate ON dbo.BookingDailyRates (BookingRoomLineId, StayDate);
GO

IF OBJECT_ID(N'dbo.BookingGuests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingGuests
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingGuests_CompanyId DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        BookingRoomLineId UNIQUEIDENTIFIER NULL,
        GuestId UNIQUEIDENTIFIER NOT NULL,
        GuestTypeId INT NOT NULL,
        IsPrimaryGuest BIT NOT NULL CONSTRAINT DF_BookingGuests_IsPrimaryGuest DEFAULT 0,
        IsBooker BIT NOT NULL CONSTRAINT DF_BookingGuests_IsBooker DEFAULT 0,
        IsPayer BIT NOT NULL CONSTRAINT DF_BookingGuests_IsPayer DEFAULT 0,
        AgeAtCheckIn INT NULL,
        IdentityVerified BIT NOT NULL CONSTRAINT DF_BookingGuests_IdentityVerified DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_BookingGuests_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingGuests_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_BookingGuests PRIMARY KEY CLUSTERED (Id)
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingGuests', 'Id') IS NULL ALTER TABLE dbo.BookingGuests ADD Id UNIQUEIDENTIFIER NULL CONSTRAINT DF_BookingGuests_CompanyId DEFAULT NEWSEQUENTIALID();
    IF COL_LENGTH('dbo.BookingGuests', 'GuestTypeId') IS NULL ALTER TABLE dbo.BookingGuests ADD GuestTypeId INT NULL;
    IF COL_LENGTH('dbo.BookingGuests', 'IsPrimaryGuest') IS NULL ALTER TABLE dbo.BookingGuests ADD IsPrimaryGuest BIT NOT NULL CONSTRAINT DF_BookingGuests_IsPrimaryGuest DEFAULT 0;
    IF COL_LENGTH('dbo.BookingGuests', 'IsPrimary') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingGuests SET IsPrimaryGuest = CASE WHEN IsPrimary = 1 THEN 1 ELSE IsPrimaryGuest END;');
    IF COL_LENGTH('dbo.BookingGuests', 'IsBooker') IS NULL ALTER TABLE dbo.BookingGuests ADD IsBooker BIT NOT NULL CONSTRAINT DF_BookingGuests_IsBooker DEFAULT 0;
    IF COL_LENGTH('dbo.BookingGuests', 'IsPayer') IS NULL ALTER TABLE dbo.BookingGuests ADD IsPayer BIT NOT NULL CONSTRAINT DF_BookingGuests_IsPayer DEFAULT 0;
    IF COL_LENGTH('dbo.BookingGuests', 'AgeAtCheckIn') IS NULL ALTER TABLE dbo.BookingGuests ADD AgeAtCheckIn INT NULL;
    IF COL_LENGTH('dbo.BookingGuests', 'IdentityVerified') IS NULL ALTER TABLE dbo.BookingGuests ADD IdentityVerified BIT NOT NULL CONSTRAINT DF_BookingGuests_IdentityVerified DEFAULT 0;
    IF COL_LENGTH('dbo.BookingGuests', 'Status') IS NULL ALTER TABLE dbo.BookingGuests ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_BookingGuests_Status DEFAULT 'Active';
    IF COL_LENGTH('dbo.BookingGuests', 'CreatedBy') IS NULL ALTER TABLE dbo.BookingGuests ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingGuests', 'CreatedOnUtc') IS NULL ALTER TABLE dbo.BookingGuests ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingGuests_CreatedOnUtc DEFAULT SYSUTCDATETIME();
    IF COL_LENGTH('dbo.BookingGuests', 'ModifiedBy') IS NULL ALTER TABLE dbo.BookingGuests ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingGuests', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.BookingGuests ADD ModifiedOnUtc DATETIME2(7) NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BookingGuests_OnePrimaryGuest' AND object_id = OBJECT_ID(N'dbo.BookingGuests'))
    CREATE UNIQUE INDEX UX_BookingGuests_OnePrimaryGuest ON dbo.BookingGuests (BookingId) WHERE IsPrimaryGuest = 1 AND Status <> 'Cancelled';
GO

IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingPayments
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingPayments_CompanyId DEFAULT NEWSEQUENTIALID(),
        BookingPaymentId UNIQUEIDENTIFIER NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        PaymentMethodId INT NULL,
        PaymentType NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingPayments_PaymentType DEFAULT 'BookingPayment',
        PaymentDirection NVARCHAR(10) NOT NULL CONSTRAINT DF_BookingPayments_PaymentDirection DEFAULT 'In',
        PaymentAmount DECIMAL(18,2) NOT NULL,
        Amount DECIMAL(18,2) NULL,
        CurrencyCode CHAR(3) NOT NULL,
        PaymentStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingPayments_PaymentStatus DEFAULT 'Pending',
        PaymentMode NVARCHAR(30) NOT NULL,
        ReceiptNumber NVARCHAR(50) NULL,
        TransactionReference NVARCHAR(150) NULL,
        GatewayTransactionId NVARCHAR(150) NULL,
        PaidOnUtc DATETIME2(7) NULL,
        Remarks NVARCHAR(500) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingPayments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_BookingPayments PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_BookingPayments_PaymentType CHECK (PaymentType IN ('Advance','BookingPayment','BalancePayment','Refund','Deposit','Adjustment')),
        CONSTRAINT CK_BookingPayments_PaymentDirection CHECK (PaymentDirection IN ('In','Out')),
        CONSTRAINT CK_BookingPayments_PaymentAmount CHECK (PaymentAmount > 0),
        CONSTRAINT CK_BookingPayments_PaymentStatus CHECK (PaymentStatus IN ('Pending','Success','Failed','Cancelled','Refunded')),
        CONSTRAINT CK_BookingPayments_PaymentMode CHECK (PaymentMode IN ('Cash','Card','UPI','BankTransfer','PaymentGateway','PayAtHotel','CorporateCredit','TravelAgentCredit'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingPayments', 'Id') IS NULL ALTER TABLE dbo.BookingPayments ADD Id UNIQUEIDENTIFIER NULL CONSTRAINT DF_BookingPayments_CompanyId DEFAULT NEWSEQUENTIALID();
    IF COL_LENGTH('dbo.BookingPayments', 'BookingPaymentId') IS NULL ALTER TABLE dbo.BookingPayments ADD BookingPaymentId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'HotelId') IS NULL ALTER TABLE dbo.BookingPayments ADD HotelId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'PaymentType') IS NULL ALTER TABLE dbo.BookingPayments ADD PaymentType NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingPayments_PaymentType DEFAULT 'BookingPayment';
    IF COL_LENGTH('dbo.BookingPayments', 'PaymentDirection') IS NULL ALTER TABLE dbo.BookingPayments ADD PaymentDirection NVARCHAR(10) NOT NULL CONSTRAINT DF_BookingPayments_PaymentDirection DEFAULT 'In';
    IF COL_LENGTH('dbo.BookingPayments', 'PaymentAmount') IS NULL ALTER TABLE dbo.BookingPayments ADD PaymentAmount DECIMAL(18,2) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'Amount') IS NULL ALTER TABLE dbo.BookingPayments ADD Amount DECIMAL(18,2) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'Amount') IS NOT NULL AND COL_LENGTH('dbo.BookingPayments', 'PaymentAmount') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingPayments SET PaymentAmount = COALESCE(PaymentAmount, Amount) WHERE PaymentAmount IS NULL;');
    IF COL_LENGTH('dbo.BookingPayments', 'Amount') IS NOT NULL AND COL_LENGTH('dbo.BookingPayments', 'PaymentAmount') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingPayments SET Amount = COALESCE(Amount, PaymentAmount) WHERE Amount IS NULL;');
    IF COL_LENGTH('dbo.BookingPayments', 'CurrencyCode') IS NULL ALTER TABLE dbo.BookingPayments ADD CurrencyCode CHAR(3) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'PaymentMode') IS NULL ALTER TABLE dbo.BookingPayments ADD PaymentMode NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'ReceiptNumber') IS NULL ALTER TABLE dbo.BookingPayments ADD ReceiptNumber NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'GatewayTransactionId') IS NULL ALTER TABLE dbo.BookingPayments ADD GatewayTransactionId NVARCHAR(150) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'Remarks') IS NULL ALTER TABLE dbo.BookingPayments ADD Remarks NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'CreatedBy') IS NULL ALTER TABLE dbo.BookingPayments ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'ModifiedBy') IS NULL ALTER TABLE dbo.BookingPayments ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.BookingPayments ADD ModifiedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'RowVersion') IS NULL ALTER TABLE dbo.BookingPayments ADD RowVersion ROWVERSION NOT NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingPayments_PaymentType' AND parent_object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentType') IS NOT NULL
    ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_PaymentType CHECK (PaymentType IN ('Advance','BookingPayment','BalancePayment','Refund','Deposit','Adjustment'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingPayments_PaymentDirection' AND parent_object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentDirection') IS NOT NULL
    ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_PaymentDirection CHECK (PaymentDirection IN ('In','Out'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingPayments_PaymentAmount' AND parent_object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentAmount') IS NOT NULL
    ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_PaymentAmount CHECK (PaymentAmount > 0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingPayments_PaymentStatus' AND parent_object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentStatus') IS NOT NULL
    ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_PaymentStatus CHECK (PaymentStatus IN ('Pending','Success','Failed','Cancelled','Refunded'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingPayments_PaymentMode' AND parent_object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentMode') IS NOT NULL
    ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_PaymentMode CHECK (PaymentMode IN ('Cash','Card','UPI','BankTransfer','PaymentGateway','PayAtHotel','CorporateCredit','TravelAgentCredit'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BookingPayments_Hotel_ReceiptNumber' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE UNIQUE INDEX UX_BookingPayments_Hotel_ReceiptNumber ON dbo.BookingPayments (HotelId, ReceiptNumber) WHERE ReceiptNumber IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.BookingCancellations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingCancellations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingCancellations_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        CancellationPolicyId INT NULL,
        CancelledBy UNIQUEIDENTIFIER NULL,
        CancelledOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingCancellations_CancelledOnUtc DEFAULT SYSUTCDATETIME(),
        CancellationReason NVARCHAR(500) NOT NULL,
        CancellationRemarks NVARCHAR(1000) NULL,
        GrandTotalAmount DECIMAL(18,2) NOT NULL,
        PaidAmount DECIMAL(18,2) NOT NULL,
        CancellationCharge DECIMAL(18,2) NOT NULL,
        RefundDueAmount DECIMAL(18,2) NOT NULL,
        BalanceToCollect DECIMAL(18,2) NOT NULL,
        InventoryReleased BIT NOT NULL CONSTRAINT DF_BookingCancellations_InventoryReleased DEFAULT 0,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingCancellations_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingCancellations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_BookingCancellations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_BookingCancellations_Amounts CHECK (GrandTotalAmount >= 0 AND PaidAmount >= 0 AND CancellationCharge >= 0 AND RefundDueAmount >= 0 AND BalanceToCollect >= 0),
        CONSTRAINT CK_BookingCancellations_Status CHECK (Status IN ('Active','Voided'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingCancellations_BookingId' AND object_id = OBJECT_ID(N'dbo.BookingCancellations'))
    CREATE INDEX IX_BookingCancellations_BookingId ON dbo.BookingCancellations (BookingId, Status);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingCancellations_HotelId_CancelledOnUtc' AND object_id = OBJECT_ID(N'dbo.BookingCancellations'))
    CREATE INDEX IX_BookingCancellations_HotelId_CancelledOnUtc ON dbo.BookingCancellations (HotelId, CancelledOnUtc, Status);
GO

IF OBJECT_ID(N'dbo.BookingNoShows', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingNoShows
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingNoShows_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        NoShowPolicyId INT NULL,
        MarkedBy UNIQUEIDENTIFIER NULL,
        MarkedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingNoShows_MarkedOnUtc DEFAULT SYSUTCDATETIME(),
        NoShowReason NVARCHAR(500) NOT NULL,
        NoShowRemarks NVARCHAR(1000) NULL,
        GrandTotalAmount DECIMAL(18,2) NOT NULL,
        PaidAmount DECIMAL(18,2) NOT NULL,
        NoShowCharge DECIMAL(18,2) NOT NULL,
        RefundDueAmount DECIMAL(18,2) NOT NULL,
        BalanceToCollect DECIMAL(18,2) NOT NULL,
        InventoryReleased BIT NOT NULL CONSTRAINT DF_BookingNoShows_InventoryReleased DEFAULT 0,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingNoShows_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingNoShows_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_BookingNoShows PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_BookingNoShows_Amounts CHECK (GrandTotalAmount >= 0 AND PaidAmount >= 0 AND NoShowCharge >= 0 AND RefundDueAmount >= 0 AND BalanceToCollect >= 0),
        CONSTRAINT CK_BookingNoShows_Status CHECK (Status IN ('Active','Voided'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingNoShows_BookingId' AND object_id = OBJECT_ID(N'dbo.BookingNoShows'))
    CREATE INDEX IX_BookingNoShows_BookingId ON dbo.BookingNoShows (BookingId, Status);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingNoShows_HotelId_MarkedOnUtc' AND object_id = OBJECT_ID(N'dbo.BookingNoShows'))
    CREATE INDEX IX_BookingNoShows_HotelId_MarkedOnUtc ON dbo.BookingNoShows (HotelId, MarkedOnUtc, Status);
GO

IF OBJECT_ID(N'dbo.BookingStatusHistories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingStatusHistories
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingStatusHistories_CompanyId DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        OldStatus NVARCHAR(30) NULL,
        NewStatus NVARCHAR(30) NOT NULL,
        Reason NVARCHAR(250) NULL,
        Remarks NVARCHAR(1000) NULL,
        ChangedBy UNIQUEIDENTIFIER NULL,
        ChangedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingStatusHistories_ChangedOnUtc DEFAULT SYSUTCDATETIME(),
        SourceAction NVARCHAR(50) NULL,
        CONSTRAINT PK_BookingStatusHistories PRIMARY KEY CLUSTERED (Id)
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingStatusHistories', 'Id') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD Id UNIQUEIDENTIFIER NULL CONSTRAINT DF_BookingStatusHistories_CompanyId DEFAULT NEWSEQUENTIALID();
    IF COL_LENGTH('dbo.BookingStatusHistories', 'OldStatus') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD OldStatus NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'FromStatus') IS NOT NULL AND COL_LENGTH('dbo.BookingStatusHistories', 'OldStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingStatusHistories SET OldStatus = COALESCE(OldStatus, FromStatus) WHERE OldStatus IS NULL;');
    IF COL_LENGTH('dbo.BookingStatusHistories', 'NewStatus') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD NewStatus NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'ToStatus') IS NOT NULL AND COL_LENGTH('dbo.BookingStatusHistories', 'NewStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingStatusHistories SET NewStatus = COALESCE(NewStatus, ToStatus) WHERE NewStatus IS NULL;');
    IF COL_LENGTH('dbo.BookingStatusHistories', 'Reason') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD Reason NVARCHAR(250) NULL;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'SourceAction') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD SourceAction NVARCHAR(50) NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingStatusHistories_BookingId' AND object_id = OBJECT_ID(N'dbo.BookingStatusHistories'))
    CREATE INDEX IX_BookingStatusHistories_BookingId ON dbo.BookingStatusHistories (BookingId, ChangedOnUtc);
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Source' AND object_id = OBJECT_ID(N'dbo.Bookings'))
       AND COL_LENGTH('dbo.Bookings', 'BookingSourceId') IS NOT NULL
        CREATE INDEX IX_Bookings_Source ON dbo.Bookings (HotelId, BookingSourceId, BookingStatus);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_CustomerId' AND object_id = OBJECT_ID(N'dbo.Bookings'))
       AND COL_LENGTH('dbo.Bookings', 'CustomerId') IS NOT NULL
        CREATE INDEX IX_Bookings_CustomerId ON dbo.Bookings (CustomerId);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_PrimaryGuestId' AND object_id = OBJECT_ID(N'dbo.Bookings'))
       AND COL_LENGTH('dbo.Bookings', 'PrimaryGuestId') IS NOT NULL
        CREATE INDEX IX_Bookings_PrimaryGuestId ON dbo.Bookings (PrimaryGuestId);
END
GO

IF OBJECT_ID(N'dbo.BookingGuests', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingGuests_BookingId' AND object_id = OBJECT_ID(N'dbo.BookingGuests'))
    CREATE INDEX IX_BookingGuests_BookingId ON dbo.BookingGuests (BookingId, Status);
GO

IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_BookingId' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE INDEX IX_BookingPayments_BookingId ON dbo.BookingPayments (BookingId, PaymentStatus);
GO
IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_Hotel_Date' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE INDEX IX_BookingPayments_Hotel_Date ON dbo.BookingPayments (HotelId, CreatedOnUtc, PaymentStatus);
GO
IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_Method' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE INDEX IX_BookingPayments_Method ON dbo.BookingPayments (PaymentMethodId, PaymentStatus);
GO
IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_TransactionReference' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE INDEX IX_BookingPayments_TransactionReference ON dbo.BookingPayments (TransactionReference) WHERE TransactionReference IS NOT NULL;
GO
IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_PaymentStatus' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Hotel_PaymentStatus ON dbo.Bookings (HotelId, PaymentStatus, BookingStatus, IsDeleted);
GO
IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_Balance' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Hotel_Balance ON dbo.Bookings (HotelId, BalanceAmount, PaymentStatus) WHERE IsDeleted = 0;
GO
IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_RefundDue' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Hotel_RefundDue ON dbo.Bookings (HotelId, RefundDueAmount, PaymentStatus) WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'dbo.HotelNumberSequences', N'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.HotelNumberSequences
        (Id, HotelId, SequenceType, Prefix, Suffix, StartingNumber, CurrentNumber, NumberLength, ResetFrequency, LastResetDate, FormatPreview, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc)
    SELECT
        NEWID(),
        h.HotelId,
        N'Refund',
        N'RF',
        NULL,
        1,
        0,
        6,
        N'Yearly',
        DATEFROMPARTS(YEAR(SYSUTCDATETIME()), 1, 1),
        N'RF-' + CONVERT(nvarchar(4), YEAR(SYSUTCDATETIME())) + N'-000001',
        N'Active',
        NULL,
        SYSUTCDATETIME(),
        NULL,
        NULL
    FROM dbo.Hotels h
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.HotelNumberSequences existing
        WHERE existing.HotelId = h.HotelId
          AND existing.SequenceType = N'Refund'
    );
END
GO

IF OBJECT_ID(N'dbo.RoomInventories', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_RoomInventories_Hotel_RoomType_Date' AND object_id = OBJECT_ID(N'dbo.RoomInventories'))
        CREATE UNIQUE INDEX UX_RoomInventories_Hotel_RoomType_Date ON dbo.RoomInventories (HotelId, RoomTypeId, InventoryDate);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomInventories_AvailabilitySearch' AND object_id = OBJECT_ID(N'dbo.RoomInventories'))
        CREATE INDEX IX_RoomInventories_AvailabilitySearch ON dbo.RoomInventories (HotelId, RoomTypeId, InventoryDate, StopSell, Status);
END
GO

IF OBJECT_ID(N'dbo.HotelNumberSequences', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HotelNumberSequences_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.HotelNumberSequences'))
        CREATE INDEX IX_HotelNumberSequences_Hotel_Status ON dbo.HotelNumberSequences (HotelId, Status);
END
GO

/****** Object:  StoredProcedure [dbo].[sp_CreateBooking]    Updated for New Reservation / Booking ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE OR ALTER PROCEDURE [dbo].[sp_CreateBooking]
    @BookingId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @ActorUserId UNIQUEIDENTIFIER = NULL,
    @BookingType NVARCHAR(30),
    @BookingSourceId INT,
    @CorporateCustomerId UNIQUEIDENTIFIER = NULL,
    @TravelAgentId UNIQUEIDENTIFIER = NULL,
    @SourceReferenceNumber NVARCHAR(100) = NULL,
    @RoomTypeId UNIQUEIDENTIFIER,
    @RatePlanId UNIQUEIDENTIFIER,
    @CheckIn DATE,
    @CheckOut DATE,
    @ExpectedArrivalTime TIME(7) = NULL,
    @Adults INT = 1,
    @Children INT = 0,
    @Infants INT = 0,
    @Rooms INT = 1,
    @TotalRooms INT = 1,
    @ExtraBeds INT = 0,
    @QuoteId NVARCHAR(200) = NULL,
    @AvailabilityOptionId NVARCHAR(200) = NULL,
    @PromoCodeId UNIQUEIDENTIFIER = NULL,
    @PromoCode NVARCHAR(50) = NULL,
    @CancellationPolicyId INT = NULL,
    @NoShowPolicyId INT = NULL,
    @PaymentOption NVARCHAR(30) = 'PayAtHotel',
    @SpecialRequests NVARCHAR(1000) = NULL,
    @SpecialRequest NVARCHAR(1000) = NULL,
    @Remarks NVARCHAR(1000) = NULL,
    @BookingAction NVARCHAR(30) = 'ConfirmBooking',
    @ConfirmBooking BIT = 1,
    @SendEmail BIT = 0,
    @SendSms BIT = 0,
    @SendWhatsApp BIT = 0,
    @HoldExpiresOnUtc DATETIME2(7) = NULL,
    @AssignedRoomId UNIQUEIDENTIFIER = NULL,
    @CurrencyCode CHAR(3) = 'INR',
    @RoomCharges DECIMAL(18,2) = 0,
    @ExtraAdultAmount DECIMAL(18,2) = 0,
    @ExtraChildAmount DECIMAL(18,2) = 0,
    @ExtraBedAmount DECIMAL(18,2) = 0,
    @DiscountAmount DECIMAL(18,2) = 0,
    @TaxAmount DECIMAL(18,2) = 0,
    @GrandTotalAmount DECIMAL(18,2) = 0,
    @AdvanceRequiredAmount DECIMAL(18,2) = 0,
    @BalanceAmount DECIMAL(18,2) = NULL,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @CustomerTypeId INT,
    @CustomerCode NVARCHAR(30) = NULL,
    @LinkedUserId UNIQUEIDENTIFIER = NULL,
    @CustomerFirstName NVARCHAR(100) = NULL,
    @CustomerLastName NVARCHAR(100) = NULL,
    @CustomerCompanyName NVARCHAR(200) = NULL,
    @CustomerPhone NVARCHAR(30) = NULL,
    @CustomerMobileNumber NVARCHAR(30) = NULL,
    @CustomerEmail NVARCHAR(254) = NULL,
    @CustomerIdProofType NVARCHAR(50) = NULL,
    @CustomerIdProofNumber NVARCHAR(100) = NULL,
    @CustomerTaxRegistrationNumber NVARCHAR(80) = NULL,
    @CustomerBillingName NVARCHAR(250) = NULL,
    @CustomerBillingAddress NVARCHAR(1000) = NULL,
    @CustomerIsVip BIT = 0,
    @RoomLines dbo.BookingRoomLineInput READONLY,
    @DailyRates dbo.BookingDailyRateInput READONLY,
    @Guests dbo.BookingGuestInput READONLY,
    @GuestDocuments dbo.GuestDocumentInput READONLY,
    @Payments dbo.BookingPaymentInput READONLY,
    @CreatedBookingId UNIQUEIDENTIFIER OUTPUT,
    @BookingNumber NVARCHAR(50) OUTPUT,
    @CustomerIdOut UNIQUEIDENTIFIER OUTPUT,
    @PrimaryGuestIdOut UNIQUEIDENTIFIER OUTPUT,
    @BookingStatusOut NVARCHAR(30) OUTPUT,
    @PaymentStatusOut NVARCHAR(30) OUTPUT,
    @PaidAmountOut DECIMAL(18,2) OUTPUT,
    @BalanceAmountOut DECIMAL(18,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(7) = SYSUTCDATETIME();
    DECLARE @Nights INT = DATEDIFF(DAY, @CheckIn, @CheckOut);
    DECLARE @OwnerId UNIQUEIDENTIFIER;
    DECLARE @SequenceId UNIQUEIDENTIFIER;
    DECLARE @SequenceCurrent BIGINT;
    DECLARE @SequencePrefix NVARCHAR(20);
    DECLARE @SequenceSuffix NVARCHAR(20);
    DECLARE @NumberLength INT;
    DECLARE @SubTotalAmount DECIMAL(18,2) = @RoomCharges + @ExtraAdultAmount + @ExtraChildAmount + @ExtraBedAmount;
    DECLARE @PaidAmount DECIMAL(18,2) = 0;
    DECLARE @EffectiveBalanceAmount DECIMAL(18,2);
    DECLARE @BookingStatus NVARCHAR(30);
    DECLARE @PaymentStatus NVARCHAR(30);
    DECLARE @PrimaryGuestId UNIQUEIDENTIFIER = NULL;
    DECLARE @MinimumBookingNights INT = 1;
    DECLARE @MaximumBookingNights INT = NULL;
    DECLARE @ChildrenAllowed BIT = 1;
    DECLARE @AdvancePaymentRequired BIT = 0;
    DECLARE @AllowPayAtHotel BIT = 1;
    DECLARE @AllowOnlinePayment BIT = 1;
    DECLARE @AllowPartialPayment BIT = 1;
    DECLARE @AssignedRoomLineId UNIQUEIDENTIFIER = NULL;
    DECLARE @AssignedGuestId UNIQUEIDENTIFIER = NULL;
    DECLARE @AssignmentStatus NVARCHAR(20) = NULL;
    DECLARE @PreviousOccupancyStatus NVARCHAR(30) = NULL;
    DECLARE @PreviousHousekeepingStatus NVARCHAR(30) = NULL;
    DECLARE @PreviousMaintenanceStatus NVARCHAR(30) = NULL;
    DECLARE @PreviousOperationalStatus NVARCHAR(30) = NULL;
    DECLARE @PreviousIsAvailableForBooking BIT = NULL;

    IF @Nights <= 0 THROW 51001, 'Check-out date must be after check-in date.', 1;
    IF @Adults <= 0 OR @Children < 0 OR @Infants < 0 OR @TotalRooms <= 0 THROW 51004, 'Invalid guest or room counts.', 1;
    IF NOT EXISTS (SELECT 1 FROM @RoomLines) THROW 51014, 'At least one room line is required.', 1;
    IF NOT EXISTS (SELECT 1 FROM @Guests WHERE IsPrimaryGuest = 1) THROW 51016, 'At least one primary guest is required.', 1;
    IF EXISTS (SELECT 1 FROM @RoomLines WHERE NumberOfRooms <= 0 OR Adults <= 0 OR Children < 0 OR ExtraBedCount < 0) THROW 51015, 'Room line values are invalid.', 1;
    IF EXISTS (SELECT LineNumber FROM @RoomLines GROUP BY LineNumber HAVING COUNT(*) > 1) THROW 51015, 'Room line numbers must be unique.', 1;
    IF EXISTS (SELECT 1 FROM @Payments WHERE PaymentAmount > 0 AND PaymentMethodId IS NULL) THROW 51020, 'Payment method is required when amount is paid.', 1;
    IF EXISTS (SELECT 1 FROM @Payments WHERE PaymentAmount > 0 AND CurrencyCode <> @CurrencyCode) THROW 51020, 'Payment currency must match booking currency.', 1;

    SELECT @PaidAmount = COALESCE(SUM(CASE WHEN PaymentAmount > 0 THEN PaymentAmount ELSE 0 END), 0)
    FROM @Payments;
    SET @EffectiveBalanceAmount = COALESCE(@BalanceAmount, CASE WHEN @GrandTotalAmount > @PaidAmount THEN @GrandTotalAmount - @PaidAmount ELSE 0 END);
    SET @PaymentStatus = CASE
        WHEN @PaidAmount <= 0 THEN 'Unpaid'
        WHEN @PaidAmount < @GrandTotalAmount THEN 'PartiallyPaid'
        ELSE 'Paid'
    END;
    SET @BookingStatus = CASE
        WHEN @BookingAction = 'SaveDraft' THEN 'Draft'
        WHEN @BookingAction = 'HoldBooking' THEN 'Hold'
        WHEN @BookingAction = 'ConfirmAndCheckIn' THEN 'CheckedIn'
        WHEN @ConfirmBooking = 0 THEN 'PendingPayment'
        ELSE 'Confirmed'
    END;

    DECLARE @StayedDates TABLE (StayDate DATE NOT NULL PRIMARY KEY);
    ;WITH StayedDates AS
    (
        SELECT @CheckIn AS StayDate
        UNION ALL
        SELECT DATEADD(DAY, 1, StayDate)
        FROM StayedDates
        WHERE DATEADD(DAY, 1, StayDate) < @CheckOut
    )
    INSERT INTO @StayedDates (StayDate)
    SELECT StayDate
    FROM StayedDates
    OPTION (MAXRECURSION 366);

    IF EXISTS (SELECT 1 FROM @DailyRates dr WHERE dr.StayDate < @CheckIn OR dr.StayDate >= @CheckOut)
        THROW 51012, 'Daily rates must be supplied only for stayed dates.', 1;

    IF EXISTS
    (
        SELECT rl.LineNumber, sd.StayDate
        FROM @RoomLines rl
        CROSS JOIN @StayedDates sd
        EXCEPT
        SELECT dr.LineNumber, dr.StayDate
        FROM @DailyRates dr
    )
        THROW 51013, 'A daily rate is required for every stayed date and room line.', 1;

    IF OBJECT_ID(N'dbo.Hotels', N'U') IS NOT NULL
    BEGIN
        SELECT @OwnerId = OwnerId
        FROM dbo.Hotels WITH (HOLDLOCK)
        WHERE HotelId = @HotelId AND Status = 'Active' AND IsActive = 1;

        IF @OwnerId IS NULL THROW 51010, 'Hotel is not active.', 1;
    END
    SET @OwnerId = COALESCE(@OwnerId, @ActorUserId);

    IF OBJECT_ID(N'dbo.HotelOperationalSettings', N'U') IS NOT NULL
    BEGIN
        SELECT TOP (1)
            @MinimumBookingNights = COALESCE(NULLIF(MinimumBookingNights, 0), 1),
            @MaximumBookingNights = MaximumBookingNights
        FROM dbo.HotelOperationalSettings
        WHERE HotelId = @HotelId AND Status = 'Active'
        ORDER BY CreatedOnUtc DESC;

        IF @Nights < @MinimumBookingNights THROW 51017, 'Stay does not satisfy hotel minimum booking nights.', 1;
        IF @MaximumBookingNights IS NOT NULL AND @Nights > @MaximumBookingNights THROW 51018, 'Stay exceeds hotel maximum booking nights.', 1;
    END

    IF OBJECT_ID(N'dbo.HotelBookingPolicySettings', N'U') IS NOT NULL
    BEGIN
        SELECT TOP (1) @ChildrenAllowed = ChildrenAllowed
        FROM dbo.HotelBookingPolicySettings
        WHERE HotelId = @HotelId AND Status = 'Active'
        ORDER BY CreatedOnUtc DESC;

        IF @ChildrenAllowed = 0 AND @Children > 0 THROW 51019, 'Children are not allowed by hotel policy.', 1;
    END

    IF OBJECT_ID(N'dbo.HotelBillingSettings', N'U') IS NOT NULL
    BEGIN
        SELECT TOP (1)
            @AdvancePaymentRequired = AdvancePaymentRequired,
            @AllowPayAtHotel = AllowPayAtHotel,
            @AllowOnlinePayment = AllowOnlinePayment,
            @AllowPartialPayment = AllowPartialPayment
        FROM dbo.HotelBillingSettings
        WHERE HotelId = @HotelId AND Status = 'Active'
        ORDER BY CreatedOnUtc DESC;

        IF @PaymentOption = 'PayAtHotel' AND @AllowPayAtHotel = 0 THROW 51022, 'Pay at hotel is not allowed for this hotel.', 1;
        IF @PaymentOption = 'PayNow' AND @AllowOnlinePayment = 0 THROW 51022, 'Online payment is not allowed for this hotel.', 1;
        IF @AllowPartialPayment = 0 AND @PaidAmount > 0 AND @PaidAmount < @GrandTotalAmount THROW 51023, 'Partial payment is not allowed for this hotel.', 1;
        IF @AdvancePaymentRequired = 1 AND @BookingStatus IN ('Confirmed', 'CheckedIn') AND @PaidAmount < @AdvanceRequiredAmount THROW 51024, 'Required advance payment has not been collected.', 1;
    END

    IF OBJECT_ID(N'dbo.RoomTypes', N'U') IS NOT NULL
       AND EXISTS
       (
            SELECT 1
            FROM @RoomLines rl
            LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = rl.RoomTypeId AND rt.HotelId = @HotelId AND rt.Status = 'Active' AND rt.IsActive = 1 AND rt.IsDeleted = 0
            WHERE rt.RoomTypeId IS NULL
       )
        THROW 51011, 'Room type is not active for the selected hotel.', 1;

    IF OBJECT_ID(N'dbo.RatePlans', N'U') IS NOT NULL
       AND EXISTS
       (
            SELECT 1
            FROM @RoomLines rl
            LEFT JOIN dbo.RatePlans rp ON rp.Id = rl.RatePlanId AND rp.HotelId = @HotelId AND rp.Status = 'Active' AND rp.IsDeleted = 0
            WHERE rp.Id IS NULL
       )
        THROW 51011, 'Rate plan is not active for the selected hotel.', 1;

    IF OBJECT_ID(N'dbo.RoomRateCalendars', N'U') IS NOT NULL
       AND EXISTS
       (
            SELECT 1
            FROM @RoomLines rl
            CROSS JOIN @StayedDates sd
            LEFT JOIN dbo.RoomRateCalendars rrc
                ON rrc.HotelId = @HotelId
               AND rrc.RoomTypeId = rl.RoomTypeId
               AND rrc.RatePlanId = rl.RatePlanId
               AND rrc.RateDate = sd.StayDate
               AND rrc.Status = 'Active'
               AND rrc.StopSell = 0
            WHERE rrc.Id IS NULL
       )
        THROW 51013, 'Rate calendar is missing or stopped for one or more stayed dates.', 1;

    IF OBJECT_ID(N'dbo.BookingSources', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.BookingSources WHERE Id = @BookingSourceId AND Status = 'Active' AND IsDeleted = 0)
        THROW 51025, 'Booking source is invalid.', 1;

    IF @BookingType = 'Corporate' AND @CorporateCustomerId IS NULL THROW 51026, 'Corporate customer is required.', 1;
    IF @BookingType IN ('TravelAgent', 'OTA') AND @TravelAgentId IS NULL THROW 51027, 'Travel agent or OTA partner is required.', 1;
    IF @BookingType = 'OTA' AND NULLIF(LTRIM(RTRIM(@SourceReferenceNumber)), '') IS NULL THROW 51028, 'OTA source reference number is required.', 1;

    IF @CorporateCustomerId IS NOT NULL
       AND OBJECT_ID(N'dbo.CorporateCustomers', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.CorporateCustomers WHERE Id = @CorporateCustomerId AND HotelId = @HotelId AND Status = 'Active' AND IsDeleted = 0)
        THROW 51026, 'Corporate customer is invalid.', 1;

    IF @TravelAgentId IS NOT NULL
       AND OBJECT_ID(N'dbo.TravelAgents', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.TravelAgents WHERE Id = @TravelAgentId AND HotelId = @HotelId AND Status = 'Active' AND IsDeleted = 0)
        THROW 51027, 'Travel agent or OTA partner is invalid.', 1;

    IF NULLIF(LTRIM(RTRIM(@SourceReferenceNumber)), '') IS NOT NULL
       AND EXISTS
       (
            SELECT 1
            FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
            WHERE HotelId = @HotelId
              AND BookingSourceId = @BookingSourceId
              AND SourceReferenceNumber = @SourceReferenceNumber
              AND IsDeleted = 0
       )
        THROW 51029, 'A booking already exists for this source reference number.', 1;

    IF @BookingStatus = 'CheckedIn' AND @AssignedRoomId IS NULL
        THROW 51032, 'A physical room is required for walk-in check-in.', 1;

    IF @AssignedRoomId IS NOT NULL AND OBJECT_ID(N'dbo.Rooms', N'U') IS NOT NULL
    BEGIN
        SELECT TOP (1)
            @PreviousOccupancyStatus = r.OccupancyStatus,
            @PreviousHousekeepingStatus = r.HousekeepingStatus,
            @PreviousMaintenanceStatus = r.MaintenanceStatus,
            @PreviousOperationalStatus = r.OperationalStatus,
            @PreviousIsAvailableForBooking = r.IsAvailableForBooking
        FROM dbo.Rooms r WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN @RoomLines rl ON rl.RoomTypeId = r.RoomTypeId
        WHERE r.RoomId = @AssignedRoomId
          AND r.HotelId = @HotelId
          AND r.IsDeleted = 0;

        IF @PreviousOperationalStatus IS NULL
            THROW 51033, 'Selected room is not valid for this hotel and room type.', 1;

        IF @PreviousOperationalStatus <> 'Active'
           OR @PreviousOccupancyStatus <> 'Vacant'
           OR @PreviousHousekeepingStatus NOT IN ('Clean', 'Inspected')
           OR @PreviousMaintenanceStatus <> 'None'
           OR COALESCE(@PreviousIsAvailableForBooking, 0) = 0
            THROW 51033, 'Selected room is not physically assignable for walk-in check-in.', 1;

        IF OBJECT_ID(N'dbo.BookingRoomAssignments', N'U') IS NOT NULL
           AND EXISTS
           (
                SELECT 1
                FROM dbo.BookingRoomAssignments bra WITH (UPDLOCK, HOLDLOCK)
                WHERE bra.RoomId = @AssignedRoomId
                  AND bra.AssignmentStatus IN ('Active', 'Assigned', 'CheckedIn')
                  AND COALESCE(bra.AssignedFromDate, @CheckIn) < @CheckOut
                  AND COALESCE(bra.AssignedToDate, @CheckOut) > @CheckIn
           )
            THROW 51034, 'Selected room is already assigned for the selected stay.', 1;

        IF EXISTS
           (
                SELECT 1
                FROM dbo.BookingRoomLines brl WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.Bookings b WITH (UPDLOCK, HOLDLOCK) ON b.BookingId = brl.BookingId
                WHERE brl.RoomId = @AssignedRoomId
                  AND brl.LineStatus = 'Active'
                  AND b.BookingStatus IN ('Hold', 'Confirmed', 'CheckedIn')
                  AND b.IsDeleted = 0
                  AND b.CheckInDate < @CheckOut
                  AND b.CheckOutDate > @CheckIn
           )
            THROW 51034, 'Selected room is already booked for the selected stay.', 1;
    END

    IF @PromoCodeId IS NOT NULL
       AND OBJECT_ID(N'dbo.PromoCodes', N'U') IS NOT NULL
       AND NOT EXISTS
       (
            SELECT 1
            FROM dbo.PromoCodes
            WHERE Id = @PromoCodeId
              AND HotelId = @HotelId
              AND Status = 'Active'
              AND IsDeleted = 0
              AND @CheckIn >= CONVERT(DATE, ValidFrom)
              AND @CheckIn <= CONVERT(DATE, ValidTo)
       )
        THROW 51030, 'Promo code is invalid for the selected stay.', 1;

    IF EXISTS
       (
            SELECT 1
            FROM @DailyRates dr
            LEFT JOIN dbo.TaxProfiles tp
                ON tp.Id = dr.TaxProfileId
               AND tp.Status = 'Active'
               AND dr.StayDate >= tp.EffectiveFrom
               AND (tp.EffectiveTo IS NULL OR dr.StayDate <= tp.EffectiveTo)
            WHERE dr.TaxProfileId IS NOT NULL AND tp.Id IS NULL
       )
        THROW 51031, 'Tax profile is invalid for one or more daily rates.', 1;

    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @RequiredInventory TABLE
        (
            RoomTypeId UNIQUEIDENTIFIER NOT NULL,
            InventoryDate DATE NOT NULL,
            RequiredRooms INT NOT NULL,
            PRIMARY KEY (RoomTypeId, InventoryDate)
        );

        INSERT INTO @RequiredInventory (RoomTypeId, InventoryDate, RequiredRooms)
        SELECT rl.RoomTypeId, sd.StayDate, SUM(rl.NumberOfRooms)
        FROM @RoomLines rl
        CROSS JOIN @StayedDates sd
        GROUP BY rl.RoomTypeId, sd.StayDate;

        IF @BookingStatus <> 'Draft'
        BEGIN
            IF EXISTS
            (
                SELECT 1
                FROM @RequiredInventory req
                LEFT JOIN dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
                    ON ri.HotelId = @HotelId
                   AND ri.RoomTypeId = req.RoomTypeId
                   AND ri.InventoryDate = req.InventoryDate
                WHERE ri.Id IS NULL
                   OR ri.StopSell = 1
                   OR ri.Status <> 'Active'
                   OR (ri.TotalRooms - ri.BookedRooms - ri.BlockedRooms) < req.RequiredRooms
            )
                THROW 51000, 'Inventory is no longer available for the selected stay.', 1;
        END

        SELECT TOP (1)
            @SequenceId = Id,
            @SequenceCurrent = CurrentNumber + 1,
            @SequencePrefix = ISNULL(Prefix, 'BK-'),
            @SequenceSuffix = ISNULL(Suffix, ''),
            @NumberLength = ISNULL(NumberLength, 6)
        FROM dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
        WHERE HotelId = @HotelId AND SequenceType IN ('Booking','BOOKING','Reservation') AND Status = 'Active'
        ORDER BY CASE SequenceType WHEN 'Booking' THEN 0 WHEN 'BOOKING' THEN 1 ELSE 2 END;

        IF @SequenceId IS NULL THROW 51003, 'Booking number sequence is not configured.', 1;

        UPDATE dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
        SET CurrentNumber = @SequenceCurrent,
            LastResetDate = COALESCE(LastResetDate, CONVERT(DATE, @NowUtc)),
            ModifiedBy = @ActorUserId,
            ModifiedOnUtc = @NowUtc
        WHERE Id = @SequenceId;

        SET @BookingNumber = CONCAT(@SequencePrefix, RIGHT(REPLICATE('0', @NumberLength) + CONVERT(NVARCHAR(30), @SequenceCurrent), @NumberLength), @SequenceSuffix);

        IF @CustomerId IS NULL
        BEGIN
            SELECT TOP (1) @CustomerId = CustomerId
            FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK)
            WHERE OwnerId = @OwnerId
              AND IsDeleted = 0
              AND (
                    (NULLIF(@CustomerMobileNumber, '') IS NOT NULL AND MobileNumber = @CustomerMobileNumber)
                 OR (NULLIF(@CustomerPhone, '') IS NOT NULL AND Phone = @CustomerPhone)
                 OR (NULLIF(@CustomerEmail, '') IS NOT NULL AND Email = @CustomerEmail)
              )
            ORDER BY CreatedOnUtc DESC;
        END

        IF @CustomerId IS NULL
        BEGIN
            SET @CustomerId = NEWID();

            INSERT INTO dbo.Customers
                (CustomerId, HotelId, OwnerId, CustomerTypeId, LinkedUserId, CustomerCode,
                 FirstName, LastName, CompanyName, MobileNumber, Phone, Email, IdProofType, IdProofNumber,
                 TaxRegistrationNumber, BillingName, BillingAddress, IsVip, IsBlacklisted,
                 Status, CreatedBy, CreatedOnUtc, IsDeleted)
            VALUES
                (@CustomerId, @HotelId, @OwnerId, @CustomerTypeId, @LinkedUserId, @CustomerCode,
                 COALESCE(NULLIF(@CustomerFirstName, ''), 'Guest'), @CustomerLastName, @CustomerCompanyName,
                 COALESCE(NULLIF(@CustomerMobileNumber, ''), @CustomerPhone, 'UNKNOWN'), @CustomerPhone, @CustomerEmail,
                 @CustomerIdProofType, @CustomerIdProofNumber, @CustomerTaxRegistrationNumber,
                 @CustomerBillingName, @CustomerBillingAddress, @CustomerIsVip, 0,
                 'Active', @ActorUserId, @NowUtc, 0);
        END

        INSERT INTO dbo.Bookings
            (BookingId, HotelId, UserId, CustomerId, PrimaryGuestId, BookingNumber,
             BookingType, BookingSourceId, CorporateCustomerId, TravelAgentId, SourceReferenceNumber,
             CheckInDate, CheckOutDate, BookingStatus, Adults, Children, Infants, TotalRooms,
             BaseAmount, GstAmount, TotalAmount, CurrencyCode, RoomCharges, ExtraAdultAmount, ExtraChildAmount,
             ExtraBedAmount, DiscountAmount, TaxAmount, GrandTotalAmount, SubTotalAmount, AdvanceRequiredAmount,
             AmountPaid, PaidAmount, BalanceAmount, RefundDueAmount, PromoCodeId, PromoCode,
             CancellationPolicyId, NoShowPolicyId, ExpectedArrivalTime, SpecialRequest, PaymentOption,
             PaymentStatus, HoldExpiresOnUtc, ConfirmedOnUtc, CheckedInOnUtc, Remarks,
             CreatedAt, CreatedBy, CreatedOnUtc, IsDeleted)
        VALUES
            (@BookingId, @HotelId, COALESCE(@ActorUserId, @CustomerId), @CustomerId, NULL, @BookingNumber,
             @BookingType, @BookingSourceId, @CorporateCustomerId, @TravelAgentId, @SourceReferenceNumber,
             @CheckIn, @CheckOut, @BookingStatus, @Adults, @Children, @Infants, @TotalRooms,
             @SubTotalAmount, @TaxAmount, @GrandTotalAmount, @CurrencyCode, @RoomCharges, @ExtraAdultAmount, @ExtraChildAmount,
             @ExtraBedAmount, @DiscountAmount, @TaxAmount, @GrandTotalAmount, @SubTotalAmount, @AdvanceRequiredAmount,
             @PaidAmount, @PaidAmount, @EffectiveBalanceAmount, 0, @PromoCodeId, @PromoCode,
             @CancellationPolicyId, @NoShowPolicyId, @ExpectedArrivalTime, COALESCE(@SpecialRequest, @SpecialRequests), @PaymentOption,
             @PaymentStatus, CASE WHEN @BookingStatus = 'Hold' THEN @HoldExpiresOnUtc ELSE NULL END,
             CASE WHEN @BookingStatus IN ('Confirmed', 'CheckedIn') THEN @NowUtc ELSE NULL END,
             CASE WHEN @BookingStatus = 'CheckedIn' THEN @NowUtc ELSE NULL END,
             @Remarks, @NowUtc, @ActorUserId, @NowUtc, 0);

        DECLARE @LineMap TABLE (LineNumber INT NOT NULL PRIMARY KEY, BookingRoomLineId UNIQUEIDENTIFIER NOT NULL);
        INSERT INTO @LineMap (LineNumber, BookingRoomLineId)
        SELECT LineNumber, NEWID()
        FROM @RoomLines;

        INSERT INTO dbo.BookingRoomLines
            (BookingRoomLineId, Id, BookingId, HotelId, LineNumber, RoomTypeId, RatePlanId,
             RoomTypeNameSnapshot, RatePlanNameSnapshot, RoomId, Rooms, NumberOfRooms, Adults, Children,
             ExtraBeds, ExtraBedRequired, ExtraBedCount, RoomPreference,
             BaseAmount, ExtraAdultAmount, ExtraChildAmount, ExtraBedAmount, DiscountAmount, TaxAmount,
             LineTotalAmount, LineStatus, CreatedBy, CreatedOnUtc)
        SELECT lm.BookingRoomLineId, lm.BookingRoomLineId, @BookingId, @HotelId, rl.LineNumber, rl.RoomTypeId, rl.RatePlanId,
               rl.RoomTypeNameSnapshot, rl.RatePlanNameSnapshot, @AssignedRoomId, rl.NumberOfRooms, rl.NumberOfRooms, rl.Adults, rl.Children,
               rl.ExtraBedCount, rl.ExtraBedRequired, rl.ExtraBedCount, rl.RoomPreference,
               rl.BaseAmount, rl.ExtraAdultAmount, rl.ExtraChildAmount, rl.ExtraBedAmount, rl.DiscountAmount, rl.TaxAmount,
               rl.LineTotalAmount, 'Active', @ActorUserId, @NowUtc
        FROM @RoomLines rl
        INNER JOIN @LineMap lm ON lm.LineNumber = rl.LineNumber;

        INSERT INTO dbo.BookingDailyRates
            (BookingDailyRateId, Id, BookingId, BookingRoomLineId, RateDate, StayDate,
             BaseRate, RoomCharge, RoomRate, ExtraAdultAmount, ExtraChildAmount, ExtraBedAmount,
             ExtraAdultRate, ExtraChildRate, ExtraBedRate, DiscountAmount, TaxProfileId,
             TaxPercentage, TaxAmount, TotalAmount, CreatedOnUtc)
        SELECT NEWID(), NEWID(), @BookingId, lm.BookingRoomLineId, dr.StayDate, dr.StayDate,
               dr.RoomRate, dr.RoomRate, dr.RoomRate, dr.ExtraAdultRate, dr.ExtraChildRate, dr.ExtraBedRate,
               dr.ExtraAdultRate, dr.ExtraChildRate, dr.ExtraBedRate, dr.DiscountAmount, dr.TaxProfileId,
               dr.TaxPercentage, dr.TaxAmount, dr.TotalAmount, @NowUtc
        FROM @DailyRates dr
        INNER JOIN @LineMap lm ON lm.LineNumber = dr.LineNumber
        WHERE dr.StayDate >= @CheckIn AND dr.StayDate < @CheckOut;

        DECLARE @GuestMap TABLE
        (
            GuestInputId INT NOT NULL PRIMARY KEY,
            GuestId UNIQUEIDENTIFIER NOT NULL,
            RoomLineNumber INT NULL,
            IsPrimaryGuest BIT NOT NULL
        );

        INSERT INTO @GuestMap (GuestInputId, GuestId, RoomLineNumber, IsPrimaryGuest)
        SELECT GuestInputId, COALESCE(GuestId, NEWID()), RoomLineNumber, IsPrimaryGuest
        FROM @Guests;

        INSERT INTO dbo.Guests
            (GuestId, HotelId, OwnerId, GuestCategoryId, FirstName, LastName, Age, Gender, DateOfBirth,
             Phone, MobileNumber, Email, IdProofType, IdProofNumber, Nationality, AddressLine, City,
             State, Country, PostalCode, IsVip, IsBlacklisted, Preferences, Remarks,
             Status, CreatedBy, CreatedOnUtc, IsDeleted)
        SELECT gm.GuestId, @HotelId, @OwnerId, g.GuestCategoryId, g.FirstName, g.LastName, g.AgeAtCheckIn, g.Gender, g.DateOfBirth,
               g.MobileNumber, g.MobileNumber, g.Email, NULL, NULL, g.Nationality, g.AddressLine, g.City,
               g.State, g.Country, g.PostalCode, g.IsVip, 0, g.Preferences, g.Remarks,
               'Active', @ActorUserId, @NowUtc, 0
        FROM @Guests g
        INNER JOIN @GuestMap gm ON gm.GuestInputId = g.GuestInputId
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Guests existing WITH (UPDLOCK, HOLDLOCK) WHERE existing.GuestId = gm.GuestId);

        INSERT INTO dbo.GuestDocuments
            (Id, GuestId, DocumentTypeId, DocumentNumber, IssuingCountry, IssueDate, ExpiryDate,
             FileName, FileUrl, FileStoragePath, IsVerified, VerifiedBy, VerifiedOnUtc,
             Status, CreatedBy, CreatedOnUtc, IsDeleted)
        SELECT NEWID(), COALESCE(gm.GuestId, gd.GuestId), gd.DocumentTypeId, gd.DocumentNumber, gd.IssuingCountry, gd.IssueDate, gd.ExpiryDate,
               gd.FileName, gd.FileUrl, gd.FileStoragePath, gd.IsVerified, gd.VerifiedBy, gd.VerifiedOnUtc,
               'Active', @ActorUserId, @NowUtc, 0
        FROM @GuestDocuments gd
        LEFT JOIN @GuestMap gm ON gm.GuestInputId = gd.GuestInputId
        WHERE COALESCE(gm.GuestId, gd.GuestId) IS NOT NULL;

        INSERT INTO dbo.BookingGuests
            (BookingGuestId, Id, BookingId, BookingRoomLineId, GuestId, GuestTypeId,
             IsPrimary, IsPrimaryGuest, IsBooker, IsPayer, AgeAtCheckIn, IdentityVerified,
             Status, CreatedBy, CreatedOnUtc)
        SELECT NEWID(), NEWID(), @BookingId, lm.BookingRoomLineId, gm.GuestId, g.GuestTypeId,
               g.IsPrimaryGuest, g.IsPrimaryGuest, g.IsBooker, g.IsPayer, g.AgeAtCheckIn, g.IdentityVerified,
               'Active', @ActorUserId, @NowUtc
        FROM @Guests g
        INNER JOIN @GuestMap gm ON gm.GuestInputId = g.GuestInputId
        LEFT JOIN @LineMap lm ON lm.LineNumber = COALESCE(g.RoomLineNumber, 1);

        SELECT TOP (1) @PrimaryGuestId = GuestId
        FROM @GuestMap
        WHERE IsPrimaryGuest = 1;

        UPDATE dbo.Bookings
        SET PrimaryGuestId = @PrimaryGuestId
        WHERE BookingId = @BookingId;

        IF @AssignedRoomId IS NOT NULL AND @BookingStatus IN ('Confirmed', 'CheckedIn')
        BEGIN
            SELECT TOP (1) @AssignedRoomLineId = BookingRoomLineId
            FROM @LineMap
            ORDER BY LineNumber;

            SET @AssignedGuestId = @PrimaryGuestId;
            SET @AssignmentStatus = CASE WHEN @BookingStatus = 'CheckedIn' THEN 'CheckedIn' ELSE 'Assigned' END;

            IF OBJECT_ID(N'dbo.BookingRoomAssignments', N'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.BookingRoomAssignments
                    (Id, BookingId, BookingRoomLineId, HotelId, RoomId, GuestId,
                     AssignedFromDate, AssignedToDate, AssignmentStatus, AssignedOnUtc, AssignedBy,
                     Remarks, CreatedBy, CreatedOnUtc)
                VALUES
                    (NEWID(), @BookingId, @AssignedRoomLineId, @HotelId, @AssignedRoomId, @AssignedGuestId,
                     @CheckIn, @CheckOut, @AssignmentStatus, @NowUtc, @ActorUserId,
                     CASE WHEN @BookingStatus = 'CheckedIn' THEN 'Walk-in checked in' ELSE 'Walk-in room assigned' END,
                     @ActorUserId, @NowUtc);
            END

            IF @BookingStatus = 'CheckedIn' AND OBJECT_ID(N'dbo.Rooms', N'U') IS NOT NULL
            BEGIN
                UPDATE dbo.Rooms WITH (UPDLOCK, HOLDLOCK)
                SET OccupancyStatus = 'Occupied',
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = @NowUtc
                WHERE RoomId = @AssignedRoomId
                  AND HotelId = @HotelId
                  AND OccupancyStatus = @PreviousOccupancyStatus
                  AND HousekeepingStatus = @PreviousHousekeepingStatus
                  AND MaintenanceStatus = @PreviousMaintenanceStatus
                  AND OperationalStatus = @PreviousOperationalStatus
                  AND IsAvailableForBooking = @PreviousIsAvailableForBooking
                  AND IsDeleted = 0;

                IF @@ROWCOUNT <> 1
                    THROW 51034, 'Selected room status changed before check-in could be completed.', 1;

                IF OBJECT_ID(N'dbo.RoomStatusHistory', N'U') IS NOT NULL
                BEGIN
                    INSERT INTO dbo.RoomStatusHistory
                        (Id, RoomId, PreviousOccupancyStatus, NewOccupancyStatus,
                         PreviousHousekeepingStatus, NewHousekeepingStatus,
                         PreviousMaintenanceStatus, NewMaintenanceStatus,
                         PreviousOperationalStatus, NewOperationalStatus,
                         PreviousIsAvailableForBooking, NewIsAvailableForBooking,
                         EffectiveFrom, EffectiveTo, Reason, OverrideAllowed, CreatedBy, CreatedOnUtc, CorrelationId)
                    VALUES
                        (NEWID(), @AssignedRoomId, @PreviousOccupancyStatus, 'Occupied',
                         @PreviousHousekeepingStatus, @PreviousHousekeepingStatus,
                         @PreviousMaintenanceStatus, @PreviousMaintenanceStatus,
                         @PreviousOperationalStatus, @PreviousOperationalStatus,
                         @PreviousIsAvailableForBooking, @PreviousIsAvailableForBooking,
                         @CheckIn, @CheckOut, 'Walk-in check-in', 0, @ActorUserId, @NowUtc, CONVERT(NVARCHAR(50), @BookingId));
                END
            END
        END

        INSERT INTO dbo.BookingPayments
            (BookingPaymentId, Id, BookingId, HotelId, PaymentMethodId, PaymentType, PaymentDirection,
             PaymentStatus, Amount, PaymentAmount, CurrencyCode, PaymentMode, ReceiptNumber,
             TransactionReference, GatewayTransactionId, PaidOnUtc, Remarks, CreatedBy, CreatedOnUtc)
        SELECT NEWID(), NEWID(), @BookingId, @HotelId, p.PaymentMethodId, p.PaymentType, p.PaymentDirection,
               CASE WHEN p.PaymentStatus IN ('Paid', 'Partial', 'PartiallyPaid', 'Success') THEN 'Success'
                    WHEN p.PaymentStatus IN ('Unpaid', 'Pending') THEN 'Pending'
                    ELSE p.PaymentStatus END,
               p.PaymentAmount, p.PaymentAmount, p.CurrencyCode, p.PaymentMode, p.ReceiptNumber,
               p.TransactionReference, p.GatewayTransactionId, COALESCE(p.PaidOnUtc, @NowUtc), p.Remarks, @ActorUserId, @NowUtc
        FROM @Payments p
        WHERE p.PaymentAmount > 0;

        IF @BookingStatus <> 'Draft'
        BEGIN
            UPDATE ri WITH (UPDLOCK, HOLDLOCK)
            SET BookedRooms = ri.BookedRooms + req.RequiredRooms,
                ModifiedBy = @ActorUserId,
                ModifiedOnUtc = @NowUtc
            FROM dbo.RoomInventories ri
            INNER JOIN @RequiredInventory req
                ON req.RoomTypeId = ri.RoomTypeId
               AND req.InventoryDate = ri.InventoryDate
            WHERE ri.HotelId = @HotelId
              AND ri.InventoryDate >= @CheckIn
              AND ri.InventoryDate < @CheckOut;

            IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @RequiredInventory)
                THROW 51002, 'Failed to reserve all requested inventory dates.', 1;
        END

        INSERT INTO dbo.BookingStatusHistories
            (BookingStatusHistoryId, Id, BookingId, FromStatus, ToStatus, OldStatus, NewStatus,
             ChangedOnUtc, ChangedBy, Remarks, Reason, SourceAction)
        VALUES
            (NEWID(), NEWID(), @BookingId, NULL, @BookingStatus, NULL, @BookingStatus,
             @NowUtc, @ActorUserId, COALESCE(@Remarks, 'Reservation created'), 'Reservation created', @BookingAction);

        SET @CreatedBookingId = @BookingId;
        SET @CustomerIdOut = @CustomerId;
        SET @PrimaryGuestIdOut = @PrimaryGuestId;
        SET @BookingStatusOut = @BookingStatus;
        SET @PaymentStatusOut = @PaymentStatus;
        SET @PaidAmountOut = @PaidAmount;
        SET @BalanceAmountOut = @EffectiveBalanceAmount;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

USE [master]
GO
ALTER DATABASE [AtithiSuite_V1] SET  READ_WRITE 
GO


IF OBJECT_ID(N'dbo.RoomMoveHistories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoomMoveHistories
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomMoveHistories_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        OldRoomAssignmentId UNIQUEIDENTIFIER NOT NULL,
        NewRoomAssignmentId UNIQUEIDENTIFIER NOT NULL,
        OldRoomId UNIQUEIDENTIFIER NOT NULL,
        NewRoomId UNIQUEIDENTIFIER NOT NULL,
        OldRoomTypeId UNIQUEIDENTIFIER NOT NULL,
        NewRoomTypeId UNIQUEIDENTIFIER NOT NULL,
        MoveReason NVARCHAR(100) NOT NULL,
        MoveRemarks NVARCHAR(1000) NULL,
        MovedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomMoveHistories_MovedOnUtc DEFAULT SYSUTCDATETIME(),
        MovedBy UNIQUEIDENTIFIER NOT NULL,
        OldRoomStatusAfterMove NVARCHAR(100) NOT NULL,
        NewRoomStatusAfterMove NVARCHAR(100) NOT NULL,
        RateDifferenceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomMoveHistories_RateDifference DEFAULT 0,
        ChargeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomMoveHistories_Charge DEFAULT 0,
        RefundAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomMoveHistories_Refund DEFAULT 0,
        NotifyHousekeeping BIT NOT NULL CONSTRAINT DF_RoomMoveHistories_NotifyHousekeeping DEFAULT 1,
        MarkOldRoomDirty BIT NOT NULL CONSTRAINT DF_RoomMoveHistories_MarkOldRoomDirty DEFAULT 1,
        CreateMaintenanceRequest BIT NOT NULL CONSTRAINT DF_RoomMoveHistories_CreateMaintenance DEFAULT 0,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomMoveHistories_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_RoomMoveHistories PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_RoomMoveHistories_Amounts CHECK (RateDifferenceAmount >= 0 AND ChargeAmount >= 0 AND RefundAmount >= 0)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMoveHistories_Booking_MovedOn' AND object_id = OBJECT_ID(N'dbo.RoomMoveHistories'))
    CREATE INDEX IX_RoomMoveHistories_Booking_MovedOn ON dbo.RoomMoveHistories (BookingId, MovedOnUtc DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMoveHistories_Hotel_MovedOn' AND object_id = OBJECT_ID(N'dbo.RoomMoveHistories'))
    CREATE INDEX IX_RoomMoveHistories_Hotel_MovedOn ON dbo.RoomMoveHistories (HotelId, MovedOnUtc DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMoveHistories_OldRoom' AND object_id = OBJECT_ID(N'dbo.RoomMoveHistories'))
    CREATE INDEX IX_RoomMoveHistories_OldRoom ON dbo.RoomMoveHistories (OldRoomId, MovedOnUtc DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMoveHistories_NewRoom' AND object_id = OBJECT_ID(N'dbo.RoomMoveHistories'))
    CREATE INDEX IX_RoomMoveHistories_NewRoom ON dbo.RoomMoveHistories (NewRoomId, MovedOnUtc DESC);
GO

USE [AtithiSuite_V1]
GO

IF OBJECT_ID(N'dbo.ChargeTypes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChargeTypes
    (
        Id INT IDENTITY(1,1) NOT NULL,
        ChargeTypeCode NVARCHAR(30) NOT NULL,
        ChargeTypeName NVARCHAR(100) NOT NULL,
        ChargeCategory NVARCHAR(50) NOT NULL,
        DefaultTaxProfileId INT NULL,
        DefaultRate DECIMAL(18,2) NULL,
        IsTaxable BIT NOT NULL CONSTRAINT DF_ChargeTypes_IsTaxable DEFAULT 1,
        AllowManualRate BIT NOT NULL CONSTRAINT DF_ChargeTypes_AllowManualRate DEFAULT 1,
        RequiresQuantity BIT NOT NULL CONSTRAINT DF_ChargeTypes_RequiresQuantity DEFAULT 1,
        IsRefundable BIT NOT NULL CONSTRAINT DF_ChargeTypes_IsRefundable DEFAULT 0,
        DisplayOrder INT NOT NULL CONSTRAINT DF_ChargeTypes_DisplayOrder DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_ChargeTypes_Status DEFAULT 'Active',
        Description NVARCHAR(500) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_ChargeTypes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_ChargeTypes PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UQ_ChargeTypes_Code UNIQUE (ChargeTypeCode),
        CONSTRAINT CK_ChargeTypes_Category CHECK (ChargeCategory IN ('Room','FoodAndBeverage','Laundry','MiniBar','Transport','Spa','Parking','Damage','Service','Adjustment','Other')),
        CONSTRAINT CK_ChargeTypes_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChargeTypes_Category_Status' AND object_id = OBJECT_ID(N'dbo.ChargeTypes'))
    CREATE INDEX IX_ChargeTypes_Category_Status ON dbo.ChargeTypes (ChargeCategory, Status);
GO
MERGE dbo.ChargeTypes AS target
USING (VALUES
    (N'ROOM_SERVICE', N'Room Service', N'Service', 1),
    (N'RESTAURANT', N'Restaurant', N'FoodAndBeverage', 2),
    (N'LAUNDRY', N'Laundry', N'Laundry', 3),
    (N'MINIBAR', N'Mini Bar', N'MiniBar', 4),
    (N'SPA', N'Spa', N'Spa', 5),
    (N'AIRPORT_PICKUP', N'Airport Pickup', N'Transport', 6),
    (N'AIRPORT_DROP', N'Airport Drop', N'Transport', 7),
    (N'EXTRA_BED', N'Extra Bed', N'Room', 8),
    (N'LATE_CHECKOUT', N'Late Checkout', N'Room', 9),
    (N'EARLY_CHECKIN', N'Early Check-in', N'Room', 10),
    (N'PARKING', N'Parking', N'Parking', 11),
    (N'ROOM_DAMAGE', N'Room Damage', N'Damage', 12),
    (N'TELEPHONE', N'Telephone', N'Service', 13),
    (N'MISC', N'Miscellaneous', N'Other', 99)
) AS source (ChargeTypeCode, ChargeTypeName, ChargeCategory, DisplayOrder)
ON target.ChargeTypeCode = source.ChargeTypeCode
WHEN NOT MATCHED THEN
    INSERT (ChargeTypeCode, ChargeTypeName, ChargeCategory, DisplayOrder, Status)
    VALUES (source.ChargeTypeCode, source.ChargeTypeName, source.ChargeCategory, source.DisplayOrder, N'Active');
GO

IF OBJECT_ID(N'dbo.GuestFolios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GuestFolios
    (
        FolioId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_GuestFolios_FolioId DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        PrimaryGuestId UNIQUEIDENTIFIER NULL,
        FolioNumber NVARCHAR(50) NOT NULL,
        FolioType NVARCHAR(30) NOT NULL CONSTRAINT DF_GuestFolios_FolioType DEFAULT 'Main',
        BillingName NVARCHAR(250) NULL,
        CurrencyCode CHAR(3) NOT NULL,
        OpenedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_GuestFolios_OpenedOnUtc DEFAULT SYSUTCDATETIME(),
        ClosedOnUtc DATETIME2(7) NULL,
        TotalRoomChargeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalRoomChargeAmount DEFAULT 0,
        TotalExtraChargeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalExtraChargeAmount DEFAULT 0,
        TotalTaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalTaxAmount DEFAULT 0,
        TotalDiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalDiscountAmount DEFAULT 0,
        TotalChargeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalChargeAmount DEFAULT 0,
        TotalPaymentAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalPaymentAmount DEFAULT 0,
        BalanceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_BalanceAmount DEFAULT 0,
        FolioStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_GuestFolios_FolioStatus DEFAULT 'Open',
        Remarks NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_GuestFolios_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_GuestFolios PRIMARY KEY CLUSTERED (FolioId),
        CONSTRAINT CK_GuestFolios_FolioType CHECK (FolioType IN ('Main','Guest','Company','Extras')),
        CONSTRAINT CK_GuestFolios_Status CHECK (FolioStatus IN ('Open','Closed','Voided','Transferred')),
        CONSTRAINT CK_GuestFolios_Amounts CHECK (TotalRoomChargeAmount >= 0 AND TotalExtraChargeAmount >= 0 AND TotalTaxAmount >= 0 AND TotalDiscountAmount >= 0 AND TotalChargeAmount >= 0 AND TotalPaymentAmount >= 0 AND BalanceAmount >= 0)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_GuestFolios_Hotel_FolioNumber' AND object_id = OBJECT_ID(N'dbo.GuestFolios'))
    CREATE UNIQUE INDEX UX_GuestFolios_Hotel_FolioNumber ON dbo.GuestFolios (HotelId, FolioNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_GuestFolios_Booking_Main_Open' AND object_id = OBJECT_ID(N'dbo.GuestFolios'))
    CREATE UNIQUE INDEX UX_GuestFolios_Booking_Main_Open ON dbo.GuestFolios (BookingId) WHERE FolioType = 'Main' AND FolioStatus = 'Open';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestFolios_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.GuestFolios'))
    CREATE INDEX IX_GuestFolios_Hotel_Status ON dbo.GuestFolios (HotelId, FolioStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestFolios_BookingId' AND object_id = OBJECT_ID(N'dbo.GuestFolios'))
    CREATE INDEX IX_GuestFolios_BookingId ON dbo.GuestFolios (BookingId);
GO

IF OBJECT_ID(N'dbo.FolioCharges', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FolioCharges
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_FolioCharges_Id DEFAULT NEWSEQUENTIALID(),
        FolioId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        ChargeTypeId INT NOT NULL,
        TaxProfileId INT NULL,
        ChargeDateUtc DATETIME2(7) NOT NULL CONSTRAINT DF_FolioCharges_ChargeDateUtc DEFAULT SYSUTCDATETIME(),
        ServiceDate DATE NULL,
        Description NVARCHAR(500) NOT NULL,
        Quantity DECIMAL(10,2) NOT NULL CONSTRAINT DF_FolioCharges_Quantity DEFAULT 1,
        UnitAmount DECIMAL(18,2) NOT NULL,
        GrossAmount DECIMAL(18,2) NOT NULL,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_FolioCharges_DiscountAmount DEFAULT 0,
        TaxPercentage DECIMAL(7,4) NOT NULL CONSTRAINT DF_FolioCharges_TaxPercentage DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_FolioCharges_TaxAmount DEFAULT 0,
        NetAmount DECIMAL(18,2) NOT NULL,
        ChargeSource NVARCHAR(30) NOT NULL CONSTRAINT DF_FolioCharges_ChargeSource DEFAULT 'Manual',
        SourceReferenceNumber NVARCHAR(100) NULL,
        ChargeStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_FolioCharges_ChargeStatus DEFAULT 'Posted',
        ParentChargeId UNIQUEIDENTIFIER NULL,
        VoidReason NVARCHAR(500) NULL,
        VoidedBy UNIQUEIDENTIFIER NULL,
        VoidedOnUtc DATETIME2(7) NULL,
        PostedBy UNIQUEIDENTIFIER NULL,
        PostedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_FolioCharges_PostedOnUtc DEFAULT SYSUTCDATETIME(),
        Remarks NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_FolioCharges_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_FolioCharges PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_FolioCharges_GuestFolios FOREIGN KEY (FolioId) REFERENCES dbo.GuestFolios (FolioId),
        CONSTRAINT FK_FolioCharges_ChargeTypes FOREIGN KEY (ChargeTypeId) REFERENCES dbo.ChargeTypes (Id),
        CONSTRAINT FK_FolioCharges_ParentCharge FOREIGN KEY (ParentChargeId) REFERENCES dbo.FolioCharges (Id),
        CONSTRAINT CK_FolioCharges_Amounts CHECK (Quantity > 0 AND UnitAmount >= 0 AND GrossAmount >= 0 AND DiscountAmount >= 0 AND TaxPercentage >= 0 AND TaxAmount >= 0 AND NetAmount >= 0),
        CONSTRAINT CK_FolioCharges_Source CHECK (ChargeSource IN ('Manual','POS','Laundry','MiniBar','Restaurant','RoomService','Spa','Transport','System','NightAudit')),
        CONSTRAINT CK_FolioCharges_Status CHECK (ChargeStatus IN ('Posted','Voided','Reversed','Transferred'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FolioCharges_FolioId' AND object_id = OBJECT_ID(N'dbo.FolioCharges'))
    CREATE INDEX IX_FolioCharges_FolioId ON dbo.FolioCharges (FolioId, ChargeStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FolioCharges_BookingId' AND object_id = OBJECT_ID(N'dbo.FolioCharges'))
    CREATE INDEX IX_FolioCharges_BookingId ON dbo.FolioCharges (BookingId, ChargeStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FolioCharges_Hotel_Date' AND object_id = OBJECT_ID(N'dbo.FolioCharges'))
    CREATE INDEX IX_FolioCharges_Hotel_Date ON dbo.FolioCharges (HotelId, ChargeDateUtc, ChargeStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FolioCharges_ChargeType' AND object_id = OBJECT_ID(N'dbo.FolioCharges'))
    CREATE INDEX IX_FolioCharges_ChargeType ON dbo.FolioCharges (ChargeTypeId, ChargeStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FolioCharges_SourceReference' AND object_id = OBJECT_ID(N'dbo.FolioCharges'))
    CREATE INDEX IX_FolioCharges_SourceReference ON dbo.FolioCharges (SourceReferenceNumber) WHERE SourceReferenceNumber IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.HousekeepingTasks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HousekeepingTasks
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HousekeepingTasks_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NULL,
        CheckOutRecordId UNIQUEIDENTIFIER NULL,
        TaskNumber NVARCHAR(50) NOT NULL,
        TaskType NVARCHAR(30) NOT NULL,
        Priority NVARCHAR(20) NOT NULL CONSTRAINT DF_HousekeepingTasks_Priority DEFAULT 'Normal',
        TaskStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_HousekeepingTasks_TaskStatus DEFAULT 'Pending',
        AssignedTo UNIQUEIDENTIFIER NULL,
        AssignedBy UNIQUEIDENTIFIER NULL,
        AssignedOnUtc DATETIME2(7) NULL,
        ScheduledDate DATE NULL,
        StartedOnUtc DATETIME2(7) NULL,
        CompletedOnUtc DATETIME2(7) NULL,
        InspectedBy UNIQUEIDENTIFIER NULL,
        InspectedOnUtc DATETIME2(7) NULL,
        FailureReason NVARCHAR(500) NULL,
        Remarks NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HousekeepingTasks_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_HousekeepingTasks PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_HousekeepingTasks_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_HousekeepingTasks_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT FK_HousekeepingTasks_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT FK_HousekeepingTasks_CheckOutRecords FOREIGN KEY (CheckOutRecordId) REFERENCES dbo.CheckOutRecords (Id),
        CONSTRAINT FK_HousekeepingTasks_AssignedTo FOREIGN KEY (AssignedTo) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_HousekeepingTasks_AssignedBy FOREIGN KEY (AssignedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_HousekeepingTasks_InspectedBy FOREIGN KEY (InspectedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_HousekeepingTasks_TaskType CHECK (TaskType IN ('CheckoutCleaning','StayoverCleaning','DeepCleaning','Inspection','ReCleaning','ManualCleaning')),
        CONSTRAINT CK_HousekeepingTasks_Priority CHECK (Priority IN ('Low','Normal','High','Urgent')),
        CONSTRAINT CK_HousekeepingTasks_Status CHECK (TaskStatus IN ('Pending','Assigned','InProgress','Completed','InspectionPending','Inspected','FailedInspection','Cancelled'))
    );
END
GO
IF OBJECT_ID(N'dbo.HousekeepingTasks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_HousekeepingTasks_Hotel_TaskNumber' AND object_id = OBJECT_ID(N'dbo.HousekeepingTasks'))
    CREATE UNIQUE INDEX UX_HousekeepingTasks_Hotel_TaskNumber ON dbo.HousekeepingTasks (HotelId, TaskNumber);
GO
IF OBJECT_ID(N'dbo.HousekeepingTasks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HousekeepingTasks_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.HousekeepingTasks'))
    CREATE INDEX IX_HousekeepingTasks_Hotel_Status ON dbo.HousekeepingTasks (HotelId, TaskStatus, ScheduledDate);
GO
IF OBJECT_ID(N'dbo.HousekeepingTasks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HousekeepingTasks_Room' AND object_id = OBJECT_ID(N'dbo.HousekeepingTasks'))
    CREATE INDEX IX_HousekeepingTasks_Room ON dbo.HousekeepingTasks (RoomId, TaskStatus);
GO
IF OBJECT_ID(N'dbo.HousekeepingTasks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HousekeepingTasks_AssignedTo' AND object_id = OBJECT_ID(N'dbo.HousekeepingTasks'))
    CREATE INDEX IX_HousekeepingTasks_AssignedTo ON dbo.HousekeepingTasks (AssignedTo, TaskStatus, ScheduledDate);
GO

IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MaintenanceRequests
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_MaintenanceRequests_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        RequestNumber NVARCHAR(50) NOT NULL,
        IssueType NVARCHAR(50) NOT NULL,
        Priority NVARCHAR(20) NOT NULL CONSTRAINT DF_MaintenanceRequests_Priority DEFAULT 'Normal',
        Description NVARCHAR(1000) NOT NULL,
        ReportedBy UNIQUEIDENTIFIER NULL,
        ReportedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_MaintenanceRequests_ReportedOnUtc DEFAULT SYSUTCDATETIME(),
        AssignedTo UNIQUEIDENTIFIER NULL,
        AssignedBy UNIQUEIDENTIFIER NULL,
        AssignedOnUtc DATETIME2(7) NULL,
        StartedOnUtc DATETIME2(7) NULL,
        CompletedOnUtc DATETIME2(7) NULL,
        ExpectedCompletionOnUtc DATETIME2(7) NULL,
        ResolutionRemarks NVARCHAR(1000) NULL,
        RequestStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_MaintenanceRequests_RequestStatus DEFAULT 'Open',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_MaintenanceRequests_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_MaintenanceRequests PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MaintenanceRequests_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_MaintenanceRequests_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT FK_MaintenanceRequests_ReportedBy FOREIGN KEY (ReportedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_MaintenanceRequests_AssignedTo FOREIGN KEY (AssignedTo) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_MaintenanceRequests_AssignedBy FOREIGN KEY (AssignedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_MaintenanceRequests_Priority CHECK (Priority IN ('Low','Normal','High','Urgent')),
        CONSTRAINT CK_MaintenanceRequests_Status CHECK (RequestStatus IN ('Open','Assigned','InProgress','Completed','Cancelled','Reopened'))
    );
END
GO
IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MaintenanceRequests_Hotel_RequestNumber' AND object_id = OBJECT_ID(N'dbo.MaintenanceRequests'))
    CREATE UNIQUE INDEX UX_MaintenanceRequests_Hotel_RequestNumber ON dbo.MaintenanceRequests (HotelId, RequestNumber);
GO
IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceRequests_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.MaintenanceRequests'))
    CREATE INDEX IX_MaintenanceRequests_Hotel_Status ON dbo.MaintenanceRequests (HotelId, RequestStatus, Priority);
GO
IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceRequests_Room' AND object_id = OBJECT_ID(N'dbo.MaintenanceRequests'))
    CREATE INDEX IX_MaintenanceRequests_Room ON dbo.MaintenanceRequests (RoomId, RequestStatus);
GO
IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceRequests_AssignedTo' AND object_id = OBJECT_ID(N'dbo.MaintenanceRequests'))
    CREATE INDEX IX_MaintenanceRequests_AssignedTo ON dbo.MaintenanceRequests (AssignedTo, RequestStatus);
GO

IF OBJECT_ID(N'dbo.RoomMaintenanceBlocks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoomMaintenanceBlocks
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomMaintenanceBlocks_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        MaintenanceRequestId UNIQUEIDENTIFIER NULL,
        BlockType NVARCHAR(30) NOT NULL,
        Reason NVARCHAR(250) NOT NULL,
        FromDate DATE NOT NULL,
        ToDate DATE NOT NULL,
        FromDateTime DATETIME2(7) NULL,
        ToDateTime DATETIME2(7) NULL,
        Description NVARCHAR(1000) NULL,
        BlockStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_RoomMaintenanceBlocks_BlockStatus DEFAULT 'Active',
        ReleasedOnUtc DATETIME2(7) NULL,
        ReleasedBy UNIQUEIDENTIFIER NULL,
        ReleaseRemarks NVARCHAR(500) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomMaintenanceBlocks_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_RoomMaintenanceBlocks PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_RoomMaintenanceBlocks_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_RoomMaintenanceBlocks_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT FK_RoomMaintenanceBlocks_MaintenanceRequests FOREIGN KEY (MaintenanceRequestId) REFERENCES dbo.MaintenanceRequests (Id),
        CONSTRAINT FK_RoomMaintenanceBlocks_ReleasedBy FOREIGN KEY (ReleasedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_RoomMaintenanceBlocks_Dates CHECK (ToDate > FromDate),
        CONSTRAINT CK_RoomMaintenanceBlocks_Type CHECK (BlockType IN ('OutOfService','OutOfOrder','Maintenance','Renovation','DeepCleaning','OwnerBlocked')),
        CONSTRAINT CK_RoomMaintenanceBlocks_Status CHECK (BlockStatus IN ('Active','Released','Cancelled','Expired'))
    );
END
GO
IF OBJECT_ID(N'dbo.RoomMaintenanceBlocks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMaintenanceBlocks_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.RoomMaintenanceBlocks'))
    CREATE INDEX IX_RoomMaintenanceBlocks_Hotel_Status ON dbo.RoomMaintenanceBlocks (HotelId, BlockStatus, FromDate, ToDate);
GO
IF OBJECT_ID(N'dbo.RoomMaintenanceBlocks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMaintenanceBlocks_Room_Dates' AND object_id = OBJECT_ID(N'dbo.RoomMaintenanceBlocks'))
    CREATE INDEX IX_RoomMaintenanceBlocks_Room_Dates ON dbo.RoomMaintenanceBlocks (RoomId, FromDate, ToDate, BlockStatus);
GO
IF OBJECT_ID(N'dbo.RoomMaintenanceBlocks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMaintenanceBlocks_MaintenanceRequest' AND object_id = OBJECT_ID(N'dbo.RoomMaintenanceBlocks'))
    CREATE INDEX IX_RoomMaintenanceBlocks_MaintenanceRequest ON dbo.RoomMaintenanceBlocks (MaintenanceRequestId);
GO

IF OBJECT_ID(N'dbo.RoomStatusHistory', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.RoomStatusHistory', 'HotelId') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD HotelId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'StatusCategory') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD StatusCategory NVARCHAR(40) NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'OldStatus') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD OldStatus NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'NewStatus') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD NewStatus NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'Remarks') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD Remarks NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'SourceTransactionType') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD SourceTransactionType NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'SourceTransactionId') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD SourceTransactionId UNIQUEIDENTIFIER NULL;
END
GO
IF OBJECT_ID(N'dbo.Rooms', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Rooms_HousekeepingBoard' AND object_id = OBJECT_ID(N'dbo.Rooms'))
    CREATE INDEX IX_Rooms_HousekeepingBoard ON dbo.Rooms (HotelId, OccupancyStatus, HousekeepingStatus, MaintenanceStatus, OperationalStatus, RoomTypeId, FloorId);
GO
IF OBJECT_ID(N'dbo.RoomStatusHistory', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomStatusHistories_RoomId' AND object_id = OBJECT_ID(N'dbo.RoomStatusHistory'))
    CREATE INDEX IX_RoomStatusHistories_RoomId ON dbo.RoomStatusHistory (RoomId, CreatedOnUtc DESC);
GO

/* Notification Module extension
   The notification schema, compatibility columns, seed templates, and stored
   procedures are maintained in:
   src/AtithiSuite.Infrastructure/Persistence/Sql/Communication/notification-module-stored-procedures.sql

   Include that script after this base schema when provisioning or refreshing
   an environment for Communication / Notifications.
*/
