using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.TestSupport;

public static class CustomerApiTestData
{
    public static readonly Guid CustomerUserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid NonOwnerCustomerUserId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    public static readonly Guid CustomerAccountId = Guid.Parse("cacacaca-caca-caca-caca-cacacacacaca");
    public static readonly Guid NonOwnerCustomerAccountId = Guid.Parse("abababab-abab-abab-abab-abababababab");
    public static readonly Guid CustomerId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    public static readonly Guid NonOwnerCustomerId = Guid.Parse("cdcdcdcd-cdcd-cdcd-cdcd-cdcdcdcdcdcd");
    public static readonly Guid GuestId = Guid.Parse("12121212-1212-1212-1212-121212121212");
    public static readonly Guid NonOwnerGuestId = Guid.Parse("34343434-3434-3434-3434-343434343434");
    public static readonly Guid BookingId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    public static readonly Guid NonOwnerBookingId = Guid.Parse("56565656-5656-5656-5656-565656565656");
    public static readonly Guid PublicHotelId = AmenityTestData.HotelId;
    public static readonly Guid PublicRoomTypeId = AmenityTestData.RoomTypeId;
    public static readonly Guid PublicRoomId = AmenityTestData.RoomId;
    public static readonly Guid PublicRatePlanId = Guid.Parse("51515151-5151-5151-5151-515151515151");
    public static readonly Guid PublicHotelAddressId = Guid.Parse("62626262-6262-6262-6262-626262626262");
    public static readonly Guid PublicOperationalSettingsId = Guid.Parse("73737373-7373-7373-7373-737373737373");
    public static readonly Guid PublicBookingPolicySettingsId = Guid.Parse("84848484-8484-8484-8484-848484848484");
    public static readonly Guid PublicBillingSettingsId = Guid.Parse("95959595-9595-9595-9595-959595959595");
    public static readonly DateOnly PublicCheckIn = new(2026, 7, 10);
    public static readonly DateOnly PublicCheckout = new(2026, 7, 12);
    public const int PublicBookingSourceId = 501;
    public const int PublicCustomerTypeId = 601;
    public const int PublicGuestTypeId = 701;
    public const int PublicTaxProfileId = 801;
    public const int PublicCancellationPolicyId = 901;
    public const string BookingNumber = "WEB-000123";
    public const string CustomerPermission = "customer.api.access";

    public static void SeedCustomerUser(AppDbContext context)
    {
        SeedCustomerIdentities(context);
    }

    public static void SeedCustomerIdentities(AppDbContext context)
    {
        var now = DateTime.UtcNow;
        EnsureUser(context, CustomerUserId, "Asha", "Patel", "asha@example.test", "+919876543210", now);
        EnsureUser(context, NonOwnerCustomerUserId, "Neel", "Shah", "neel@example.test", "+919812345678", now);
    }

