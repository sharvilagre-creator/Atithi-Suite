using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaModificationValidationServiceTests
{
    [Fact]
    public async Task Validate_ReturnsCriticalErrorWhenBookingReferenceIsMissing()
    {
        var service = new OtaModificationValidationService(new FakeOtaRepository());

        var result = await service.ValidateAsync(Import(), null, []);

        Assert.Equal("Invalid", result.ValidationStatus);
        Assert.Contains(result.Errors, error => error.Code == "BOOKING_NOT_FOUND" && error.Severity == "Critical");
    }

    [Fact]
    public async Task Validate_BlocksMissingRoomAndRateMappings()
    {
        var repository = new FakeOtaRepository { MappingComplete = false };
        var service = new OtaModificationValidationService(repository);

        var result = await service.ValidateAsync(Import(), Reference(repository), []);

        Assert.Equal("Invalid", result.ValidationStatus);
        Assert.Contains(result.Errors, error => error.Code == "ROOM_MAPPING_MISSING");
        Assert.Contains(result.Errors, error => error.Code == "RATE_MAPPING_MISSING");
    }

    [Fact]
    public async Task Validate_BlocksInvalidDatesCurrencyAndUnlinkedInventoryChange()
    {
        var service = new OtaModificationValidationService(new FakeOtaRepository());
        var import = Import();
        import.CheckoutDate = import.CheckInDate;
        import.CurrencyCode = "USD";

        var result = await service.ValidateAsync(import, null, [new OtaModificationChangeDto { RequiresInventoryRecheck = true }]);

        Assert.Contains(result.Errors, error => error.Code == "BOOKING_STATUS_NOT_ALLOWED");
        Assert.Contains(result.Errors, error => error.Code == "CURRENCY_MISMATCH");
        Assert.Contains(result.Errors, error => error.Code == "INVENTORY_NOT_AVAILABLE");
    }

    [Fact]
    public async Task Validate_ReturnsValidWhenReferenceMappingsDatesAndCurrencyAreSafe()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaModificationValidationService(repository);

        var result = await service.ValidateAsync(Import(), Reference(repository), []);

        Assert.Equal("Valid", result.ValidationStatus);
        Assert.Empty(result.Errors);
    }

    private static OtaReservationImportRecord Import() => new()
    {
        OtaReservationImportId = Guid.NewGuid(),
        OtaConnectionId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 1,
        ReservationAction = "Modify",
        ExternalReservationId = "res-1",
        ExternalRoomTypeCode = "DLX",
        ExternalRatePlanCode = "BAR",
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 3),
        CurrencyCode = "INR"
    };

    private static OtaBookingReferenceRecord Reference(FakeOtaRepository repository) => new()
    {
        OtaBookingReferenceId = Guid.NewGuid(),
        BookingId = Guid.NewGuid(),
        HotelId = repository.Connection.HotelId,
        OtaConnectionId = repository.Connection.OtaConnectionId,
        OtaChannelId = repository.Connection.OtaChannelId,
        ExternalReservationId = "res-1"
    };
}
