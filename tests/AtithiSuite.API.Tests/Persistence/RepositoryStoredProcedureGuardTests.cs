using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Persistence;

public sealed class RepositoryStoredProcedureGuardTests
{
    private static readonly string SaveChanges = "Save" + "ChangesAsync";

    [Fact]
    public void Converted_repositories_use_dapper_stored_procedure_command_type()
    {
        var repositories = new[]
        {
            "AuditLogRepository.cs",
            "AmenityLookupRepository.cs",
            "AmenityMasterRepository.cs",
            "AvailabilitySearchRepository.cs",
            "BackgroundJobRepository.cs",
            "BookingRepository.cs",
            "BookingQuoteRepository.cs",
            "BookingPlannerRepository.cs",
            "BillingPromotionsRepository.cs",
            "CommunicationRepository.cs",
            "GuestCustomerRepository.cs",
            "HotelPropertyManagementRepository.cs",
            "HotelRepository.cs",
            "OtaBookingImportLookupRepository.cs",
            "RateInventoryRepository.cs",
            "RefreshTokenRepository.cs",
            "ReviewRepository.cs",
            "RoomSetupRepository.cs",
            "UserRepository.cs",
            "RoomRepository.cs",
            "SourceChannelRepository.cs",
            "ThemeMasterRepository.cs"
        };

        foreach (var repository in repositories)
        {
            var source = RepositorySourceAssertions.ReadSource(
                "src",
                "AtithiSuite.Infrastructure",
                "Repositories",
                repository);

            RepositorySourceAssertions.AssertContainsAll(source, "CommandType.StoredProcedure");
            RepositorySourceAssertions.AssertNotContainsAny(source, "TestDataStore", SaveChanges);
        }
    }

    [Fact]
    public void US2_payment_and_customer_repositories_keep_hotel_specific_scope()
    {
        var customerSource = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "CustomerBookingRepository.cs");
        var bookingPaymentSource = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "BookingPaymentRepository.cs");
        var paymentGatewaySource = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "PaymentGatewayRepository.cs");

        RepositorySourceAssertions.AssertContainsAll(
            customerSource,
            "GetPublicHotelAsync(Guid hotelId",
            "GetPublicHotelRoomsAsync(Guid hotelId",
            "GetPublicRoomTypeAsync(Guid hotelId",
            "WHERE h.HotelId = @HotelId");
        RepositorySourceAssertions.AssertContainsAll(
            bookingPaymentSource,
            "WHERE b.HotelId = @HotelId",
            "parameters.Add(\"HotelId\", command.HotelId)",
            "WHERE HotelId = @HotelId");
        RepositorySourceAssertions.AssertContainsAll(
            paymentGatewaySource,
            "WHERE s.HotelId = @HotelId",
            "WHERE HotelId = @HotelId",
            "Payment gateway setting does not belong to this hotel.",
            "WHERE Id = @Id AND HotelId = @HotelId",
            "if (query.HotelId.HasValue)");
        RepositorySourceAssertions.AssertNotContainsAny(paymentGatewaySource, "SET HotelId = @HotelId,");
    }
}
