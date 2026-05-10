/*
    AtithiSuite - seed data for hotel_booking_master_tables.sql

    Run after database/hotel_booking_master_tables.sql.
    The script is idempotent and seeds every table created by the master schema.

    Demo users are for local/dev validation only. Change passwords before using
    this data outside a development database.
*/

USE [AtithiSuite_V1];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Today DATE = CONVERT(DATE, SYSUTCDATETIME());

    DECLARE @AdminId UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';
    DECLARE @OwnerId UNIQUEIDENTIFIER = '22222222-2222-2222-2222-222222222222';
    DECLARE @CustomerId UNIQUEIDENTIFIER = '33333333-3333-3333-3333-333333333333';
    DECLARE @StaffId UNIQUEIDENTIFIER = '44444444-4444-4444-4444-444444444444';

    DECLARE @HotelId UNIQUEIDENTIFIER = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa';
    DECLARE @DeluxeRoomTypeId UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000000101';
    DECLARE @SuiteRoomTypeId UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000000102';
    DECLARE @StandardRoomTypeId UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000000103';
    DECLARE @Room101Id UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000001101';
    DECLARE @Room102Id UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000001102';
    DECLARE @Room201Id UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000001201';
    DECLARE @Room301Id UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000001301';
    DECLARE @FlexRatePlanId UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000002101';
    DECLARE @BreakfastRatePlanId UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000002102';
    DECLARE @PromoStayMoreId UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000003101';
    DECLARE @PromoWeekendId UNIQUEIDENTIFIER = 'aaaaaaaa-0000-0000-0000-000000003102';
    DECLARE @BookingId UNIQUEIDENTIFIER = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';
    DECLARE @PaymentId UNIQUEIDENTIFIER = 'cccccccc-cccc-cccc-cccc-cccccccccccc';
    DECLARE @ReviewId UNIQUEIDENTIFIER = 'dddddddd-dddd-dddd-dddd-dddddddddddd';
    DECLARE @ImportBatchId UNIQUEIDENTIFIER = 'eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee';

    /* ========================================================
       Auth / users
       ======================================================== */

    INSERT INTO dbo.Roles (RoleId, RoleName)
    SELECT v.RoleId, v.RoleName
    FROM (VALUES
        (1, N'Admin'),
        (2, N'Owner'),
        (3, N'Customer'),
        (4, N'Staff')
    ) AS v(RoleId, RoleName)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.RoleId = v.RoleId);

    INSERT INTO dbo.Users (UserId, FirstName, LastName, Email, PasswordHash, Phone, IsActive)
    SELECT v.UserId, v.FirstName, v.LastName, v.Email, v.PasswordHash, v.Phone, v.IsActive
    FROM (VALUES
        (@AdminId, N'Admin', N'AtithiSuite', N'admin@atithisuite.com', N'$2a$12$/woW/mLj4dI6J8YRT9PSEekIW4r.6ng9bkpchQE4gxNKS9L6Gi1gq', N'+91-90000-00001', CONVERT(BIT, 1)),
        (@OwnerId, N'Sharvil', N'Owner', N'owner@atithisuite.com', N'$2a$12$aGymqgGmv3UGG6g2pLkms.m.B3eeIMxKauk4vnxnunYk47lMMohsu', N'+91-90000-00002', CONVERT(BIT, 1)),
        (@CustomerId, N'Rahul', N'Customer', N'customer@atithisuite.com', N'$2a$12$Kq9FfCVqnZgE7E.ptHpJceSyP78M4cTEDrocj9ReVT6ZWt8VpoKii', N'+91-90000-00003', CONVERT(BIT, 1)),
        (@StaffId, N'Anita', N'Desk', N'staff@atithisuite.com', N'$2a$12$Kq9FfCVqnZgE7E.ptHpJceSyP78M4cTEDrocj9ReVT6ZWt8VpoKii', N'+91-90000-00004', CONVERT(BIT, 1))
    ) AS v(UserId, FirstName, LastName, Email, PasswordHash, Phone, IsActive)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.Email = v.Email);

    INSERT INTO dbo.UserRoles (UserId, RoleId)
    SELECT v.UserId, v.RoleId
    FROM (VALUES
        (@AdminId, 1),
        (@OwnerId, 2),
        (@CustomerId, 3),
        (@StaffId, 4)
    ) AS v(UserId, RoleId)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.UserRoles ur WHERE ur.UserId = v.UserId AND ur.RoleId = v.RoleId
    );

    INSERT INTO dbo.RefreshTokens (RefreshTokenId, UserId, Token, ExpiresAt, CreatedAt, RevokedAt, ReplacedBy)
    SELECT v.RefreshTokenId, v.UserId, v.Token, v.ExpiresAt, v.CreatedAt, v.RevokedAt, v.ReplacedBy
    FROM (VALUES
        ('10000000-0000-0000-0000-000000000001', @AdminId, N'seed-admin-refresh-token-expired', DATEADD(DAY, -1, SYSUTCDATETIME()), DATEADD(DAY, -8, SYSUTCDATETIME()), DATEADD(DAY, -2, SYSUTCDATETIME()), NULL),
        ('10000000-0000-0000-0000-000000000002', @OwnerId, N'seed-owner-refresh-token-expired', DATEADD(DAY, -1, SYSUTCDATETIME()), DATEADD(DAY, -8, SYSUTCDATETIME()), DATEADD(DAY, -2, SYSUTCDATETIME()), NULL)
    ) AS v(RefreshTokenId, UserId, Token, ExpiresAt, CreatedAt, RevokedAt, ReplacedBy)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.RefreshTokens rt WHERE rt.Token = v.Token);

    /* ========================================================
       Global lookup and master data
       ======================================================== */

    INSERT INTO dbo.PropertyTypes (PropertyTypeCode, PropertyTypeName, Description, DisplayOrder, Status)
    SELECT v.PropertyTypeCode, v.PropertyTypeName, v.Description, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'HOTEL', N'Hotel', N'Full-service hotel property', 1, N'Active'),
        (N'RESORT', N'Resort', N'Leisure resort property', 2, N'Active'),
        (N'BOUTIQUE', N'Boutique Hotel', N'Small premium boutique property', 3, N'Active'),
        (N'SERVICED_APT', N'Serviced Apartment', N'Apartment-style serviced accommodation', 4, N'Active'),
        (N'HOMESTAY', N'Homestay', N'Homestay or guest house property', 5, N'Active')
    ) AS v(PropertyTypeCode, PropertyTypeName, Description, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.PropertyTypes pt WHERE pt.PropertyTypeCode = v.PropertyTypeCode);

    INSERT INTO dbo.Currencies (CurrencyCode, CurrencyName, Symbol, DecimalPlaces, Status)
    SELECT v.CurrencyCode, v.CurrencyName, v.Symbol, v.DecimalPlaces, v.Status
    FROM (VALUES
        (N'INR', N'Indian Rupee', N'Rs', 2, N'Active'),
        (N'USD', N'US Dollar', N'$', 2, N'Active'),
        (N'EUR', N'Euro', N'EUR', 2, N'Active'),
        (N'GBP', N'British Pound', N'GBP', 2, N'Active')
    ) AS v(CurrencyCode, CurrencyName, Symbol, DecimalPlaces, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Currencies c WHERE c.CurrencyCode = v.CurrencyCode);

    INSERT INTO dbo.TimeZones (TimeZoneCode, DisplayName, UtcOffset, Status)
    SELECT v.TimeZoneCode, v.DisplayName, v.UtcOffset, v.Status
    FROM (VALUES
        (N'Asia/Kolkata', N'India Standard Time', N'+05:30', N'Active'),
        (N'UTC', N'Coordinated Universal Time', N'+00:00', N'Active'),
        (N'America/New_York', N'Eastern Time', N'-05:00', N'Active'),
        (N'Europe/London', N'United Kingdom Time', N'+00:00', N'Active')
    ) AS v(TimeZoneCode, DisplayName, UtcOffset, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.TimeZones tz WHERE tz.TimeZoneCode = v.TimeZoneCode);

    INSERT INTO dbo.PaymentMethods (PaymentMethodCode, PaymentMethodName, RequiresReferenceNumber, IsOnline, DisplayOrder, Status)
    SELECT v.PaymentMethodCode, v.PaymentMethodName, v.RequiresReferenceNumber, v.IsOnline, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'CASH', N'Cash', CONVERT(BIT, 0), CONVERT(BIT, 0), 1, N'Active'),
        (N'CARD', N'Credit/Debit Card', CONVERT(BIT, 1), CONVERT(BIT, 0), 2, N'Active'),
        (N'UPI', N'UPI', CONVERT(BIT, 1), CONVERT(BIT, 1), 3, N'Active'),
        (N'NETBANKING', N'Net Banking', CONVERT(BIT, 1), CONVERT(BIT, 1), 4, N'Active'),
        (N'WALLET', N'Digital Wallet', CONVERT(BIT, 1), CONVERT(BIT, 1), 5, N'Active')
    ) AS v(PaymentMethodCode, PaymentMethodName, RequiresReferenceNumber, IsOnline, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.PaymentMethods pm WHERE pm.PaymentMethodCode = v.PaymentMethodCode);

    INSERT INTO dbo.TaxProfiles (TaxProfileCode, TaxProfileName, TaxPercentage, TaxType, EffectiveFrom, EffectiveTo, ApplicableOn, DisplayOrder, Status)
    SELECT v.TaxProfileCode, v.TaxProfileName, v.TaxPercentage, v.TaxType, v.EffectiveFrom, v.EffectiveTo, v.ApplicableOn, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'GST_12', N'GST 12%', CONVERT(DECIMAL(7,4), 12.0000), N'GST', CONVERT(DATE, '2024-01-01'), NULL, N'RoomAmount', 1, N'Active'),
        (N'GST_18', N'GST 18%', CONVERT(DECIMAL(7,4), 18.0000), N'GST', CONVERT(DATE, '2024-01-01'), NULL, N'RoomAmount', 2, N'Active'),
        (N'GST_EXEMPT', N'GST Exempt', CONVERT(DECIMAL(7,4), 0.0000), N'GST', CONVERT(DATE, '2024-01-01'), NULL, N'RoomAmount', 3, N'Active')
    ) AS v(TaxProfileCode, TaxProfileName, TaxPercentage, TaxType, EffectiveFrom, EffectiveTo, ApplicableOn, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.TaxProfiles tp WHERE tp.TaxProfileCode = v.TaxProfileCode);

    INSERT INTO dbo.CancellationPolicies
        (PolicyCode, PolicyName, PolicyType, Description, FreeCancellationBeforeHours, CancellationChargeType,
         CancellationChargeValue, NoShowChargeType, NoShowChargeValue, RefundAllowed, DisplayOrder, Status)
    SELECT v.PolicyCode, v.PolicyName, v.PolicyType, v.Description, v.FreeCancellationBeforeHours, v.CancellationChargeType,
           v.CancellationChargeValue, v.NoShowChargeType, v.NoShowChargeValue, v.RefundAllowed, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'STD_24H', N'Standard 24 Hour Cancellation', N'Both', N'Free cancellation until 24 hours before check-in.', 24, N'Percentage', CONVERT(DECIMAL(18,2), 50.00), N'Percentage', CONVERT(DECIMAL(18,2), 100.00), CONVERT(BIT, 1), 1, N'Active'),
        (N'FLEX_6H', N'Flexible 6 Hour Cancellation', N'Both', N'Free cancellation until 6 hours before check-in.', 6, N'Percentage', CONVERT(DECIMAL(18,2), 25.00), N'Percentage', CONVERT(DECIMAL(18,2), 50.00), CONVERT(BIT, 1), 2, N'Active'),
        (N'NON_REF', N'Non Refundable', N'Both', N'Booking amount is non-refundable.', 0, N'Percentage', CONVERT(DECIMAL(18,2), 100.00), N'Percentage', CONVERT(DECIMAL(18,2), 100.00), CONVERT(BIT, 0), 3, N'Active')
    ) AS v(PolicyCode, PolicyName, PolicyType, Description, FreeCancellationBeforeHours, CancellationChargeType, CancellationChargeValue, NoShowChargeType, NoShowChargeValue, RefundAllowed, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.CancellationPolicies cp WHERE cp.PolicyCode = v.PolicyCode);

    UPDATE dbo.TaxProfiles
    SET ApplicableOn = N'RoomAmount'
    WHERE ApplicableOn IS NULL;

    UPDATE dbo.TaxProfiles
    SET DisplayOrder = 0
    WHERE DisplayOrder IS NULL;

    UPDATE dbo.CancellationPolicies
    SET PolicyType = N'Both'
    WHERE PolicyType IS NULL;

    UPDATE dbo.CancellationPolicies
    SET DisplayOrder = 0
    WHERE DisplayOrder IS NULL;

    INSERT INTO dbo.BedTypes (BedTypeCode, BedTypeName, Description, DisplayOrder, Status)
    SELECT v.BedTypeCode, v.BedTypeName, v.Description, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'SINGLE', N'Single Bed', N'One single bed', 1, N'Active'),
        (N'TWIN', N'Twin Beds', N'Two single beds', 2, N'Active'),
        (N'QUEEN', N'Queen Bed', N'One queen bed', 3, N'Active'),
        (N'KING', N'King Bed', N'One king bed', 4, N'Active'),
        (N'KING_SOFA', N'King Bed with Sofa', N'One king bed with sofa seating', 5, N'Active')
    ) AS v(BedTypeCode, BedTypeName, Description, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.BedTypes bt WHERE bt.BedTypeCode = v.BedTypeCode);

    INSERT INTO dbo.RoomViewTypes (ViewTypeCode, ViewTypeName, Description, DisplayOrder, Status)
    SELECT v.ViewTypeCode, v.ViewTypeName, v.Description, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'CITY', N'City View', N'Room faces the city skyline', 1, N'Active'),
        (N'GARDEN', N'Garden View', N'Room overlooks garden area', 2, N'Active'),
        (N'POOL', N'Pool View', N'Room overlooks pool area', 3, N'Active'),
        (N'SEA', N'Sea View', N'Room faces the sea or waterfront', 4, N'Active')
    ) AS v(ViewTypeCode, ViewTypeName, Description, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.RoomViewTypes rvt WHERE rvt.ViewTypeCode = v.ViewTypeCode);

    INSERT INTO dbo.MealPlans (MealPlanCode, MealPlanName, Description, DisplayOrder, Status)
    SELECT v.MealPlanCode, v.MealPlanName, v.Description, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'EP', N'European Plan', N'Room only', 1, N'Active'),
        (N'CP', N'Continental Plan', N'Room with breakfast', 2, N'Active'),
        (N'MAP', N'Modified American Plan', N'Room with breakfast and one major meal', 3, N'Active')
    ) AS v(MealPlanCode, MealPlanName, Description, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.MealPlans mp WHERE mp.MealPlanCode = v.MealPlanCode);

    INSERT INTO dbo.BookingSources
        (BookingSourceCode, BookingSourceName, SourceType, CommissionApplicable, DefaultCommissionType,
         DefaultCommissionValue, ExternalSourceCode, DisplayOrder, Status)
    SELECT v.BookingSourceCode, v.BookingSourceName, v.SourceType, v.CommissionApplicable, v.DefaultCommissionType,
           v.DefaultCommissionValue, v.ExternalSourceCode, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'WEBSITE', N'Website', N'Website', CONVERT(BIT, 0), N'None', CONVERT(DECIMAL(18,2), 0.00), N'WEB', 1, N'Active'),
        (N'MOBILE_APP', N'Mobile App', N'Mobile', CONVERT(BIT, 0), N'None', CONVERT(DECIMAL(18,2), 0.00), N'MOBILE', 2, N'Active'),
        (N'FRONT_DESK', N'Front Desk', N'Direct', CONVERT(BIT, 0), N'None', CONVERT(DECIMAL(18,2), 0.00), N'FD', 3, N'Active'),
        (N'PHONE', N'Phone Booking', N'Direct', CONVERT(BIT, 0), N'None', CONVERT(DECIMAL(18,2), 0.00), N'PHONE', 4, N'Active'),
        (N'WALK_IN', N'Walk-in', N'Direct', CONVERT(BIT, 0), N'None', CONVERT(DECIMAL(18,2), 0.00), N'WALKIN', 5, N'Active'),
        (N'OTA', N'OTA', N'OTA', CONVERT(BIT, 1), N'Percentage', CONVERT(DECIMAL(18,2), 15.00), N'OTA', 6, N'Active'),
        (N'TRAVEL_AGENT', N'Travel Agent', N'Agent', CONVERT(BIT, 1), N'Percentage', CONVERT(DECIMAL(18,2), 10.00), N'AGENT', 7, N'Active'),
        (N'CORPORATE', N'Corporate', N'Corporate', CONVERT(BIT, 0), N'None', CONVERT(DECIMAL(18,2), 0.00), N'CORP', 8, N'Active')
    ) AS v(BookingSourceCode, BookingSourceName, SourceType, CommissionApplicable, DefaultCommissionType,
           DefaultCommissionValue, ExternalSourceCode, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.BookingSources bs WHERE bs.BookingSourceCode = v.BookingSourceCode);

    INSERT INTO dbo.CustomerTypes (CustomerTypeCode, CustomerTypeName, Description, DisplayOrder, Status)
    SELECT v.CustomerTypeCode, v.CustomerTypeName, v.Description, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'INDIVIDUAL', N'Individual', N'Individual guest or customer', 1, N'Active'),
        (N'CORPORATE', N'Corporate', N'Company account guest', 2, N'Active'),
        (N'TRAVEL_AGENT', N'Travel Agent', N'Guest routed through a travel agent', 3, N'Active'),
        (N'OTA', N'OTA', N'Online travel agency customer', 4, N'Active'),
        (N'WALK_IN', N'Walk-in', N'Walk-in customer', 5, N'Active'),
        (N'STAFF_BOOKING', N'Staff Booking', N'Staff-managed booking', 6, N'Active'),
        (N'RETAIL', N'Retail Customer', N'Individual guest booking directly', 1, N'Active'),
        (N'AGENT', N'Agent Customer', N'Guest routed through travel agent', 3, N'Active')
    ) AS v(CustomerTypeCode, CustomerTypeName, Description, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.CustomerTypes ct WHERE ct.CustomerTypeCode = v.CustomerTypeCode);

    INSERT INTO dbo.GuestTypes (GuestTypeCode, GuestTypeName, Description, DisplayOrder, Status)
    SELECT v.GuestTypeCode, v.GuestTypeName, v.Description, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'PRIMARY_ADULT', N'Primary Adult', N'Lead adult guest for the reservation', 1, N'Active'),
        (N'ADULT', N'Adult', N'Adult guest', 2, N'Active'),
        (N'CHILD', N'Child', N'Child guest', 3, N'Active'),
        (N'INFANT', N'Infant', N'Infant guest', 4, N'Active'),
        (N'SENIOR_CITIZEN', N'Senior Citizen', N'Senior citizen guest', 5, N'Active')
    ) AS v(GuestTypeCode, GuestTypeName, Description, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.GuestTypes gt WHERE gt.GuestTypeCode = v.GuestTypeCode);

    INSERT INTO dbo.GuestCategories (GuestCategoryCode, GuestCategoryName, Description, DisplayOrder, Status)
    SELECT v.GuestCategoryCode, v.GuestCategoryName, v.Description, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'REGULAR', N'Regular', N'Regular guest', 1, N'Active'),
        (N'VIP', N'VIP', N'VIP guest', 2, N'Active'),
        (N'CORPORATE', N'Corporate', N'Corporate guest', 3, N'Active'),
        (N'OTA', N'OTA', N'Online travel agency guest', 4, N'Active'),
        (N'REPEAT', N'Repeat', N'Repeat guest', 5, N'Active'),
        (N'LOYALTY', N'Loyalty', N'Loyalty program guest', 6, N'Active'),
        (N'BLACKLISTED', N'Blacklisted', N'Blacklisted guest', 7, N'Inactive'),
        (N'PRIMARY', N'Primary Guest', N'Lead guest for the reservation', 8, N'Active'),
        (N'ACCOMPANYING', N'Accompanying Guest', N'Additional guest under same reservation', 9, N'Active'),
        (N'VISITOR', N'Visitor', N'Non-staying visitor', 10, N'Active')
    ) AS v(GuestCategoryCode, GuestCategoryName, Description, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.GuestCategories gc WHERE gc.GuestCategoryCode = v.GuestCategoryCode);

    INSERT INTO dbo.DocumentTypes (DocumentTypeCode, DocumentTypeName, Country, IsMandatory, DisplayOrder, Status)
    SELECT v.DocumentTypeCode, v.DocumentTypeName, v.Country, v.IsMandatory, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'AADHAAR', N'Aadhaar', N'India', CONVERT(BIT, 1), 1, N'Active'),
        (N'PASSPORT', N'Passport', NULL, CONVERT(BIT, 0), 2, N'Active'),
        (N'DRIVING_LICENSE', N'Driving License', N'India', CONVERT(BIT, 0), 3, N'Active'),
        (N'VOTER_ID', N'Voter ID', N'India', CONVERT(BIT, 0), 4, N'Active'),
        (N'NATIONAL_ID', N'National ID', NULL, CONVERT(BIT, 0), 5, N'Active'),
        (N'PAN', N'PAN Card', N'India', CONVERT(BIT, 0), 6, N'Active')
    ) AS v(DocumentTypeCode, DocumentTypeName, Country, IsMandatory, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.DocumentTypes dt WHERE dt.DocumentTypeCode = v.DocumentTypeCode);

    /* ========================================================
       Amenity catalog
       ======================================================== */

    INSERT INTO dbo.AmenityCategories (CategoryCode, CategoryName, Description, DisplayOrder, Status)
    SELECT v.CategoryCode, v.CategoryName, v.Description, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'GENERAL', N'General', N'General property amenities', 1, N'Active'),
        (N'INTERNET', N'Internet', N'Connectivity amenities', 2, N'Active'),
        (N'FOOD', N'Food and Beverage', N'Dining and beverage services', 3, N'Active'),
        (N'WELLNESS', N'Wellness', N'Health, recreation, and spa amenities', 4, N'Active'),
        (N'ROOM', N'Room Facility', N'Room-level facilities', 5, N'Active'),
        (N'BATHROOM', N'Bathroom', N'Bathroom facilities', 6, N'Active'),
        (N'PARKING', N'Parking', N'Parking and vehicle services', 7, N'Active'),
        (N'TRANSPORT', N'Transport', N'Transport and pickup services', 8, N'Active'),
        (N'ENTERTAINMENT', N'Entertainment', N'In-room entertainment amenities', 9, N'Active')
    ) AS v(CategoryCode, CategoryName, Description, DisplayOrder, Status)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.AmenityCategories ac WHERE ac.CategoryCode = v.CategoryCode);

    INSERT INTO dbo.Amenities
        (AmenityCode, AmenityName, AmenityCategoryId, AmenityLevel, Icon, Description,
         IsChargeable, DefaultChargeAmount, DisplayOrder, Status)
    SELECT v.AmenityCode, v.AmenityName, ac.Id, v.AmenityLevel, v.Icon, v.Description,
           v.IsChargeable, v.DefaultChargeAmount, v.DisplayOrder, v.Status
    FROM (VALUES
        (N'WIFI', N'Free Wi-Fi', N'INTERNET', N'Both', N'wifi', N'Complimentary wireless internet access', CONVERT(BIT, 0), NULL, 1, N'Active'),
        (N'PARKING', N'Free Parking', N'PARKING', N'Hotel', N'parking-circle', N'Complimentary guest parking', CONVERT(BIT, 0), NULL, 2, N'Active'),
        (N'POOL', N'Swimming Pool', N'WELLNESS', N'Hotel', N'waves', N'Outdoor swimming pool', CONVERT(BIT, 0), NULL, 3, N'Active'),
        (N'GYM', N'Gym', N'WELLNESS', N'Hotel', N'dumbbell', N'Fitness center access', CONVERT(BIT, 0), NULL, 4, N'Active'),
        (N'SPA', N'Spa', N'WELLNESS', N'Hotel', N'sparkles', N'Paid spa services', CONVERT(BIT, 1), CONVERT(DECIMAL(18,2), 1500.00), 5, N'Active'),
        (N'RESTAURANT', N'Restaurant', N'FOOD', N'Hotel', N'utensils', N'On-site restaurant', CONVERT(BIT, 0), NULL, 6, N'Active'),
        (N'AIRPORT_PICKUP', N'Airport Pickup', N'TRANSPORT', N'Hotel', N'bus', N'Paid airport pickup service', CONVERT(BIT, 1), CONVERT(DECIMAL(18,2), 1200.00), 7, N'Active'),
        (N'AC', N'Air Conditioning', N'ROOM', N'RoomType', N'snowflake', N'Room air conditioning', CONVERT(BIT, 0), NULL, 8, N'Active'),
        (N'TV', N'Television', N'ENTERTAINMENT', N'RoomType', N'tv', N'In-room television', CONVERT(BIT, 0), NULL, 9, N'Active'),
        (N'MINIBAR', N'Mini Bar', N'ROOM', N'RoomType', N'wine', N'Chargeable mini bar', CONVERT(BIT, 1), CONVERT(DECIMAL(18,2), 500.00), 10, N'Active'),
        (N'BATHTUB', N'Bathtub', N'BATHROOM', N'RoomType', N'bath', N'Bathroom bathtub', CONVERT(BIT, 0), NULL, 11, N'Active'),
        (N'BALCONY', N'Balcony', N'ROOM', N'RoomType', N'door-open', N'Private room balcony', CONVERT(BIT, 0), NULL, 12, N'Active'),
        (N'SEA_VIEW', N'Sea View', N'ROOM', N'RoomType', N'waves', N'Sea-facing view', CONVERT(BIT, 0), NULL, 13, N'Active')
    ) AS v(AmenityCode, AmenityName, CategoryCode, AmenityLevel, Icon, Description, IsChargeable, DefaultChargeAmount, DisplayOrder, Status)
    INNER JOIN dbo.AmenityCategories ac ON ac.CategoryCode = v.CategoryCode
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Amenities a WHERE a.AmenityCode = v.AmenityCode);

    /* ========================================================
       Hotel and property configuration
       ======================================================== */

    DECLARE @PropertyTypeId INT = (SELECT TOP (1) Id FROM dbo.PropertyTypes WHERE PropertyTypeCode = N'HOTEL');
    DECLARE @TimeZoneId INT = (SELECT TOP (1) Id FROM dbo.TimeZones WHERE TimeZoneCode = N'Asia/Kolkata');
    DECLARE @PaymentMethodId INT = (SELECT TOP (1) Id FROM dbo.PaymentMethods WHERE PaymentMethodCode = N'UPI');
    DECLARE @TaxProfileId INT = (SELECT TOP (1) Id FROM dbo.TaxProfiles WHERE TaxProfileCode = N'GST_12');
    DECLARE @CancellationPolicyId INT = (SELECT TOP (1) Id FROM dbo.CancellationPolicies WHERE PolicyCode = N'STD_24H');
    DECLARE @NoShowPolicyId INT = (SELECT TOP (1) Id FROM dbo.CancellationPolicies WHERE PolicyCode = N'NON_REF');

    IF NOT EXISTS (SELECT 1 FROM dbo.Hotels WHERE HotelCode = N'HTL001')
    BEGIN
        INSERT INTO dbo.Hotels
            (HotelId, OwnerId, HotelCode, HotelName, LegalName, PropertyTypeId, Description,
             StarRating, EstablishedYear, DefaultCurrencyCode, TimeZoneId, DefaultLanguageCode,
             Status, IsDefaultHotel, DisplayOrder, Remarks, IsActive, CreatedBy)
        VALUES
            (@HotelId, @OwnerId, N'HTL001', N'Sunshine Grand Hotel', N'Sunshine Grand Hospitality Pvt Ltd',
             @PropertyTypeId, N'A modern business hotel with comfortable rooms, restaurant, and event facilities.',
             4, 2016, N'INR', @TimeZoneId, N'en-IN', N'Active', 1, 1, N'Seed sample hotel', 1, @OwnerId);
    END;

    INSERT INTO dbo.HotelAddresses
        (HotelId, AddressType, AddressLine1, AddressLine2, Landmark, City, State, Country,
         PostalCode, Latitude, Longitude, MapUrl, IsPrimary, Status, CreatedBy)
    SELECT v.HotelId, v.AddressType, v.AddressLine1, v.AddressLine2, v.Landmark, v.City, v.State, v.Country,
           v.PostalCode, v.Latitude, v.Longitude, v.MapUrl, v.IsPrimary, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, N'Physical', N'Plot 21, MG Road', N'Near Central Mall', N'Central Mall', N'Pune', N'Maharashtra', N'India', N'411001', CONVERT(DECIMAL(10,7), 18.5204300), CONVERT(DECIMAL(10,7), 73.8567430), N'https://maps.google.com/?q=18.52043,73.856743', CONVERT(BIT, 1), N'Active', @OwnerId),
        (@HotelId, N'Billing', N'Sunshine Grand Hospitality Pvt Ltd', N'Finance Office, MG Road', N'Central Mall', N'Pune', N'Maharashtra', N'India', N'411001', NULL, NULL, NULL, CONVERT(BIT, 0), N'Active', @OwnerId)
    ) AS v(HotelId, AddressType, AddressLine1, AddressLine2, Landmark, City, State, Country, PostalCode, Latitude, Longitude, MapUrl, IsPrimary, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.HotelAddresses ha WHERE ha.HotelId = v.HotelId AND ha.AddressType = v.AddressType AND ha.IsDeleted = 0
    );

    INSERT INTO dbo.HotelContacts
        (HotelId, ContactType, ContactValue, ContactPersonName, Department, IsPrimary, IsVerified, DisplayOrder, Status, CreatedBy)
    SELECT v.HotelId, v.ContactType, v.ContactValue, v.ContactPersonName, v.Department, v.IsPrimary, v.IsVerified, v.DisplayOrder, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, N'PrimaryPhone', N'+91-20-4000-1000', N'Front Desk', N'Reception', CONVERT(BIT, 1), CONVERT(BIT, 1), 1, N'Active', @OwnerId),
        (@HotelId, N'WhatsApp', N'+91-98765-43210', N'Reservation Desk', N'Reservations', CONVERT(BIT, 0), CONVERT(BIT, 1), 2, N'Active', @OwnerId),
        (@HotelId, N'PrimaryEmail', N'info@sunshinehotel.com', N'Front Desk', N'Reception', CONVERT(BIT, 1), CONVERT(BIT, 1), 3, N'Active', @OwnerId),
        (@HotelId, N'ReservationEmail', N'reservations@sunshinehotel.com', N'Reservation Desk', N'Reservations', CONVERT(BIT, 0), CONVERT(BIT, 1), 4, N'Active', @OwnerId),
        (@HotelId, N'SupportEmail', N'support@sunshinehotel.com', N'Support Desk', N'Support', CONVERT(BIT, 0), CONVERT(BIT, 1), 5, N'Active', @OwnerId),
        (@HotelId, N'Website', N'https://www.sunshinehotel.com', NULL, N'Marketing', CONVERT(BIT, 0), CONVERT(BIT, 1), 6, N'Active', @OwnerId),
        (@HotelId, N'ManagerMobile', N'+91-90000-11000', N'Amit Sharma', N'Management', CONVERT(BIT, 0), CONVERT(BIT, 1), 7, N'Active', @OwnerId)
    ) AS v(HotelId, ContactType, ContactValue, ContactPersonName, Department, IsPrimary, IsVerified, DisplayOrder, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.HotelContacts hc WHERE hc.HotelId = v.HotelId AND hc.ContactType = v.ContactType AND hc.ContactValue = v.ContactValue AND hc.IsDeleted = 0
    );

    INSERT INTO dbo.HotelTaxRegistrations
        (HotelId, TaxRegistrationType, TaxRegistrationNumber, BusinessIdType, BusinessIdNumber,
         LegalBillingName, PlaceOfSupply, StateCode, EffectiveFrom, IsDefault, Status, CreatedBy)
    SELECT v.HotelId, v.TaxRegistrationType, v.TaxRegistrationNumber, v.BusinessIdType, v.BusinessIdNumber,
           v.LegalBillingName, v.PlaceOfSupply, v.StateCode, v.EffectiveFrom, v.IsDefault, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, N'GST', N'27ABCDE1234F1Z5', N'PAN', N'ABCDE1234F', N'Sunshine Grand Hospitality Pvt Ltd', N'Maharashtra', N'27', CONVERT(DATE, '2024-01-01'), CONVERT(BIT, 1), N'Active', @OwnerId),
        (@HotelId, N'FSSAI', N'10019022001234', NULL, NULL, N'Sunshine Grand Hospitality Pvt Ltd', N'Maharashtra', N'27', CONVERT(DATE, '2024-01-01'), CONVERT(BIT, 0), N'Active', @OwnerId)
    ) AS v(HotelId, TaxRegistrationType, TaxRegistrationNumber, BusinessIdType, BusinessIdNumber, LegalBillingName, PlaceOfSupply, StateCode, EffectiveFrom, IsDefault, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.HotelTaxRegistrations htr
        WHERE htr.HotelId = v.HotelId AND htr.TaxRegistrationType = v.TaxRegistrationType AND htr.TaxRegistrationNumber = v.TaxRegistrationNumber AND htr.IsDeleted = 0
    );

    IF NOT EXISTS (SELECT 1 FROM dbo.HotelOperationalSettings WHERE HotelId = @HotelId)
    BEGIN
        INSERT INTO dbo.HotelOperationalSettings
            (HotelId, DefaultCheckInTime, DefaultCheckoutTime, EarlyCheckInAllowed, LateCheckoutAllowed,
             MinimumBookingNights, MaximumBookingNights, AdvanceBookingDays, SameDayBookingAllowed,
             AutoRoomAssignment, OverbookingAllowed, HousekeepingRequiredBeforeCheckIn, DefaultRoomStatusOnCheckout,
             Status, CreatedBy)
        VALUES
            (@HotelId, '14:00', '11:00', 1, 1, 1, 30, 365, 1, 1, 0, 1, N'Dirty', N'Active', @OwnerId);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.HotelBookingPolicySettings WHERE HotelId = @HotelId)
    BEGIN
        INSERT INTO dbo.HotelBookingPolicySettings
            (HotelId, IdProofRequired, IdProofRequiredAt, MinimumGuestAge, ChildrenAllowed, ChildAgeLimit,
             PetsAllowed, SmokingAllowed, UnmarriedCouplesAllowed, LocalIdAllowed, DefaultCancellationPolicyId,
             DefaultNoShowPolicyId, TermsAndConditions, PrivacyPolicyText, Status, CreatedBy)
        VALUES
            (@HotelId, 1, N'Both', 18, 1, 12, 0, 0, 1, 1, @CancellationPolicyId, @NoShowPolicyId,
             N'Guests must present valid government ID at check-in.',
             N'Guest data is used only for booking, billing, and statutory compliance.',
             N'Active', @OwnerId);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.HotelBillingSettings WHERE HotelId = @HotelId)
    BEGIN
        INSERT INTO dbo.HotelBillingSettings
            (HotelId, DefaultPaymentMethodId, TaxApplicable, DefaultTaxProfileId, AdvancePaymentRequired,
             DefaultAdvancePercentage, AllowPayAtHotel, AllowOnlinePayment, AllowPartialPayment,
             InvoiceFooterText, ReceiptFooterText, Status, CreatedBy)
        VALUES
            (@HotelId, @PaymentMethodId, 1, @TaxProfileId, 1, 25.00, 1, 1, 1,
             N'Thank you for choosing Sunshine Grand Hotel.', N'We appreciate your stay.', N'Active', @OwnerId);
    END;

    INSERT INTO dbo.HotelNumberSequences
        (HotelId, SequenceType, Prefix, Suffix, StartingNumber, CurrentNumber, NumberLength,
         ResetFrequency, LastResetDate, FormatPreview, Status, CreatedBy)
    SELECT v.HotelId, v.SequenceType, v.Prefix, v.Suffix, v.StartingNumber, v.CurrentNumber, v.NumberLength,
           v.ResetFrequency, v.LastResetDate, v.FormatPreview, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, N'Booking', N'BK', NULL, CONVERT(BIGINT, 1), CONVERT(BIGINT, 100), 6, N'Yearly', CONVERT(DATE, '2026-01-01'), N'BK-2026-000100', N'Active', @OwnerId),
        (@HotelId, N'Invoice', N'INV', NULL, CONVERT(BIGINT, 1), CONVERT(BIGINT, 100), 6, N'Yearly', CONVERT(DATE, '2026-01-01'), N'INV-2026-000100', N'Active', @OwnerId),
        (@HotelId, N'Receipt', N'RCT', NULL, CONVERT(BIGINT, 1), CONVERT(BIGINT, 100), 6, N'Yearly', CONVERT(DATE, '2026-01-01'), N'RCT-2026-000100', N'Active', @OwnerId),
        (@HotelId, N'Guest', N'GST', NULL, CONVERT(BIGINT, 1), CONVERT(BIGINT, 100), 6, N'Never', NULL, N'GST-000100', N'Active', @OwnerId)
    ) AS v(HotelId, SequenceType, Prefix, Suffix, StartingNumber, CurrentNumber, NumberLength, ResetFrequency, LastResetDate, FormatPreview, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.HotelNumberSequences hns WHERE hns.HotelId = v.HotelId AND hns.SequenceType = v.SequenceType
    );

    INSERT INTO dbo.HotelMediaAssets
        (HotelId, AssetType, FileName, FileUrl, FileStoragePath, ContentType, FileSizeInBytes,
         AltText, DisplayOrder, IsPrimary, Status, CreatedBy)
    SELECT v.HotelId, v.AssetType, v.FileName, v.FileUrl, v.FileStoragePath, v.ContentType, v.FileSizeInBytes,
           v.AltText, v.DisplayOrder, v.IsPrimary, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, N'HotelLogo', N'logo.png', N'/uploads/hotels/htl001/logo.png', N'hotels/htl001/logo.png', N'image/png', CONVERT(BIGINT, 24576), N'Sunshine Grand Hotel logo', 1, CONVERT(BIT, 1), N'Active', @OwnerId),
        (@HotelId, N'HeaderImage', N'header.jpg', N'/uploads/hotels/htl001/header.jpg', N'hotels/htl001/header.jpg', N'image/jpeg', CONVERT(BIGINT, 204800), N'Sunshine Grand Hotel exterior', 2, CONVERT(BIT, 1), N'Active', @OwnerId)
    ) AS v(HotelId, AssetType, FileName, FileUrl, FileStoragePath, ContentType, FileSizeInBytes, AltText, DisplayOrder, IsPrimary, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.HotelMediaAssets hma WHERE hma.HotelId = v.HotelId AND hma.FileName = v.FileName AND hma.IsDeleted = 0
    );

    IF NOT EXISTS (SELECT 1 FROM dbo.HotelNotificationSettings WHERE HotelId = @HotelId)
    BEGIN
        INSERT INTO dbo.HotelNotificationSettings
            (HotelId, SendBookingConfirmationEmail, SendBookingConfirmationSms, SendBookingConfirmationWhatsApp,
             SendCheckInReminder, SendCheckoutReminder, SendCancellationNotification,
             SenderEmailName, ReplyToEmail, SmsSenderId, WhatsAppBusinessNumber, Status, CreatedBy)
        VALUES
            (@HotelId, 1, 1, 1, 1, 1, 1, N'Sunshine Grand Hotel', N'reservations@sunshinehotel.com',
             N'SUNHTL', N'+91-98765-43210', N'Active', @OwnerId);
    END;

    INSERT INTO dbo.HotelIntegrationSettings
        (HotelId, IntegrationType, ProviderName, ExternalHotelCode, ApiBaseUrl, ApiKeyReference,
         SecretReference, WebhookUrl, Environment, IsEnabled, Status, CreatedBy)
    SELECT v.HotelId, v.IntegrationType, v.ProviderName, v.ExternalHotelCode, v.ApiBaseUrl, v.ApiKeyReference,
           v.SecretReference, v.WebhookUrl, v.Environment, v.IsEnabled, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, N'PaymentGateway', N'Razorpay', N'SUNSHINE-PUNE', N'https://api.razorpay.com/v1', N'kv/razorpay/api-key', N'kv/razorpay/secret', N'https://api.atithisuite.com/webhooks/razorpay', N'Sandbox', CONVERT(BIT, 1), N'Active', @OwnerId),
        (@HotelId, N'Maps', N'Google Maps', N'SUNSHINE-PUNE', N'https://maps.googleapis.com', N'kv/google/maps-key', NULL, NULL, N'Production', CONVERT(BIT, 1), N'Active', @OwnerId)
    ) AS v(HotelId, IntegrationType, ProviderName, ExternalHotelCode, ApiBaseUrl, ApiKeyReference, SecretReference, WebhookUrl, Environment, IsEnabled, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.HotelIntegrationSettings his
        WHERE his.HotelId = v.HotelId AND his.IntegrationType = v.IntegrationType AND his.ProviderName = v.ProviderName
    );

    INSERT INTO dbo.HotelDepartments (HotelId, DepartmentCode, DepartmentName, Description, Status, CreatedBy)
    SELECT v.HotelId, v.DepartmentCode, v.DepartmentName, v.Description, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, N'FD', N'Front Desk', N'Reception and guest check-in operations', N'Active', @OwnerId),
        (@HotelId, N'HK', N'Housekeeping', N'Room cleaning and inventory readiness', N'Active', @OwnerId),
        (@HotelId, N'FNB', N'Food and Beverage', N'Restaurant and in-room dining', N'Active', @OwnerId),
        (@HotelId, N'MAINT', N'Maintenance', N'Property upkeep and equipment maintenance', N'Active', @OwnerId)
    ) AS v(HotelId, DepartmentCode, DepartmentName, Description, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.HotelDepartments hd WHERE hd.HotelId = v.HotelId AND hd.DepartmentCode = v.DepartmentCode AND hd.IsDeleted = 0
    );

    DECLARE @FrontDeskDepartmentId UNIQUEIDENTIFIER = (
        SELECT TOP (1) Id FROM dbo.HotelDepartments WHERE HotelId = @HotelId AND DepartmentCode = N'FD' AND IsDeleted = 0
    );

    INSERT INTO dbo.HotelStaffAssignments
        (HotelId, UserId, EmployeeId, DepartmentId, Designation, CanAccessHotel, IsPrimaryHotel, Status, CreatedBy)
    SELECT v.HotelId, v.UserId, v.EmployeeId, v.DepartmentId, v.Designation, v.CanAccessHotel, v.IsPrimaryHotel, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, @OwnerId, N'EMP-HTL001-001', @FrontDeskDepartmentId, N'Hotel Owner', CONVERT(BIT, 1), CONVERT(BIT, 1), N'Active', @OwnerId),
        (@HotelId, @StaffId, N'EMP-HTL001-002', @FrontDeskDepartmentId, N'Front Desk Associate', CONVERT(BIT, 1), CONVERT(BIT, 0), N'Active', @OwnerId)
    ) AS v(HotelId, UserId, EmployeeId, DepartmentId, Designation, CanAccessHotel, IsPrimaryHotel, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.HotelStaffAssignments hsa WHERE hsa.HotelId = v.HotelId AND hsa.UserId = v.UserId
    );

    /* ========================================================
       Buildings, floors, room types, rooms
       ======================================================== */

    INSERT INTO dbo.Buildings (HotelId, BuildingCode, BuildingName, Description, DisplayOrder, Status, CreatedBy)
    SELECT v.HotelId, v.BuildingCode, v.BuildingName, v.Description, v.DisplayOrder, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, N'MAIN', N'Main Tower', N'Primary guest room tower', 1, N'Active', @OwnerId),
        (@HotelId, N'ANNEX', N'Annex Block', N'Additional rooms and long-stay units', 2, N'Active', @OwnerId)
    ) AS v(HotelId, BuildingCode, BuildingName, Description, DisplayOrder, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Buildings b WHERE b.HotelId = v.HotelId AND b.BuildingCode = v.BuildingCode AND b.IsDeleted = 0
    );

    DECLARE @MainBuildingId BIGINT = (SELECT TOP (1) Id FROM dbo.Buildings WHERE HotelId = @HotelId AND BuildingCode = N'MAIN' AND IsDeleted = 0);
    DECLARE @AnnexBuildingId BIGINT = (SELECT TOP (1) Id FROM dbo.Buildings WHERE HotelId = @HotelId AND BuildingCode = N'ANNEX' AND IsDeleted = 0);

    INSERT INTO dbo.Floors (HotelId, BuildingId, FloorCode, FloorName, FloorNumber, Description, DisplayOrder, Status, CreatedBy)
    SELECT v.HotelId, v.BuildingId, v.FloorCode, v.FloorName, v.FloorNumber, v.Description, v.DisplayOrder, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, @MainBuildingId, N'MAIN-01', N'First Floor', 1, N'Deluxe rooms and reception access', 1, N'Active', @OwnerId),
        (@HotelId, @MainBuildingId, N'MAIN-02', N'Second Floor', 2, N'Suite rooms', 2, N'Active', @OwnerId),
        (@HotelId, @AnnexBuildingId, N'ANNEX-01', N'Annex First Floor', 1, N'Standard rooms', 3, N'Active', @OwnerId)
    ) AS v(HotelId, BuildingId, FloorCode, FloorName, FloorNumber, Description, DisplayOrder, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Floors f WHERE f.HotelId = v.HotelId AND f.FloorCode = v.FloorCode AND f.IsDeleted = 0
    );

    DECLARE @MainFloor1Id BIGINT = (SELECT TOP (1) Id FROM dbo.Floors WHERE HotelId = @HotelId AND FloorCode = N'MAIN-01' AND IsDeleted = 0);
    DECLARE @MainFloor2Id BIGINT = (SELECT TOP (1) Id FROM dbo.Floors WHERE HotelId = @HotelId AND FloorCode = N'MAIN-02' AND IsDeleted = 0);
    DECLARE @AnnexFloor1Id BIGINT = (SELECT TOP (1) Id FROM dbo.Floors WHERE HotelId = @HotelId AND FloorCode = N'ANNEX-01' AND IsDeleted = 0);
    DECLARE @KingBedId BIGINT = (SELECT TOP (1) Id FROM dbo.BedTypes WHERE BedTypeCode = N'KING');
    DECLARE @QueenBedId BIGINT = (SELECT TOP (1) Id FROM dbo.BedTypes WHERE BedTypeCode = N'QUEEN');
    DECLARE @TwinBedId BIGINT = (SELECT TOP (1) Id FROM dbo.BedTypes WHERE BedTypeCode = N'TWIN');
    DECLARE @CityViewId BIGINT = (SELECT TOP (1) Id FROM dbo.RoomViewTypes WHERE ViewTypeCode = N'CITY');
    DECLARE @PoolViewId BIGINT = (SELECT TOP (1) Id FROM dbo.RoomViewTypes WHERE ViewTypeCode = N'POOL');
    DECLARE @GardenViewId BIGINT = (SELECT TOP (1) Id FROM dbo.RoomViewTypes WHERE ViewTypeCode = N'GARDEN');

    INSERT INTO dbo.RoomTypes
        (RoomTypeId, HotelId, Name, MaxAdults, MaxChildren, BasePrice, IsActive, RoomTypeCode,
         RoomTypeName, Description, BaseOccupancy, MaxOccupancy, BaseRate, DisplayOrder, Status, CreatedBy)
    SELECT v.RoomTypeId, v.HotelId, v.Name, v.MaxAdults, v.MaxChildren, v.BasePrice, v.IsActive, v.RoomTypeCode,
           v.RoomTypeName, v.Description, v.BaseOccupancy, v.MaxOccupancy, v.BaseRate, v.DisplayOrder, v.Status, v.CreatedBy
    FROM (VALUES
        (@DeluxeRoomTypeId, @HotelId, N'Deluxe Room', CONVERT(TINYINT, 3), CONVERT(TINYINT, 1), CONVERT(DECIMAL(18,2), 5500.00), CONVERT(BIT, 1), N'DLX', N'Deluxe Room', N'Comfortable room for business and leisure guests', 2, 3, CONVERT(DECIMAL(18,2), 5500.00), 1, N'Active', @OwnerId),
        (@SuiteRoomTypeId, @HotelId, N'Suite Room', CONVERT(TINYINT, 4), CONVERT(TINYINT, 2), CONVERT(DECIMAL(18,2), 9500.00), CONVERT(BIT, 1), N'STE', N'Suite Room', N'Large suite with sitting area', 2, 4, CONVERT(DECIMAL(18,2), 9500.00), 2, N'Active', @OwnerId),
        (@StandardRoomTypeId, @HotelId, N'Standard Room', CONVERT(TINYINT, 2), CONVERT(TINYINT, 1), CONVERT(DECIMAL(18,2), 3500.00), CONVERT(BIT, 1), N'STD', N'Standard Room', N'Value room with essential amenities', 1, 2, CONVERT(DECIMAL(18,2), 3500.00), 3, N'Active', @OwnerId)
    ) AS v(RoomTypeId, HotelId, Name, MaxAdults, MaxChildren, BasePrice, IsActive, RoomTypeCode, RoomTypeName, Description, BaseOccupancy, MaxOccupancy, BaseRate, DisplayOrder, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.RoomTypes rt WHERE rt.HotelId = v.HotelId AND rt.RoomTypeCode = v.RoomTypeCode AND rt.IsDeleted = 0
    );

    INSERT INTO dbo.Rooms
        (RoomId, RoomTypeId, RoomNumber, Floor, IsActive, HotelId, BuildingId, FloorId,
         RoomName, RoomDisplayName, RoomDescription, BedTypeId, RoomViewTypeId, PhoneExtension,
         KeyCardNumber, DoorLockReference, AreaSqFt, AreaSqMtr, SmokingAllowed, ExtraBedAllowed,
         MaxExtraBeds, OccupancyStatus, HousekeepingStatus, MaintenanceStatus, OperationalStatus,
         IsAvailableForBooking, IsFeatured, DisplayOrder, Remarks, CreatedBy)
    SELECT v.RoomId, v.RoomTypeId, v.RoomNumber, v.Floor, v.IsActive, v.HotelId, v.BuildingId, v.FloorId,
           v.RoomName, v.RoomDisplayName, v.RoomDescription, v.BedTypeId, v.RoomViewTypeId, v.PhoneExtension,
           v.KeyCardNumber, v.DoorLockReference, v.AreaSqFt, v.AreaSqMtr, v.SmokingAllowed, v.ExtraBedAllowed,
           v.MaxExtraBeds, v.OccupancyStatus, v.HousekeepingStatus, v.MaintenanceStatus, v.OperationalStatus,
           v.IsAvailableForBooking, v.IsFeatured, v.DisplayOrder, v.Remarks, v.CreatedBy
    FROM (VALUES
        (@Room101Id, @DeluxeRoomTypeId, N'101', CONVERT(TINYINT, 1), CONVERT(BIT, 1), @HotelId, @MainBuildingId, @MainFloor1Id, N'Deluxe 101', N'Deluxe Room 101', N'Deluxe city-view room', @KingBedId, @CityViewId, N'1101', N'KC-101', N'DL-101', CONVERT(DECIMAL(18,2), 320.00), CONVERT(DECIMAL(18,2), 29.73), CONVERT(BIT, 0), CONVERT(BIT, 1), 1, N'Vacant', N'Clean', N'None', N'Active', CONVERT(BIT, 1), CONVERT(BIT, 1), 1, N'Seed room', @OwnerId),
        (@Room102Id, @DeluxeRoomTypeId, N'102', CONVERT(TINYINT, 1), CONVERT(BIT, 1), @HotelId, @MainBuildingId, @MainFloor1Id, N'Deluxe 102', N'Deluxe Room 102', N'Deluxe pool-view room', @QueenBedId, @PoolViewId, N'1102', N'KC-102', N'DL-102', CONVERT(DECIMAL(18,2), 330.00), CONVERT(DECIMAL(18,2), 30.66), CONVERT(BIT, 0), CONVERT(BIT, 1), 1, N'Vacant', N'Clean', N'None', N'Active', CONVERT(BIT, 1), CONVERT(BIT, 0), 2, N'Seed room', @OwnerId),
        (@Room201Id, @SuiteRoomTypeId, N'201', CONVERT(TINYINT, 2), CONVERT(BIT, 1), @HotelId, @MainBuildingId, @MainFloor2Id, N'Suite 201', N'Suite Room 201', N'Premium suite with balcony', @KingBedId, @PoolViewId, N'1201', N'KC-201', N'DL-201', CONVERT(DECIMAL(18,2), 560.00), CONVERT(DECIMAL(18,2), 52.03), CONVERT(BIT, 0), CONVERT(BIT, 1), 2, N'Vacant', N'Clean', N'None', N'Active', CONVERT(BIT, 1), CONVERT(BIT, 1), 3, N'Seed room', @OwnerId),
        (@Room301Id, @StandardRoomTypeId, N'301', CONVERT(TINYINT, 1), CONVERT(BIT, 1), @HotelId, @AnnexBuildingId, @AnnexFloor1Id, N'Standard 301', N'Standard Room 301', N'Standard garden-view room', @TwinBedId, @GardenViewId, N'1301', N'KC-301', N'DL-301', CONVERT(DECIMAL(18,2), 250.00), CONVERT(DECIMAL(18,2), 23.23), CONVERT(BIT, 0), CONVERT(BIT, 0), 0, N'Vacant', N'Clean', N'None', N'Active', CONVERT(BIT, 1), CONVERT(BIT, 0), 4, N'Seed room', @OwnerId)
    ) AS v(RoomId, RoomTypeId, RoomNumber, Floor, IsActive, HotelId, BuildingId, FloorId, RoomName, RoomDisplayName, RoomDescription, BedTypeId, RoomViewTypeId, PhoneExtension, KeyCardNumber, DoorLockReference, AreaSqFt, AreaSqMtr, SmokingAllowed, ExtraBedAllowed, MaxExtraBeds, OccupancyStatus, HousekeepingStatus, MaintenanceStatus, OperationalStatus, IsAvailableForBooking, IsFeatured, DisplayOrder, Remarks, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Rooms r WHERE r.HotelId = v.HotelId AND r.RoomNumber = v.RoomNumber AND r.IsDeleted = 0
    );

    /* ========================================================
       Availability, media, imports, amenity mappings
       ======================================================== */

    ;WITH Dates AS
    (
        SELECT DATEADD(DAY, -14, @Today) AS StayDate, 0 AS DayNo
        UNION ALL
        SELECT DATEADD(DAY, 1, StayDate), DayNo + 1
        FROM Dates
        WHERE DayNo < 59
    )
    INSERT INTO dbo.RoomAvailability (RoomId, [Date], IsBooked, PriceOverride)
    SELECT r.RoomId, d.StayDate, 0, NULL
    FROM (VALUES (@Room101Id), (@Room102Id), (@Room201Id), (@Room301Id)) AS r(RoomId)
    CROSS JOIN Dates d
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.RoomAvailability ra WHERE ra.RoomId = r.RoomId AND ra.[Date] = d.StayDate
    )
    OPTION (MAXRECURSION 0);

    INSERT INTO dbo.RoomStatusHistory
        (RoomId, PreviousOccupancyStatus, NewOccupancyStatus, PreviousHousekeepingStatus, NewHousekeepingStatus,
         PreviousMaintenanceStatus, NewMaintenanceStatus, PreviousOperationalStatus, NewOperationalStatus,
         PreviousIsAvailableForBooking, NewIsAvailableForBooking, EffectiveFrom, EffectiveTo, Reason,
         OverrideAllowed, CreatedBy, CorrelationId)
    SELECT v.RoomId, v.PreviousOccupancyStatus, v.NewOccupancyStatus, v.PreviousHousekeepingStatus, v.NewHousekeepingStatus,
           v.PreviousMaintenanceStatus, v.NewMaintenanceStatus, v.PreviousOperationalStatus, v.NewOperationalStatus,
           v.PreviousIsAvailableForBooking, v.NewIsAvailableForBooking, v.EffectiveFrom, v.EffectiveTo, v.Reason,
           v.OverrideAllowed, v.CreatedBy, v.CorrelationId
    FROM (VALUES
        (@Room101Id, N'Vacant', N'Reserved', N'Clean', N'Clean', N'None', N'None', N'Active', N'Active', CONVERT(BIT, 1), CONVERT(BIT, 0), DATEADD(DAY, -10, @Today), DATEADD(DAY, -8, @Today), N'Seed completed booking hold', CONVERT(BIT, 0), @StaffId, N'SEED-ROOM101-RESERVED'),
        (@Room201Id, N'Vacant', N'Vacant', N'Dirty', N'Clean', N'None', N'None', N'Active', N'Active', CONVERT(BIT, 1), CONVERT(BIT, 1), @Today, NULL, N'Seed housekeeping inspection', CONVERT(BIT, 0), @StaffId, N'SEED-ROOM201-CLEAN')
    ) AS v(RoomId, PreviousOccupancyStatus, NewOccupancyStatus, PreviousHousekeepingStatus, NewHousekeepingStatus, PreviousMaintenanceStatus, NewMaintenanceStatus, PreviousOperationalStatus, NewOperationalStatus, PreviousIsAvailableForBooking, NewIsAvailableForBooking, EffectiveFrom, EffectiveTo, Reason, OverrideAllowed, CreatedBy, CorrelationId)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.RoomStatusHistory rsh WHERE rsh.RoomId = v.RoomId AND rsh.CorrelationId = v.CorrelationId
    );

    INSERT INTO dbo.RoomMediaAssets
        (RoomId, HotelId, AssetType, FileName, FileUrl, FileStoragePath, ContentType, FileSizeInBytes,
         AltText, DisplayOrder, IsPrimary, Status, CreatedBy)
    SELECT v.RoomId, v.HotelId, v.AssetType, v.FileName, v.FileUrl, v.FileStoragePath, v.ContentType, v.FileSizeInBytes,
           v.AltText, v.DisplayOrder, v.IsPrimary, v.Status, v.CreatedBy
    FROM (VALUES
        (@Room101Id, @HotelId, N'Photo', N'room-101.jpg', N'/uploads/hotels/htl001/rooms/101.jpg', N'hotels/htl001/rooms/101.jpg', N'image/jpeg', CONVERT(BIGINT, 180000), N'Deluxe room 101', 1, CONVERT(BIT, 1), N'Active', @OwnerId),
        (@Room201Id, @HotelId, N'Photo', N'room-201.jpg', N'/uploads/hotels/htl001/rooms/201.jpg', N'hotels/htl001/rooms/201.jpg', N'image/jpeg', CONVERT(BIGINT, 220000), N'Suite room 201', 1, CONVERT(BIT, 1), N'Active', @OwnerId)
    ) AS v(RoomId, HotelId, AssetType, FileName, FileUrl, FileStoragePath, ContentType, FileSizeInBytes, AltText, DisplayOrder, IsPrimary, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.RoomMediaAssets rma WHERE rma.RoomId = v.RoomId AND rma.FileName = v.FileName AND rma.IsDeleted = 0
    );

    IF NOT EXISTS (SELECT 1 FROM dbo.RoomImportBatches WHERE Id = @ImportBatchId)
    BEGIN
        INSERT INTO dbo.RoomImportBatches
            (Id, HotelId, SourceType, FileName, Status, TotalRows, ValidRows, FailedRows, CreatedBy, CompletedOnUtc)
        VALUES
            (@ImportBatchId, @HotelId, N'BulkCreate', N'seed-room-import.csv', N'Completed', 4, 4, 0, @OwnerId, SYSUTCDATETIME());
    END;

    INSERT INTO dbo.RoomImportRows
        (BatchId, RowNumber, HotelCode, BuildingCode, FloorCode, RoomTypeCode, RoomNumber,
         RoomName, BedTypeCode, RoomViewTypeCode, ValidationStatus, Message, CreatedRoomId)
    SELECT v.BatchId, v.RowNumber, v.HotelCode, v.BuildingCode, v.FloorCode, v.RoomTypeCode, v.RoomNumber,
           v.RoomName, v.BedTypeCode, v.RoomViewTypeCode, v.ValidationStatus, v.Message, v.CreatedRoomId
    FROM (VALUES
        (@ImportBatchId, 1, N'HTL001', N'MAIN', N'MAIN-01', N'DLX', N'101', N'Deluxe 101', N'KING', N'CITY', N'Imported', N'Seed import row created room 101', @Room101Id),
        (@ImportBatchId, 2, N'HTL001', N'MAIN', N'MAIN-02', N'STE', N'201', N'Suite 201', N'KING', N'POOL', N'Imported', N'Seed import row created room 201', @Room201Id)
    ) AS v(BatchId, RowNumber, HotelCode, BuildingCode, FloorCode, RoomTypeCode, RoomNumber, RoomName, BedTypeCode, RoomViewTypeCode, ValidationStatus, Message, CreatedRoomId)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.RoomImportRows rir WHERE rir.BatchId = v.BatchId AND rir.RowNumber = v.RowNumber
    );

    INSERT INTO dbo.HotelAmenities (HotelId, AmenityId, IsAvailable, IsFree, ChargeAmount, Description, DisplayOrder, Status, CreatedBy)
    SELECT @HotelId, a.Id, 1,
           CASE WHEN a.AmenityCode IN (N'AIRPORT_PICKUP', N'SPA') THEN 0 ELSE 1 END,
           CASE WHEN a.AmenityCode = N'AIRPORT_PICKUP' THEN 1200.00 WHEN a.AmenityCode = N'SPA' THEN 1500.00 ELSE NULL END,
           NULL, a.DisplayOrder, N'Active', @OwnerId
    FROM dbo.Amenities a
    WHERE a.AmenityCode IN (N'WIFI', N'PARKING', N'POOL', N'SPA', N'RESTAURANT', N'AIRPORT_PICKUP')
      AND NOT EXISTS (
          SELECT 1 FROM dbo.HotelAmenities ha WHERE ha.HotelId = @HotelId AND ha.AmenityId = a.Id AND ha.IsDeleted = 0
      );

    INSERT INTO dbo.RoomTypeAmenities (RoomTypeId, AmenityId, IsAvailable, IsFree, ChargeAmount, Description, DisplayOrder, Status, CreatedBy)
    SELECT rt.RoomTypeId, a.Id, 1,
           CASE WHEN a.AmenityCode = N'MINIBAR' THEN 0 ELSE 1 END,
           CASE WHEN a.AmenityCode = N'MINIBAR' THEN 500.00 ELSE NULL END,
           NULL, a.DisplayOrder, N'Active', @OwnerId
    FROM dbo.RoomTypes rt
    INNER JOIN dbo.Amenities a ON a.AmenityCode IN (N'AC', N'TV', N'MINIBAR', N'WIFI')
    WHERE rt.HotelId = @HotelId
      AND rt.RoomTypeCode IN (N'DLX', N'STD')
      AND NOT EXISTS (
          SELECT 1 FROM dbo.RoomTypeAmenities rta WHERE rta.RoomTypeId = rt.RoomTypeId AND rta.AmenityId = a.Id AND rta.IsDeleted = 0
      );

    INSERT INTO dbo.RoomTypeAmenities (RoomTypeId, AmenityId, IsAvailable, IsFree, ChargeAmount, Description, DisplayOrder, Status, CreatedBy)
    SELECT @SuiteRoomTypeId, a.Id, 1, 1, NULL, NULL, a.DisplayOrder, N'Active', @OwnerId
    FROM dbo.Amenities a
    WHERE a.AmenityCode IN (N'AC', N'TV', N'MINIBAR', N'BATHTUB', N'BALCONY')
      AND NOT EXISTS (
          SELECT 1 FROM dbo.RoomTypeAmenities rta WHERE rta.RoomTypeId = @SuiteRoomTypeId AND rta.AmenityId = a.Id AND rta.IsDeleted = 0
      );

    INSERT INTO dbo.RoomAmenities (RoomId, AmenityId, IsAvailable, IsFree, ChargeAmount, Description, Status, CreatedBy)
    SELECT r.RoomId, a.Id, 1, 1, NULL, N'Room-specific verified amenity', N'Active', @OwnerId
    FROM dbo.Rooms r
    INNER JOIN dbo.Amenities a ON a.AmenityCode IN (N'AC', N'TV')
    WHERE r.RoomId IN (@Room101Id, @Room102Id, @Room201Id, @Room301Id)
      AND NOT EXISTS (
          SELECT 1 FROM dbo.RoomAmenities ra WHERE ra.RoomId = r.RoomId AND ra.AmenityId = a.Id AND ra.IsDeleted = 0
      );

    /* ========================================================
       Rates, inventory, promos, business accounts, templates
       ======================================================== */

    DECLARE @MealPlanEpId INT = (SELECT TOP (1) Id FROM dbo.MealPlans WHERE MealPlanCode = N'EP');
    DECLARE @MealPlanCpId INT = (SELECT TOP (1) Id FROM dbo.MealPlans WHERE MealPlanCode = N'CP');

    INSERT INTO dbo.RatePlans
        (Id, HotelId, RatePlanCode, RatePlanName, Description, MealPlanId, CancellationPolicyId,
         NoShowPolicyId, IsRefundable, PayAtHotelAllowed, OnlinePaymentRequired, MinimumStayNights,
         MaximumStayNights, DisplayOrder, Status, CreatedBy)
    SELECT v.Id, v.HotelId, v.RatePlanCode, v.RatePlanName, v.Description, v.MealPlanId, v.CancellationPolicyId,
           v.NoShowPolicyId, v.IsRefundable, v.PayAtHotelAllowed, v.OnlinePaymentRequired, v.MinimumStayNights,
           v.MaximumStayNights, v.DisplayOrder, v.Status, v.CreatedBy
    FROM (VALUES
        (@FlexRatePlanId, @HotelId, N'FLEX', N'Flexible Rate', N'Best available flexible rate', @MealPlanEpId, @CancellationPolicyId, @NoShowPolicyId, CONVERT(BIT, 1), CONVERT(BIT, 1), CONVERT(BIT, 0), 1, 30, 1, N'Active', @OwnerId),
        (@BreakfastRatePlanId, @HotelId, N'BB', N'Bed and Breakfast', N'Rate inclusive of breakfast', @MealPlanCpId, @CancellationPolicyId, @NoShowPolicyId, CONVERT(BIT, 1), CONVERT(BIT, 1), CONVERT(BIT, 0), 1, 30, 2, N'Active', @OwnerId)
    ) AS v(Id, HotelId, RatePlanCode, RatePlanName, Description, MealPlanId, CancellationPolicyId, NoShowPolicyId, IsRefundable, PayAtHotelAllowed, OnlinePaymentRequired, MinimumStayNights, MaximumStayNights, DisplayOrder, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.RatePlans rp WHERE rp.HotelId = v.HotelId AND rp.RatePlanCode = v.RatePlanCode AND rp.IsDeleted = 0
    );

    ;WITH Dates AS
    (
        SELECT @Today AS RateDate, 0 AS DayNo
        UNION ALL
        SELECT DATEADD(DAY, 1, RateDate), DayNo + 1
        FROM Dates
        WHERE DayNo < 29
    ),
    RateRows AS
    (
        SELECT rt.RoomTypeId, rp.Id AS RatePlanId, d.RateDate,
               CASE
                   WHEN rt.RoomTypeId = @SuiteRoomTypeId THEN 9500.00
                   WHEN rt.RoomTypeId = @DeluxeRoomTypeId THEN 5500.00
                   ELSE 3500.00
               END + CASE WHEN rp.Id = @BreakfastRatePlanId THEN 750.00 ELSE 0.00 END AS BaseRate
        FROM (VALUES (@DeluxeRoomTypeId), (@SuiteRoomTypeId), (@StandardRoomTypeId)) AS rt(RoomTypeId)
        CROSS JOIN (VALUES (@FlexRatePlanId), (@BreakfastRatePlanId)) AS rp(Id)
        CROSS JOIN Dates d
    )
    INSERT INTO dbo.RoomRateCalendars
        (HotelId, RoomTypeId, RatePlanId, RateDate, BaseRate, ExtraAdultRate, ExtraChildRate,
         ExtraBedRate, MinimumStayNights, MaximumStayNights, StopSell, TaxProfileId, Status, CreatedBy)
    SELECT @HotelId, rr.RoomTypeId, rr.RatePlanId, rr.RateDate, rr.BaseRate, 1200.00, 800.00,
           1500.00, 1, 30, 0, @TaxProfileId, N'Active', @OwnerId
    FROM RateRows rr
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.RoomRateCalendars rrc
        WHERE rrc.HotelId = @HotelId
          AND rrc.RoomTypeId = rr.RoomTypeId
          AND rrc.RatePlanId = rr.RatePlanId
          AND rrc.RateDate = rr.RateDate
    )
    OPTION (MAXRECURSION 0);

    ;WITH Dates AS
    (
        SELECT @Today AS InventoryDate, 0 AS DayNo
        UNION ALL
        SELECT DATEADD(DAY, 1, InventoryDate), DayNo + 1
        FROM Dates
        WHERE DayNo < 29
    )
    INSERT INTO dbo.RoomInventories
        (HotelId, RoomTypeId, InventoryDate, TotalRooms, BookedRooms, BlockedRooms, StopSell, Status, CreatedBy)
    SELECT @HotelId, rt.RoomTypeId, d.InventoryDate,
           CASE WHEN rt.RoomTypeId = @DeluxeRoomTypeId THEN 2 ELSE 1 END AS TotalRooms,
           0 AS BookedRooms,
           0 AS BlockedRooms,
           0 AS StopSell,
           N'Active',
           @OwnerId
    FROM (VALUES (@DeluxeRoomTypeId), (@SuiteRoomTypeId), (@StandardRoomTypeId)) AS rt(RoomTypeId)
    CROSS JOIN Dates d
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.RoomInventories ri
        WHERE ri.HotelId = @HotelId AND ri.RoomTypeId = rt.RoomTypeId AND ri.InventoryDate = d.InventoryDate
    )
    OPTION (MAXRECURSION 0);

    INSERT INTO dbo.PromoCodes
        (Id, HotelId, PromoCode, PromoName, Description, DiscountType, DiscountValue,
         MinimumBookingAmount, MaximumDiscountAmount, ValidFrom, ValidTo, UsageLimit,
         PerCustomerLimit, IsPublic, Status, CreatedBy)
    SELECT v.Id, v.HotelId, v.PromoCode, v.PromoName, v.Description, v.DiscountType, v.DiscountValue,
           v.MinimumBookingAmount, v.MaximumDiscountAmount, v.ValidFrom, v.ValidTo, v.UsageLimit,
           v.PerCustomerLimit, v.IsPublic, v.Status, v.CreatedBy
    FROM (VALUES
        (@PromoStayMoreId, @HotelId, N'STAYMORE', N'Stay More Save More', N'Percentage discount for longer stays', N'Percentage', CONVERT(DECIMAL(18,2), 10.00), CONVERT(DECIMAL(18,2), 10000.00), CONVERT(DECIMAL(18,2), 3000.00), DATEADD(DAY, -1, SYSUTCDATETIME()), DATEADD(DAY, 90, SYSUTCDATETIME()), 500, 2, CONVERT(BIT, 1), N'Active', @OwnerId),
        (@PromoWeekendId, @HotelId, N'WEEKEND750', N'Weekend Saver', N'Fixed weekend discount', N'FixedAmount', CONVERT(DECIMAL(18,2), 750.00), CONVERT(DECIMAL(18,2), 5000.00), CONVERT(DECIMAL(18,2), 750.00), DATEADD(DAY, -1, SYSUTCDATETIME()), DATEADD(DAY, 60, SYSUTCDATETIME()), 300, 1, CONVERT(BIT, 1), N'Active', @OwnerId)
    ) AS v(Id, HotelId, PromoCode, PromoName, Description, DiscountType, DiscountValue, MinimumBookingAmount, MaximumDiscountAmount, ValidFrom, ValidTo, UsageLimit, PerCustomerLimit, IsPublic, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.PromoCodes pc WHERE pc.HotelId = v.HotelId AND pc.PromoCode = v.PromoCode AND pc.IsDeleted = 0
    );

    INSERT INTO dbo.PromoCodeRoomTypes (PromoCodeId, HotelId, RoomTypeId)
    SELECT v.PromoCodeId, v.HotelId, v.RoomTypeId
    FROM (VALUES
        (@PromoStayMoreId, @HotelId, @DeluxeRoomTypeId),
        (@PromoStayMoreId, @HotelId, @SuiteRoomTypeId),
        (@PromoWeekendId, @HotelId, @StandardRoomTypeId)
    ) AS v(PromoCodeId, HotelId, RoomTypeId)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.PromoCodeRoomTypes pcrt WHERE pcrt.PromoCodeId = v.PromoCodeId AND pcrt.RoomTypeId = v.RoomTypeId
    );

    INSERT INTO dbo.PromoCodeRatePlans (PromoCodeId, HotelId, RatePlanId)
    SELECT v.PromoCodeId, v.HotelId, v.RatePlanId
    FROM (VALUES
        (@PromoStayMoreId, @HotelId, @FlexRatePlanId),
        (@PromoStayMoreId, @HotelId, @BreakfastRatePlanId),
        (@PromoWeekendId, @HotelId, @FlexRatePlanId)
    ) AS v(PromoCodeId, HotelId, RatePlanId)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.PromoCodeRatePlans pcrp WHERE pcrp.PromoCodeId = v.PromoCodeId AND pcrp.RatePlanId = v.RatePlanId
    );

    INSERT INTO dbo.CorporateCustomers
        (HotelId, CorporateCode, CompanyName, ContactPersonName, Email, Phone, BillingAddress,
         TaxRegistrationNumber, CreditLimit, PaymentTermsDays, ContractRatePlanId, Status, CreatedBy)
    SELECT v.HotelId, v.CorporateCode, v.CompanyName, v.ContactPersonName, v.Email, v.Phone, v.BillingAddress,
           v.TaxRegistrationNumber, v.CreditLimit, v.PaymentTermsDays, v.ContractRatePlanId, v.Status, v.CreatedBy
    FROM (VALUES
        (@HotelId, N'CORP-ACME', N'Acme Technologies Pvt Ltd', N'Priya Nair', N'travel@acmetech.example', N'+91-98765-10000', N'Acme Tech Park, Pune', N'27AAACA0000A1Z5', CONVERT(DECIMAL(18,2), 250000.00), 30, @BreakfastRatePlanId, N'Active', @OwnerId)
    ) AS v(HotelId, CorporateCode, CompanyName, ContactPersonName, Email, Phone, BillingAddress, TaxRegistrationNumber, CreditLimit, PaymentTermsDays, ContractRatePlanId, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.CorporateCustomers cc WHERE cc.HotelId = v.HotelId AND cc.CorporateCode = v.CorporateCode AND cc.IsDeleted = 0
    );

    INSERT INTO dbo.TravelAgents
        (HotelId, AgentCode, AgentName, AgentType, ContactPersonName, Email, Phone, BillingAddress,
         TaxRegistrationNumber, CommissionType, CommissionValue, PaymentTermsDays, ExternalAgentCode,
         Status, Remarks, CreatedBy)
    SELECT v.HotelId, v.AgentCode, v.AgentName, v.AgentType, v.ContactPersonName, v.Email, v.Phone, v.BillingAddress,
           v.TaxRegistrationNumber, v.CommissionType, v.CommissionValue, v.PaymentTermsDays, v.ExternalAgentCode,
           v.Status, v.Remarks, v.CreatedBy
    FROM (VALUES
        (@HotelId, N'OTA-BOOKING', N'Booking.com', N'OTA', N'OTA Connectivity Desk', N'hotel.support@booking.example', N'+91-80000-20000', N'OTA billing address', N'27BBBBB0000B1Z5', N'Percentage', CONVERT(DECIMAL(18,2), 15.00), 15, N'BOOKING-SUNSHINE-PUNE', N'Active', N'Preferred OTA partner', @OwnerId),
        (@HotelId, N'TA-SKY', N'Skyline Travels', N'TravelAgent', N'Mohan Shah', N'ops@skylinetravels.example', N'+91-80000-30000', N'Skyline Travels, Pune', N'27CCCCC0000C1Z5', N'Percentage', CONVERT(DECIMAL(18,2), 10.00), 15, N'SKY-SUN-001', N'Active', N'Local travel agent', @OwnerId)
    ) AS v(HotelId, AgentCode, AgentName, AgentType, ContactPersonName, Email, Phone, BillingAddress, TaxRegistrationNumber, CommissionType, CommissionValue, PaymentTermsDays, ExternalAgentCode, Status, Remarks, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.TravelAgents ta WHERE ta.HotelId = v.HotelId AND ta.AgentCode = v.AgentCode AND ta.IsDeleted = 0
    );

    INSERT INTO dbo.NotificationTemplates
        (HotelId, TemplateCode, TemplateName, TemplateType, Channel, Subject, Body, VariablesJson,
         IsDefault, Status, CreatedBy)
    SELECT v.HotelId, v.TemplateCode, v.TemplateName, v.TemplateType, v.Channel, v.Subject, v.Body, v.VariablesJson,
           v.IsDefault, v.Status, v.CreatedBy
    FROM (VALUES
        (NULL, N'BOOKING_CONFIRMATION', N'Global Booking Confirmation Email', N'BookingConfirmation', N'Email', N'Your booking is confirmed', N'Dear {{guestName}}, your booking {{bookingCode}} is confirmed.', N'["guestName","bookingCode"]', CONVERT(BIT, 1), N'Active', @AdminId),
        (@HotelId, N'BOOKING_CONFIRMATION', N'Hotel Booking Confirmation Email', N'BookingConfirmation', N'Email', N'Your Sunshine Grand booking is confirmed', N'Dear {{guestName}}, Sunshine Grand Hotel has confirmed booking {{bookingCode}}.', N'["guestName","bookingCode"]', CONVERT(BIT, 1), N'Active', @OwnerId),
        (@HotelId, N'CHECKIN_REMINDER', N'Check-in Reminder WhatsApp', N'CheckInReminder', N'WhatsApp', NULL, N'Your check-in at Sunshine Grand Hotel is tomorrow. We look forward to hosting you.', N'["guestName","checkInDate"]', CONVERT(BIT, 1), N'Active', @OwnerId)
    ) AS v(HotelId, TemplateCode, TemplateName, TemplateType, Channel, Subject, Body, VariablesJson, IsDefault, Status, CreatedBy)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.NotificationTemplates nt
        WHERE ((nt.HotelId = v.HotelId) OR (nt.HotelId IS NULL AND v.HotelId IS NULL))
          AND nt.TemplateCode = v.TemplateCode
          AND nt.Channel = v.Channel
          AND nt.IsDeleted = 0
    );

    /* ========================================================
       Booking, payment, and review sample
       ======================================================== */

    DECLARE @BookingCheckIn DATE = DATEADD(DAY, -10, @Today);
    DECLARE @BookingCheckOut DATE = DATEADD(DAY, -8, @Today);

    IF NOT EXISTS (SELECT 1 FROM dbo.Bookings WHERE BookingId = @BookingId)
    BEGIN
        INSERT INTO dbo.Bookings
            (BookingId, HotelId, UserId, CheckInDate, CheckOutDate, Status, BaseAmount, GstAmount, TotalAmount)
        VALUES
            (@BookingId, @HotelId, @CustomerId, @BookingCheckIn, @BookingCheckOut, N'Completed',
             11000.00, 1320.00, 12320.00);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.BookingRooms WHERE BookingId = @BookingId AND RoomId = @Room101Id)
    BEGIN
        INSERT INTO dbo.BookingRooms (BookingId, RoomId, PricePerNight)
        VALUES (@BookingId, @Room101Id, 5500.00);
    END;

    UPDATE dbo.RoomAvailability
    SET IsBooked = 1
    WHERE RoomId = @Room101Id
      AND [Date] >= @BookingCheckIn
      AND [Date] < @BookingCheckOut;

    UPDATE dbo.RoomInventories
    SET BookedRooms = CASE WHEN RoomTypeId = @DeluxeRoomTypeId AND InventoryDate >= @BookingCheckIn AND InventoryDate < @BookingCheckOut THEN 1 ELSE BookedRooms END
    WHERE HotelId = @HotelId
      AND RoomTypeId = @DeluxeRoomTypeId
      AND InventoryDate >= @BookingCheckIn
      AND InventoryDate < @BookingCheckOut
      AND (BookedRooms + BlockedRooms) < TotalRooms;

    IF NOT EXISTS (SELECT 1 FROM dbo.Payments WHERE BookingId = @BookingId)
    BEGIN
        INSERT INTO dbo.Payments (PaymentId, BookingId, Provider, TransactionId, Amount, Status, PaidAt)
        VALUES (@PaymentId, @BookingId, N'Razorpay', N'pay_seed_0001', 12320.00, N'Success', DATEADD(DAY, -10, SYSUTCDATETIME()));
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Reviews WHERE BookingId = @BookingId)
    BEGIN
        INSERT INTO dbo.Reviews (ReviewId, BookingId, HotelId, UserId, Rating, Comment)
        VALUES (@ReviewId, @BookingId, @HotelId, @CustomerId, 5, N'Clean rooms, smooth check-in, and helpful staff.');
    END;

    COMMIT;
    PRINT 'AtithiSuite seed data loaded successfully.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK;

    THROW;
END CATCH;
GO
