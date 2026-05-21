using AtithiSuite.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<HotelAddress> HotelAddresses => Set<HotelAddress>();
    public DbSet<HotelContact> HotelContacts => Set<HotelContact>();
    public DbSet<HotelTaxRegistration> HotelTaxRegistrations => Set<HotelTaxRegistration>();
    public DbSet<HotelOperationalSettings> HotelOperationalSettings => Set<HotelOperationalSettings>();
    public DbSet<HotelBookingPolicySettings> HotelBookingPolicySettings => Set<HotelBookingPolicySettings>();
    public DbSet<HotelBillingSettings> HotelBillingSettings => Set<HotelBillingSettings>();
    public DbSet<HotelNumberSequence> HotelNumberSequences => Set<HotelNumberSequence>();
    public DbSet<HotelMediaAsset> HotelMediaAssets => Set<HotelMediaAsset>();
    public DbSet<HotelNotificationSettings> HotelNotificationSettings => Set<HotelNotificationSettings>();
    public DbSet<HotelIntegrationSettings> HotelIntegrationSettings => Set<HotelIntegrationSettings>();
    public DbSet<HotelDepartment> HotelDepartments => Set<HotelDepartment>();
    public DbSet<HotelStaffAssignment> HotelStaffAssignments => Set<HotelStaffAssignment>();
    public DbSet<PropertyType> PropertyTypes => Set<PropertyType>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<HotelTimeZone> TimeZones => Set<HotelTimeZone>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<PromoCode> PromoCodes => Set<PromoCode>();
    public DbSet<PromoCodeRoomType> PromoCodeRoomTypes => Set<PromoCodeRoomType>();
    public DbSet<PromoCodeRatePlan> PromoCodeRatePlans => Set<PromoCodeRatePlan>();
    public DbSet<CustomerType> CustomerTypes => Set<CustomerType>();
    public DbSet<GuestType> GuestTypes => Set<GuestType>();
    public DbSet<GuestCategory> GuestCategories => Set<GuestCategory>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public DbSet<CorporateCustomer> CorporateCustomers => Set<CorporateCustomer>();
    public DbSet<BookingSource> BookingSources => Set<BookingSource>();
    public DbSet<TravelAgent> TravelAgents => Set<TravelAgent>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<Theme> Themes => Set<Theme>();
    public DbSet<ThemeSetting> ThemeSettings => Set<ThemeSetting>();
    public DbSet<ThemeVisualAsset> ThemeVisualAssets => Set<ThemeVisualAsset>();
    public DbSet<CurrentThemeSelection> CurrentThemeSelections => Set<CurrentThemeSelection>();
    public DbSet<TaxProfile> TaxProfiles => Set<TaxProfile>();
    public DbSet<CancellationPolicy> CancellationPolicies => Set<CancellationPolicy>();
    public DbSet<MealPlan> MealPlans => Set<MealPlan>();
    public DbSet<RatePlan> RatePlans => Set<RatePlan>();
    public DbSet<RoomRateCalendar> RoomRateCalendars => Set<RoomRateCalendar>();
    public DbSet<RoomInventory> RoomInventories => Set<RoomInventory>();
    public DbSet<AmenityCategory> AmenityCategories => Set<AmenityCategory>();
    public DbSet<Amenity> Amenities => Set<Amenity>();
    public DbSet<HotelAmenity> HotelAmenities => Set<HotelAmenity>();
    public DbSet<RoomTypeAmenity> RoomTypeAmenities => Set<RoomTypeAmenity>();
    public DbSet<RoomAmenity> RoomAmenities => Set<RoomAmenity>();
    public DbSet<BedType> BedTypes => Set<BedType>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Floor> Floors => Set<Floor>();
    public DbSet<RoomViewType> RoomViewTypes => Set<RoomViewType>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomAvailability> RoomAvailability => Set<RoomAvailability>();
    public DbSet<RoomStatusHistory> RoomStatusHistory => Set<RoomStatusHistory>();
    public DbSet<RoomMediaAsset> RoomMediaAssets => Set<RoomMediaAsset>();
    public DbSet<RoomImportBatch> RoomImportBatches => Set<RoomImportBatch>();
    public DbSet<RoomImportRow> RoomImportRows => Set<RoomImportRow>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingRoom> BookingRooms => Set<BookingRoom>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<UserRole>().HasKey(x => new { x.UserId, x.RoleId });
        model.Entity<RoomAvailability>().HasKey(x => new { x.RoomId, x.Date });

        model.Entity<RefreshToken>().Property(x => x.ExpiresAt).HasColumnName("ExpiresOnUtc");
        model.Entity<RefreshToken>().Property(x => x.CreatedAt).HasColumnName("CreatedOnUtc");
        model.Entity<RefreshToken>().Property(x => x.RevokedAt).HasColumnName("RevokedOnUtc");

        model.Entity<Amenity>().ToTable("Amenities");
        model.Entity<Amenity>().HasKey(x => x.AmenityId);
        model.Entity<Amenity>().Property(x => x.AmenityId).HasColumnName("Id");
        model.Entity<Amenity>().Property(x => x.Name).HasColumnName("AmenityName").HasMaxLength(150);
        model.Entity<Amenity>()
            .HasOne(x => x.AmenityCategory)
            .WithMany(x => x.Amenities)
            .HasForeignKey(x => x.AmenityCategoryId);

        model.Entity<HotelAmenity>().HasKey(x => x.Id);
        model.Entity<HotelAmenity>()
            .HasOne(x => x.Hotel)
            .WithMany(x => x.HotelAmenities)
            .HasForeignKey(x => x.HotelId);
        model.Entity<HotelAmenity>()
            .HasOne(x => x.Amenity)
            .WithMany(x => x.HotelAmenities)
            .HasForeignKey(x => x.AmenityId);

        model.Entity<RoomTypeAmenity>().HasKey(x => x.Id);
        model.Entity<RoomTypeAmenity>()
            .HasOne(x => x.RoomType)
            .WithMany(x => x.RoomTypeAmenities)
            .HasForeignKey(x => x.RoomTypeId);
        model.Entity<RoomTypeAmenity>()
            .HasOne(x => x.Amenity)
            .WithMany(x => x.RoomTypeAmenities)
            .HasForeignKey(x => x.AmenityId);

        model.Entity<RoomAmenity>().HasKey(x => x.Id);
        model.Entity<RoomAmenity>()
            .HasOne(x => x.Room)
            .WithMany(x => x.RoomAmenities)
            .HasForeignKey(x => x.RoomId);
        model.Entity<RoomAmenity>()
            .HasOne(x => x.Amenity)
            .WithMany(x => x.RoomAmenities)
            .HasForeignKey(x => x.AmenityId);

        model.Entity<BedType>().ToTable("BedTypes");
        model.Entity<BedType>().HasKey(x => x.Id);
        model.Entity<BedType>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<BedType>()
            .HasIndex(x => x.BedTypeCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [BedTypeCode] IS NOT NULL");

        model.Entity<RoomViewType>().ToTable("RoomViewTypes");
        model.Entity<RoomViewType>().HasKey(x => x.Id);
        model.Entity<RoomViewType>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<RoomViewType>()
            .HasIndex(x => x.ViewTypeCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [ViewTypeCode] IS NOT NULL");

        model.Entity<Building>().ToTable("Buildings");
        model.Entity<Building>().HasKey(x => x.Id);
        model.Entity<Building>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<Building>()
            .HasOne(x => x.Hotel)
            .WithMany(h => h.Buildings)
            .HasForeignKey(x => x.HotelId);
        model.Entity<Building>()
            .HasIndex(x => new { x.HotelId, x.BuildingCode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [BuildingCode] IS NOT NULL");

        model.Entity<Floor>().ToTable("Floors");
        model.Entity<Floor>().HasKey(x => x.Id);
        model.Entity<Floor>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<Floor>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);
        model.Entity<Floor>()
            .HasOne(x => x.Building)
            .WithMany(x => x.Floors)
            .HasForeignKey(x => x.BuildingId);

        model.Entity<RoomType>().ToTable("RoomTypes");
        model.Entity<RoomType>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<RoomType>()
            .HasIndex(x => new { x.HotelId, x.RoomTypeCode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [RoomTypeCode] IS NOT NULL");

        model.Entity<Room>().ToTable("Rooms");
        model.Entity<Room>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<Room>()
            .HasIndex(x => new { x.HotelId, x.RoomNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [HotelId] IS NOT NULL");
        model.Entity<Room>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);
        model.Entity<Room>()
            .HasOne(x => x.Building)
            .WithMany(x => x.Rooms)
            .HasForeignKey(x => x.BuildingId);
        model.Entity<Room>()
            .HasOne(x => x.FloorMaster)
            .WithMany(x => x.Rooms)
            .HasForeignKey(x => x.FloorId);
        model.Entity<Room>()
            .HasOne(x => x.BedType)
            .WithMany(x => x.Rooms)
            .HasForeignKey(x => x.BedTypeId);
        model.Entity<Room>()
            .HasOne(x => x.RoomViewType)
            .WithMany(x => x.Rooms)
            .HasForeignKey(x => x.RoomViewTypeId);

        model.Entity<RoomStatusHistory>().ToTable("RoomStatusHistory");
        model.Entity<RoomStatusHistory>().HasKey(x => x.Id);
        model.Entity<RoomStatusHistory>()
            .HasOne(x => x.Room)
            .WithMany(x => x.StatusHistory)
            .HasForeignKey(x => x.RoomId);

        model.Entity<RoomMediaAsset>().ToTable("RoomMediaAssets");
        model.Entity<RoomMediaAsset>().HasKey(x => x.Id);
        model.Entity<RoomMediaAsset>()
            .HasOne(x => x.Room)
            .WithMany(x => x.MediaAssets)
            .HasForeignKey(x => x.RoomId);
        model.Entity<RoomMediaAsset>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);

        model.Entity<RoomImportBatch>().ToTable("RoomImportBatches");
        model.Entity<RoomImportBatch>().HasKey(x => x.Id);
        model.Entity<RoomImportBatch>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);

        model.Entity<RoomImportRow>().ToTable("RoomImportRows");
        model.Entity<RoomImportRow>().HasKey(x => x.Id);
        model.Entity<RoomImportRow>()
            .HasOne(x => x.Batch)
            .WithMany(x => x.Rows)
            .HasForeignKey(x => x.BatchId);

        model.Entity<Hotel>().ToTable("Hotels");
        model.Entity<Hotel>().HasKey(h => h.HotelId);
        model.Entity<Hotel>().Property(h => h.Name).HasColumnName("HotelName").HasMaxLength(200);
        model.Entity<Hotel>().Property(h => h.CreatedAt).HasColumnName("CreatedOnUtc");
        model.Entity<Hotel>().Property(h => h.RowVersion).IsRowVersion();
        model.Entity<Hotel>().Ignore(h => h.HotelName);
        model.Entity<Hotel>().Ignore(h => h.CreatedOnUtc);
        model.Entity<Hotel>().Ignore(h => h.CheckInTime);
        model.Entity<Hotel>().Ignore(h => h.CheckOutTime);
        model.Entity<Hotel>().Ignore(h => h.PrimaryAddress);
        model.Entity<Hotel>()
            .HasIndex(h => h.HotelCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [HotelCode] IS NOT NULL");
        model.Entity<Hotel>()
            .HasOne(h => h.Owner)
            .WithMany(u => u.Hotels)
            .HasForeignKey(h => h.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        model.Entity<HotelAddress>().HasKey(x => x.Id);
        model.Entity<HotelAddress>()
            .HasOne(a => a.Hotel)
            .WithMany(h => h.Addresses)
            .HasForeignKey(a => a.HotelId);

        model.Entity<HotelContact>()
            .HasOne(x => x.Hotel)
            .WithMany(h => h.Contacts)
            .HasForeignKey(x => x.HotelId);

        model.Entity<HotelTaxRegistration>()
            .HasOne(x => x.Hotel)
            .WithMany(h => h.TaxRegistrations)
            .HasForeignKey(x => x.HotelId);

        model.Entity<HotelOperationalSettings>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<HotelOperationalSettings>()
            .HasOne(x => x.Hotel)
            .WithOne(h => h.OperationalSettings)
            .HasForeignKey<HotelOperationalSettings>(x => x.HotelId);

        model.Entity<HotelBookingPolicySettings>()
            .HasOne(x => x.Hotel)
            .WithOne(h => h.BookingPolicySettings)
            .HasForeignKey<HotelBookingPolicySettings>(x => x.HotelId);

        model.Entity<HotelBillingSettings>()
            .HasOne(x => x.Hotel)
            .WithOne(h => h.BillingSettings)
            .HasForeignKey<HotelBillingSettings>(x => x.HotelId);

        model.Entity<HotelNotificationSettings>()
            .HasOne(x => x.Hotel)
            .WithOne(h => h.NotificationSettings)
            .HasForeignKey<HotelNotificationSettings>(x => x.HotelId);

        model.Entity<HotelNumberSequence>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<HotelNumberSequence>()
            .HasIndex(x => new { x.HotelId, x.SequenceType })
            .IsUnique();
        model.Entity<HotelNumberSequence>()
            .HasOne(x => x.Hotel)
            .WithMany(h => h.NumberSequences)
            .HasForeignKey(x => x.HotelId);

        model.Entity<HotelMediaAsset>()
            .HasOne(x => x.Hotel)
            .WithMany(h => h.MediaAssets)
            .HasForeignKey(x => x.HotelId);

        model.Entity<HotelIntegrationSettings>()
            .HasOne(x => x.Hotel)
            .WithMany(h => h.IntegrationSettings)
            .HasForeignKey(x => x.HotelId);

        model.Entity<HotelDepartment>()
            .HasOne(x => x.Hotel)
            .WithMany(h => h.Departments)
            .HasForeignKey(x => x.HotelId);

        model.Entity<HotelStaffAssignment>()
            .HasOne(x => x.Hotel)
            .WithMany(h => h.StaffAssignments)
            .HasForeignKey(x => x.HotelId);

        model.Entity<HotelStaffAssignment>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        model.Entity<PropertyType>().ToTable("PropertyTypes");
        model.Entity<Currency>().ToTable("Currencies");
        model.Entity<Currency>().HasKey(x => x.CurrencyCode);
        model.Entity<HotelTimeZone>().ToTable("TimeZones");
        model.Entity<PaymentMethod>().ToTable("PaymentMethods");
        model.Entity<PaymentMethod>().HasKey(x => x.Id);
        model.Entity<PaymentMethod>()
            .HasIndex(x => x.PaymentMethodCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [PaymentMethodCode] IS NOT NULL");

        model.Entity<PromoCode>().ToTable("PromoCodes");
        model.Entity<PromoCode>().HasKey(x => x.Id);
        model.Entity<PromoCode>().Property(x => x.Code).HasColumnName("PromoCode");
        model.Entity<PromoCode>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<PromoCode>()
            .HasIndex(x => new { x.HotelId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [PromoCode] IS NOT NULL");
        model.Entity<PromoCode>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);

        model.Entity<PromoCodeRoomType>().ToTable("PromoCodeRoomTypes");
        model.Entity<PromoCodeRoomType>().HasKey(x => new { x.PromoCodeId, x.RoomTypeId });
        model.Entity<PromoCodeRoomType>()
            .HasOne(x => x.PromoCode)
            .WithMany(x => x.RoomTypes)
            .HasForeignKey(x => x.PromoCodeId);
        model.Entity<PromoCodeRoomType>()
            .HasOne(x => x.RoomType)
            .WithMany()
            .HasForeignKey(x => x.RoomTypeId)
            .OnDelete(DeleteBehavior.NoAction);

        model.Entity<PromoCodeRatePlan>().ToTable("PromoCodeRatePlans");
        model.Entity<PromoCodeRatePlan>().HasKey(x => new { x.PromoCodeId, x.RatePlanId });
        model.Entity<PromoCodeRatePlan>()
            .HasOne(x => x.PromoCode)
            .WithMany(x => x.RatePlans)
            .HasForeignKey(x => x.PromoCodeId);
        model.Entity<PromoCodeRatePlan>()
            .HasOne(x => x.RatePlan)
            .WithMany()
            .HasForeignKey(x => x.RatePlanId)
            .OnDelete(DeleteBehavior.NoAction);

        model.Entity<CustomerType>().ToTable("CustomerTypes");
        model.Entity<CustomerType>().HasKey(x => x.Id);
        model.Entity<CustomerType>()
            .HasIndex(x => x.CustomerTypeCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        model.Entity<GuestType>().ToTable("GuestTypes");
        model.Entity<GuestType>().HasKey(x => x.Id);
        model.Entity<GuestType>()
            .HasIndex(x => x.GuestTypeCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        model.Entity<GuestCategory>().ToTable("GuestCategories");
        model.Entity<GuestCategory>().HasKey(x => x.Id);
        model.Entity<GuestCategory>()
            .HasIndex(x => x.GuestCategoryCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        model.Entity<DocumentType>().ToTable("DocumentTypes");
        model.Entity<DocumentType>().HasKey(x => x.Id);
        model.Entity<DocumentType>()
            .HasIndex(x => x.DocumentTypeCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        model.Entity<CorporateCustomer>().ToTable("CorporateCustomers");
        model.Entity<CorporateCustomer>().HasKey(x => x.Id);
        model.Entity<CorporateCustomer>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<CorporateCustomer>()
            .HasIndex(x => new { x.HotelId, x.CorporateCode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        model.Entity<CorporateCustomer>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);
        model.Entity<CorporateCustomer>()
            .HasOne(x => x.ContractRatePlan)
            .WithMany()
            .HasForeignKey(x => x.ContractRatePlanId)
            .OnDelete(DeleteBehavior.NoAction);

        model.Entity<BookingSource>().ToTable("BookingSources");
        model.Entity<BookingSource>().HasKey(x => x.Id);
        model.Entity<BookingSource>()
            .HasIndex(x => x.BookingSourceCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [BookingSourceCode] IS NOT NULL");

        model.Entity<TravelAgent>().ToTable("TravelAgents");
        model.Entity<TravelAgent>().HasKey(x => x.Id);
        model.Entity<TravelAgent>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<TravelAgent>()
            .HasIndex(x => new { x.HotelId, x.AgentCode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [AgentCode] IS NOT NULL");
        model.Entity<TravelAgent>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);

        model.Entity<NotificationTemplate>().ToTable("NotificationTemplates");
        model.Entity<NotificationTemplate>().HasKey(x => x.Id);
        model.Entity<NotificationTemplate>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<NotificationTemplate>()
            .HasIndex(x => new { x.TemplateCode, x.Channel, x.LanguageCode })
            .IsUnique()
            .HasFilter("[HotelId] IS NULL AND [IsDeleted] = 0 AND [TemplateCode] IS NOT NULL");
        model.Entity<NotificationTemplate>()
            .HasIndex(x => new { x.HotelId, x.TemplateCode, x.Channel, x.LanguageCode })
            .IsUnique()
            .HasFilter("[HotelId] IS NOT NULL AND [IsDeleted] = 0 AND [TemplateCode] IS NOT NULL");
        model.Entity<NotificationTemplate>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);

        model.Entity<Theme>().ToTable("Themes");
        model.Entity<Theme>().HasKey(x => x.Id);
        model.Entity<Theme>().Property(x => x.ThemeName).HasMaxLength(80);
        model.Entity<Theme>().Property(x => x.NormalizedThemeName).HasMaxLength(80);
        model.Entity<Theme>().Property(x => x.Status).HasMaxLength(20);
        model.Entity<Theme>()
            .HasIndex(x => x.NormalizedThemeName)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [NormalizedThemeName] IS NOT NULL");

        model.Entity<ThemeSetting>().ToTable("ThemeSettings");
        model.Entity<ThemeSetting>().HasKey(x => x.Id);
        model.Entity<ThemeSetting>().Property(x => x.SettingKey).HasMaxLength(120);
        model.Entity<ThemeSetting>().Property(x => x.SettingType).HasMaxLength(40);
        model.Entity<ThemeSetting>().Property(x => x.GroupName).HasMaxLength(80);
        model.Entity<ThemeSetting>()
            .HasIndex(x => new { x.ThemeId, x.SettingKey });
        model.Entity<ThemeSetting>()
            .HasOne(x => x.Theme)
            .WithMany(x => x.Settings)
            .HasForeignKey(x => x.ThemeId);

        model.Entity<ThemeVisualAsset>().ToTable("ThemeVisualAssets");
        model.Entity<ThemeVisualAsset>().HasKey(x => x.Id);
        model.Entity<ThemeVisualAsset>().Property(x => x.AssetKey).HasMaxLength(120);
        model.Entity<ThemeVisualAsset>().Property(x => x.FileName).HasMaxLength(260);
        model.Entity<ThemeVisualAsset>().Property(x => x.OriginalFileName).HasMaxLength(260);
        model.Entity<ThemeVisualAsset>().Property(x => x.ContentType).HasMaxLength(100);
        model.Entity<ThemeVisualAsset>().Property(x => x.PublicUrl).HasMaxLength(600);
        model.Entity<ThemeVisualAsset>()
            .HasIndex(x => new { x.ThemeId, x.AssetKey, x.CreatedOnUtc });
        model.Entity<ThemeVisualAsset>()
            .HasOne(x => x.Theme)
            .WithMany(x => x.Assets)
            .HasForeignKey(x => x.ThemeId);

        model.Entity<CurrentThemeSelection>().ToTable("CurrentThemeSelections");
        model.Entity<CurrentThemeSelection>().HasKey(x => x.Id);
        model.Entity<CurrentThemeSelection>()
            .HasOne(x => x.Theme)
            .WithMany()
            .HasForeignKey(x => x.ThemeId);

        model.Entity<TaxProfile>().ToTable("TaxProfiles");
        model.Entity<TaxProfile>().HasKey(x => x.Id);
        model.Entity<TaxProfile>()
            .HasIndex(x => x.TaxProfileCode)
            .IsUnique();

        model.Entity<CancellationPolicy>().ToTable("CancellationPolicies");
        model.Entity<CancellationPolicy>().HasKey(x => x.Id);
        model.Entity<CancellationPolicy>()
            .HasIndex(x => x.PolicyCode)
            .IsUnique();

        model.Entity<MealPlan>().ToTable("MealPlans");
        model.Entity<MealPlan>().HasKey(x => x.Id);
        model.Entity<MealPlan>()
            .HasIndex(x => x.MealPlanCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        model.Entity<RatePlan>().ToTable("RatePlans");
        model.Entity<RatePlan>().HasKey(x => x.Id);
        model.Entity<RatePlan>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<RatePlan>()
            .HasIndex(x => new { x.HotelId, x.RatePlanCode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        model.Entity<RatePlan>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);
        model.Entity<RatePlan>()
            .HasOne(x => x.MealPlan)
            .WithMany(x => x.RatePlans)
            .HasForeignKey(x => x.MealPlanId);
        model.Entity<RatePlan>()
            .HasOne(x => x.CancellationPolicy)
            .WithMany()
            .HasForeignKey(x => x.CancellationPolicyId);
        model.Entity<RatePlan>()
            .HasOne(x => x.NoShowPolicy)
            .WithMany()
            .HasForeignKey(x => x.NoShowPolicyId);

        model.Entity<RoomRateCalendar>().ToTable("RoomRateCalendars");
        model.Entity<RoomRateCalendar>().HasKey(x => x.Id);
        model.Entity<RoomRateCalendar>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<RoomRateCalendar>()
            .HasIndex(x => new { x.HotelId, x.RoomTypeId, x.RatePlanId, x.RateDate })
            .IsUnique();
        model.Entity<RoomRateCalendar>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);
        model.Entity<RoomRateCalendar>()
            .HasOne(x => x.RoomType)
            .WithMany()
            .HasForeignKey(x => x.RoomTypeId);
        model.Entity<RoomRateCalendar>()
            .HasOne(x => x.RatePlan)
            .WithMany(x => x.RoomRateCalendars)
            .HasForeignKey(x => x.RatePlanId);
        model.Entity<RoomRateCalendar>()
            .HasOne(x => x.TaxProfile)
            .WithMany()
            .HasForeignKey(x => x.TaxProfileId);

        model.Entity<RoomInventory>().ToTable("RoomInventories");
        model.Entity<RoomInventory>().HasKey(x => x.Id);
        model.Entity<RoomInventory>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<RoomInventory>().Property(x => x.AvailableRooms).ValueGeneratedOnAddOrUpdate();
        model.Entity<RoomInventory>()
            .HasIndex(x => new { x.HotelId, x.RoomTypeId, x.InventoryDate })
            .IsUnique();
        model.Entity<RoomInventory>()
            .HasOne(x => x.Hotel)
            .WithMany()
            .HasForeignKey(x => x.HotelId);
        model.Entity<RoomInventory>()
            .HasOne(x => x.RoomType)
            .WithMany()
            .HasForeignKey(x => x.RoomTypeId);

        model.Entity<Review>()
            .HasIndex(r => r.BookingId)
            .IsUnique();

        model.Entity<Booking>()
            .HasOne(b => b.Payment)
            .WithOne(p => p.Booking)
            .HasForeignKey<Payment>(p => p.BookingId);

        model.Entity<Booking>()
            .HasOne(b => b.Review)
            .WithOne(r => r.Booking)
            .HasForeignKey<Review>(r => r.BookingId);

        model.Entity<BookingRoom>()
            .HasOne(br => br.Booking)
            .WithMany(b => b.BookingRooms)
            .HasForeignKey(br => br.BookingId);

        model.Entity<BookingRoom>()
            .HasOne(br => br.Room)
            .WithMany(r => r.BookingRooms)
            .HasForeignKey(br => br.RoomId);

        model.Entity<Booking>()
            .HasOne(b => b.Hotel)
            .WithMany(h => h.Bookings)
            .HasForeignKey(b => b.HotelId)
            .OnDelete(DeleteBehavior.Restrict);

        model.Entity<Booking>()
            .HasOne(b => b.User)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        model.Entity<Review>()
            .HasOne(r => r.Hotel)
            .WithMany()
            .HasForeignKey(r => r.HotelId)
            .OnDelete(DeleteBehavior.Restrict);

        model.Entity<Review>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
