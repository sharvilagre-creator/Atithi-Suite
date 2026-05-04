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
    public DbSet<TaxProfile> TaxProfiles => Set<TaxProfile>();
    public DbSet<CancellationPolicy> CancellationPolicies => Set<CancellationPolicy>();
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
            .WithMany()
            .HasForeignKey(x => x.HotelId);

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
