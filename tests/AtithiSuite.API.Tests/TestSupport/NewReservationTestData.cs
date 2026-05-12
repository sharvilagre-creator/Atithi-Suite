using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.TestSupport;

public static class NewReservationSeedNotes
{
    public const string FeatureName = "New Reservation / Booking";
    public static readonly Guid HotelId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid ActorUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid RoomTypeId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000101");
    public static readonly Guid RatePlanId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000002101");
    public static readonly Guid CorporateCustomerId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000003001");
    public static readonly Guid TravelAgentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000004001");
    public static readonly Guid OtaPartnerId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000004002");

    public const int BookingSourceId = 1;
    public const int WebsiteBookingSourceId = 1;
    public const int FrontDeskBookingSourceId = 2;
    public const int PhoneBookingSourceId = 3;
    public const int WalkInBookingSourceId = 4;
    public const int OtaBookingSourceId = 5;
    public const int TravelAgentBookingSourceId = 6;
    public const int CorporateBookingSourceId = 7;

    public const int CustomerTypeId = 1;
    public const int IndividualCustomerTypeId = 1;
    public const int CorporateCustomerTypeId = 2;
    public const int TravelAgentCustomerTypeId = 3;
    public const int OtaCustomerTypeId = 4;
    public const int WalkInCustomerTypeId = 5;
    public const int StaffBookingCustomerTypeId = 6;

    public const int GuestTypeId = 1;
    public const int PrimaryAdultGuestTypeId = 1;
    public const int AdultGuestTypeId = 2;
    public const int ChildGuestTypeId = 3;
    public const int InfantGuestTypeId = 4;

    public const int GuestCategoryId = 1;
    public const int DocumentTypeId = 1;
    public const int PaymentMethodId = 1;
    public const int CancellationPolicyId = 1;
    public const string CurrencyCode = "INR";
    public const string BookingSequenceType = "Booking";
    public const string OtaSourceReferenceNumber = "BCOM-882712";