    public static void SeedPublicHotelRoomRateData(AppDbContext context)
    {
        SeedCustomerIdentities(context);

        var now = DateTime.UtcNow;
        var hotel = context.Hotels.Local.FirstOrDefault(x => x.HotelId == PublicHotelId)
            ?? context.Hotels.FirstOrDefault(x => x.HotelId == PublicHotelId);
        if (hotel is null)
        {
            hotel = new Hotel
            {
                HotelId = PublicHotelId,
                OwnerId = AmenityTestData.OwnerId,
                HotelCode = "CUST-PUBLIC",
                CreatedAt = now,
                CreatedBy = AmenityTestData.OwnerId
            };
            context.Hotels.Add(hotel);
        }

        hotel.HotelName = "Atithi Customer Test Hotel";
        hotel.Description = "Customer-safe public hotel fixture.";
        hotel.StarRating = 4;
        hotel.DefaultCurrencyCode = "INR";
        hotel.DefaultLanguageCode = "en-IN";
        hotel.IsDefaultHotel = true;
        hotel.DisplayOrder = 1;
        hotel.Status = "Active";
        hotel.IsActive = true;
        hotel.IsDeleted = false;

        var roomType = context.RoomTypes.Local.FirstOrDefault(x => x.RoomTypeId == PublicRoomTypeId)
            ?? context.RoomTypes.FirstOrDefault(x => x.RoomTypeId == PublicRoomTypeId);
        if (roomType is null)
        {
            roomType = new RoomType
            {
                RoomTypeId = PublicRoomTypeId,
                HotelId = PublicHotelId,
                CreatedOnUtc = now
            };
            context.RoomTypes.Add(roomType);
        }

        roomType.HotelId = PublicHotelId;
        roomType.RoomTypeCode = "CUST-DLX";
        roomType.RoomTypeName = "Customer Deluxe Room";
        roomType.Name = "Customer Deluxe Room";
        roomType.Description = "Public customer fixture room type.";
        roomType.BaseOccupancy = 2;
        roomType.MaxOccupancy = 3;
        roomType.MaxAdults = 2;
        roomType.MaxChildren = 1;
        roomType.BaseRate = 4200;
        roomType.BasePrice = 4200;
        roomType.DisplayOrder = 1;
        roomType.Status = "Active";
        roomType.IsActive = true;
        roomType.IsDeleted = false;

        var room = context.Rooms.Local.FirstOrDefault(x => x.RoomId == PublicRoomId)
            ?? context.Rooms.FirstOrDefault(x => x.RoomId == PublicRoomId);
        if (room is null)
        {
            room = new Room
            {
                RoomId = PublicRoomId,
                RoomNumber = "101",
                CreatedOnUtc = now
            };
            context.Rooms.Add(room);
        }

        room.HotelId = PublicHotelId;
        room.RoomTypeId = PublicRoomTypeId;
        room.RoomDisplayName = "Customer Deluxe 101";
        room.IsActive = true;
        room.IsAvailableForBooking = true;
        room.OperationalStatus = "Active";
        room.HousekeepingStatus = "Clean";
        room.IsDeleted = false;

        AddOnce(context, context.HotelAddresses, x => x.Id == PublicHotelAddressId, new HotelAddress
        {
            Id = PublicHotelAddressId,
            HotelId = PublicHotelId,
            AddressLine1 = "Customer Road",
            City = "Pune",
            State = "Maharashtra",
            Country = "India",
            PostalCode = "411001",
            Latitude = 18.5204m,
            Longitude = 73.8567m,
            IsPrimary = true,
            Status = "Active",
            CreatedOnUtc = now
        });

        AddOnce(context, context.HotelOperationalSettings, x => x.Id == PublicOperationalSettingsId || x.HotelId == PublicHotelId, new HotelOperationalSettings
        {
            Id = PublicOperationalSettingsId,
            HotelId = PublicHotelId,
            DefaultCheckInTime = new TimeOnly(14, 0),
            DefaultCheckoutTime = new TimeOnly(11, 0),
            MinimumBookingNights = 1,
            MaximumBookingNights = 30,
            SameDayBookingAllowed = true,
            Status = "Active",
            CreatedOnUtc = now
        });

        AddOnce(context, context.HotelBookingPolicySettings, x => x.Id == PublicBookingPolicySettingsId || x.HotelId == PublicHotelId, new HotelBookingPolicySettings
        {
            Id = PublicBookingPolicySettingsId,
            HotelId = PublicHotelId,
            ChildrenAllowed = true,
            LocalIdAllowed = true,
            DefaultCancellationPolicyId = PublicCancellationPolicyId,
            TermsAndConditions = "Fixture terms for customer API tests.",
            Status = "Active",
            CreatedOnUtc = now
        });

        AddOnce(context, context.HotelBillingSettings, x => x.Id == PublicBillingSettingsId || x.HotelId == PublicHotelId, new HotelBillingSettings
        {
            Id = PublicBillingSettingsId,
            HotelId = PublicHotelId,
            TaxApplicable = true,
            DefaultTaxProfileId = PublicTaxProfileId,
            AllowPayAtHotel = true,
            AllowOnlinePayment = true,
            Status = "Active",
            CreatedOnUtc = now
        });

        AddOnce(context, context.BookingSources, x => x.Id == PublicBookingSourceId || x.BookingSourceCode == "CUSTOMER_WEB", new BookingSource
        {
            Id = PublicBookingSourceId,
            BookingSourceCode = "CUSTOMER_WEB",
            BookingSourceName = "Customer Website",
            SourceType = "Online",
            DisplayOrder = 1,
            Status = "Active",
            CreatedOnUtc = now
        });

        AddOnce(context, context.CustomerTypes, x => x.Id == PublicCustomerTypeId || x.CustomerTypeCode == "INDIVIDUAL", new CustomerType
        {
            Id = PublicCustomerTypeId,
            CustomerTypeCode = "INDIVIDUAL",
            CustomerTypeName = "Individual",
            DisplayOrder = 1,
            Status = "Active",
            CreatedOnUtc = now
        });

        AddOnce(context, context.GuestTypes, x => x.Id == PublicGuestTypeId || x.GuestTypeCode == "ADULT", new GuestType
        {
            Id = PublicGuestTypeId,
            GuestTypeCode = "ADULT",
            GuestTypeName = "Adult",
            DisplayOrder = 1,
            Status = "Active",
            CreatedOnUtc = now
        });

        AddOnce(context, context.TaxProfiles, x => x.Id == PublicTaxProfileId, new TaxProfile
        {
            Id = PublicTaxProfileId,
            TaxProfileCode = "CUST_GST12",
            TaxProfileName = "Customer GST 12",
            TaxPercentage = 12,
            TaxType = "GST",
            EffectiveFrom = new DateOnly(2026, 1, 1),
            Status = "Active"
        });

        AddOnce(context, context.CancellationPolicies, x => x.Id == PublicCancellationPolicyId, new CancellationPolicy
        {
            Id = PublicCancellationPolicyId,
            PolicyCode = "CUST_FLEX",
            PolicyName = "Customer Flexible",
            Description = "Free cancellation before configured cutoff.",
            FreeCancellationBeforeHours = 24,
            CancellationChargeType = "None",
            CancellationChargeValue = 0,
            NoShowChargeType = "Flat",
            NoShowChargeValue = 1000,
            RefundAllowed = true,
            Status = "Active"
        });

        AddOnce(context, context.RatePlans, x => x.Id == PublicRatePlanId, new RatePlan
        {
            Id = PublicRatePlanId,
            HotelId = PublicHotelId,
            RatePlanCode = "CUST_BAR",
            RatePlanName = "Customer Best Available Rate",
            CancellationPolicyId = PublicCancellationPolicyId,
            IsRefundable = true,
            PayAtHotelAllowed = true,
            OnlinePaymentRequired = false,
            DisplayOrder = 1,
            Status = "Active",
            CreatedOnUtc = now
        });

        foreach (var date in PublicStayDates())
        {
            AddOnce(context, context.RoomInventories, x => x.HotelId == PublicHotelId && x.RoomTypeId == PublicRoomTypeId && x.InventoryDate == date, new RoomInventory
            {
                Id = Guid.NewGuid(),
                HotelId = PublicHotelId,
                RoomTypeId = PublicRoomTypeId,
                InventoryDate = date,
                TotalRooms = 6,
                BookedRooms = 1,
                BlockedRooms = 0,
                StopSell = false,
                Status = "Active",
                CreatedOnUtc = now
            });

            AddOnce(context, context.RoomRateCalendars, x => x.HotelId == PublicHotelId && x.RoomTypeId == PublicRoomTypeId && x.RatePlanId == PublicRatePlanId && x.RateDate == date, new RoomRateCalendar
            {
                Id = Guid.NewGuid(),
                HotelId = PublicHotelId,
                RoomTypeId = PublicRoomTypeId,
                RatePlanId = PublicRatePlanId,
                RateDate = date,
                BaseRate = 4200,
                TaxProfileId = PublicTaxProfileId,
                StopSell = false,
                Status = "Active",
                CreatedOnUtc = now
            });
        }
    }

    public static IEnumerable<DateOnly> PublicStayDates()
    {
        for (var date = PublicCheckIn; date < PublicCheckout; date = date.AddDays(1))
        {
            yield return date;
        }
    }

    public static HttpClient WithCustomerIdentity(this HttpClient client, Guid? userId = null, Guid? customerAccountId = null)
    {
        SetHeader(client, TestAuthHandler.RolesHeader, "Customer");
        SetHeader(client, TestAuthHandler.UserIdHeader, (userId ?? CustomerUserId).ToString());
        SetHeader(client, TestAuthHandler.CustomerAccountIdHeader, (customerAccountId ?? CustomerAccountId).ToString());
        SetHeader(client, TestAuthHandler.PermissionsHeader, CustomerPermission);
        return client;
    }

    public static HttpClient WithNonOwnerCustomerIdentity(this HttpClient client)
    {
        return client.WithCustomerIdentity(NonOwnerCustomerUserId, NonOwnerCustomerAccountId);
    }

    public static HttpClient WithCustomerPermissions(this HttpClient client, params string[] permissions)
    {
        SetHeader(client, TestAuthHandler.PermissionsHeader, string.Join(",", permissions.Length == 0 ? [CustomerPermission] : permissions));
        return client;
    }

    private static void EnsureUser(AppDbContext context, Guid userId, string firstName, string lastName, string email, string phone, DateTime now)
    {
        if (context.Users.Local.Any(x => x.UserId == userId) || context.Users.Any(x => x.UserId == userId))
        {
            return;
        }

        context.Users.Add(new User
        {
            UserId = userId,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Phone = phone,
            PasswordHash = "not-used",
            IsActive = true,
            CreatedAt = now
        });
    }

    private static void AddOnce<TEntity>(AppDbContext context, Microsoft.EntityFrameworkCore.DbSet<TEntity> set, Func<TEntity, bool> exists, TEntity entity)
        where TEntity : class
    {
        if (set.Local.Any(exists) || set.Any(exists))
        {
            return;
        }

        set.Add(entity);
    }

    private static void SetHeader(HttpClient client, string name, string value)
    {
        client.DefaultRequestHeaders.Remove(name);
        client.DefaultRequestHeaders.Add(name, value);
    }
}