    public static void SeedMasters(AppDbContext context)
    {
        var now = DateTime.UtcNow;

        AddIfMissing(context.CustomerTypes, x => x.Id == IndividualCustomerTypeId, new CustomerType { Id = IndividualCustomerTypeId, CustomerTypeCode = "INDIVIDUAL", CustomerTypeName = "Individual", DisplayOrder = 1, CreatedOnUtc = now });
        AddIfMissing(context.CustomerTypes, x => x.Id == CorporateCustomerTypeId, new CustomerType { Id = CorporateCustomerTypeId, CustomerTypeCode = "CORPORATE", CustomerTypeName = "Corporate", DisplayOrder = 2, CreatedOnUtc = now });
        AddIfMissing(context.CustomerTypes, x => x.Id == TravelAgentCustomerTypeId, new CustomerType { Id = TravelAgentCustomerTypeId, CustomerTypeCode = "TRAVEL_AGENT", CustomerTypeName = "Travel Agent", DisplayOrder = 3, CreatedOnUtc = now });
        AddIfMissing(context.CustomerTypes, x => x.Id == OtaCustomerTypeId, new CustomerType { Id = OtaCustomerTypeId, CustomerTypeCode = "OTA", CustomerTypeName = "OTA", DisplayOrder = 4, CreatedOnUtc = now });
        AddIfMissing(context.CustomerTypes, x => x.Id == WalkInCustomerTypeId, new CustomerType { Id = WalkInCustomerTypeId, CustomerTypeCode = "WALK_IN", CustomerTypeName = "Walk-in", DisplayOrder = 5, CreatedOnUtc = now });
        AddIfMissing(context.CustomerTypes, x => x.Id == StaffBookingCustomerTypeId, new CustomerType { Id = StaffBookingCustomerTypeId, CustomerTypeCode = "STAFF", CustomerTypeName = "Staff Booking", DisplayOrder = 6, CreatedOnUtc = now });

        AddIfMissing(context.GuestTypes, x => x.Id == PrimaryAdultGuestTypeId, new GuestType { Id = PrimaryAdultGuestTypeId, GuestTypeCode = "PRIMARY_ADULT", GuestTypeName = "Primary Adult", DisplayOrder = 1, CreatedOnUtc = now });
        AddIfMissing(context.GuestTypes, x => x.Id == AdultGuestTypeId, new GuestType { Id = AdultGuestTypeId, GuestTypeCode = "ADULT", GuestTypeName = "Adult", DisplayOrder = 2, CreatedOnUtc = now });
        AddIfMissing(context.GuestTypes, x => x.Id == ChildGuestTypeId, new GuestType { Id = ChildGuestTypeId, GuestTypeCode = "CHILD", GuestTypeName = "Child", DisplayOrder = 3, CreatedOnUtc = now });
        AddIfMissing(context.GuestTypes, x => x.Id == InfantGuestTypeId, new GuestType { Id = InfantGuestTypeId, GuestTypeCode = "INFANT", GuestTypeName = "Infant", DisplayOrder = 4, CreatedOnUtc = now });
        AddIfMissing(context.GuestCategories, x => x.Id == GuestCategoryId, new GuestCategory { Id = GuestCategoryId, GuestCategoryCode = "REGULAR", GuestCategoryName = "Regular", DisplayOrder = 1, CreatedOnUtc = now });
        AddIfMissing(context.DocumentTypes, x => x.Id == DocumentTypeId, new DocumentType { Id = DocumentTypeId, DocumentTypeCode = "AADHAAR", DocumentTypeName = "Aadhaar", Country = "India", DisplayOrder = 1, CreatedOnUtc = now });

        AddIfMissing(context.BookingSources, x => x.Id == WebsiteBookingSourceId, new BookingSource { Id = WebsiteBookingSourceId, BookingSourceCode = "WEBSITE", BookingSourceName = "Website", SourceType = "Website", DisplayOrder = 1, CreatedOnUtc = now });
        AddIfMissing(context.BookingSources, x => x.Id == FrontDeskBookingSourceId, new BookingSource { Id = FrontDeskBookingSourceId, BookingSourceCode = "FRONT_DESK", BookingSourceName = "Front Desk", SourceType = "Internal", DisplayOrder = 2, CreatedOnUtc = now });
        AddIfMissing(context.BookingSources, x => x.Id == PhoneBookingSourceId, new BookingSource { Id = PhoneBookingSourceId, BookingSourceCode = "PHONE", BookingSourceName = "Phone", SourceType = "Direct", DisplayOrder = 3, CreatedOnUtc = now });
        AddIfMissing(context.BookingSources, x => x.Id == WalkInBookingSourceId, new BookingSource { Id = WalkInBookingSourceId, BookingSourceCode = "WALK_IN", BookingSourceName = "Walk-in", SourceType = "Direct", DisplayOrder = 4, CreatedOnUtc = now });
        AddIfMissing(context.BookingSources, x => x.Id == OtaBookingSourceId, new BookingSource { Id = OtaBookingSourceId, BookingSourceCode = "OTA", BookingSourceName = "OTA", SourceType = "OTA", CommissionApplicable = true, DisplayOrder = 5, CreatedOnUtc = now });
        AddIfMissing(context.BookingSources, x => x.Id == TravelAgentBookingSourceId, new BookingSource { Id = TravelAgentBookingSourceId, BookingSourceCode = "TRAVEL_AGENT", BookingSourceName = "Travel Agent", SourceType = "Agent", CommissionApplicable = true, DisplayOrder = 6, CreatedOnUtc = now });
        AddIfMissing(context.BookingSources, x => x.Id == CorporateBookingSourceId, new BookingSource { Id = CorporateBookingSourceId, BookingSourceCode = "CORPORATE", BookingSourceName = "Corporate", SourceType = "Corporate", DisplayOrder = 7, CreatedOnUtc = now });

        AddIfMissing(context.PaymentMethods, x => x.Id == PaymentMethodId, new PaymentMethod { Id = PaymentMethodId, PaymentMethodCode = "CASH", PaymentMethodName = "Cash", DisplayOrder = 1, CreatedOnUtc = now });
        AddIfMissing(context.CorporateCustomers, x => x.Id == CorporateCustomerId, new CorporateCustomer { Id = CorporateCustomerId, HotelId = HotelId, CorporateCode = "CORP-001", CompanyName = "Atithi Corporate", ContactPersonName = "Priya Sharma", CreditLimit = 100000, PaymentTermsDays = 30, CreatedOnUtc = now });
        AddIfMissing(context.TravelAgents, x => x.Id == TravelAgentId, new TravelAgent { Id = TravelAgentId, HotelId = HotelId, AgentCode = "TA-001", AgentName = "Atithi Travel", AgentType = "TravelAgent", CommissionType = "Percentage", CommissionValue = 10, CreatedOnUtc = now });
        AddIfMissing(context.TravelAgents, x => x.Id == OtaPartnerId, new TravelAgent { Id = OtaPartnerId, HotelId = HotelId, AgentCode = "BCOM", AgentName = "Booking.com", AgentType = "OTA", CommissionType = "Percentage", CommissionValue = 15, ExternalAgentCode = "BOOKING", CreatedOnUtc = now });
        AddIfMissing(context.HotelNumberSequences, x => x.HotelId == HotelId && x.SequenceType == BookingSequenceType, new HotelNumberSequence { Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000005001"), HotelId = HotelId, SequenceType = BookingSequenceType, Prefix = "BK-", StartingNumber = 1, CurrentNumber = 0, NumberLength = 6, ResetFrequency = "Never", Status = "Active", CreatedOnUtc = now });

        for (var offset = 0; offset < 14; offset++)
        {
            var inventoryDate = new DateOnly(2026, 6, 1).AddDays(offset);
            AddIfMissing(context.RoomInventories, x => x.HotelId == HotelId && x.RoomTypeId == RoomTypeId && x.InventoryDate == inventoryDate, new RoomInventory { Id = Guid.Parse($"aaaaaaaa-0000-0000-0000-00000001{offset:0000}"), HotelId = HotelId, RoomTypeId = RoomTypeId, InventoryDate = inventoryDate, TotalRooms = 10, BookedRooms = 0, BlockedRooms = 0, Status = "Active", CreatedOnUtc = now });
        }
    }

    private static void AddIfMissing<TEntity>(Microsoft.EntityFrameworkCore.DbSet<TEntity> set, Func<TEntity, bool> predicate, TEntity entity)
        where TEntity : class
    {
        if (!set.Local.Any(predicate) && !set.AsEnumerable().Any(predicate))
        {
            set.Add(entity);
        }
    }
}
