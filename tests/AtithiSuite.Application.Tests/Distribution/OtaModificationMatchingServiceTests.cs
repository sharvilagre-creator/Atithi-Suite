using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaModificationMatchingServiceTests
{
    [Fact]
    public async Task MatchAsync_UsesOtaBookingReferenceFirst()
    {
        var repository = new FakeOtaRepository();
        var reference = Reference(repository, "res-1", Guid.NewGuid());
        repository.References.Add(reference);
        var service = new OtaModificationMatchingService(repository);

        var result = await service.MatchAsync(Import(repository, "res-1"));

        Assert.Same(reference, result);
    }

    [Fact]
    public async Task MatchAsync_UsesOriginalCreateImportWhenReferenceIsMissing()
    {
        var repository = new FakeOtaRepository();
        var bookingId = Guid.NewGuid();
        repository.Imports.Add(new OtaReservationImportRecord
        {
            OtaReservationImportId = Guid.NewGuid(),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            ReservationAction = "Create",
            ExternalReservationId = "res-create",
            LinkedBookingId = bookingId,
            CreatedOnUtc = DateTime.UtcNow
        });
        var service = new OtaModificationMatchingService(repository);

        var result = await service.MatchAsync(Import(repository, "res-create"));

        Assert.NotNull(result);
        Assert.Equal(bookingId, result!.BookingId);
        Assert.Equal("res-create", result.ExternalReservationId);
    }

    [Fact]
    public async Task MatchAsync_DoesNotFallbackToGuestOrDateOnlyMatch()
    {
        var repository = new FakeOtaRepository();
        repository.Imports.Add(new OtaReservationImportRecord
        {
            OtaReservationImportId = Guid.NewGuid(),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            ReservationAction = "Create",
            ExternalReservationId = "different-reservation",
            GuestName = "Ada Lovelace",
            CheckInDate = new DateOnly(2026, 6, 1),
            CheckoutDate = new DateOnly(2026, 6, 3),
            LinkedBookingId = Guid.NewGuid(),
            CreatedOnUtc = DateTime.UtcNow
        });
        var service = new OtaModificationMatchingService(repository);

        var result = await service.MatchAsync(Import(repository, "missing-reservation"));

        Assert.Null(result);
    }

    private static OtaReservationImportRecord Import(FakeOtaRepository repository, string externalReservationId) => new()
    {
        OtaReservationImportId = Guid.NewGuid(),
        OtaConnectionId = repository.Connection.OtaConnectionId,
        HotelId = repository.Connection.HotelId,
        OtaChannelId = repository.Connection.OtaChannelId,
        ReservationAction = "Modify",
        ExternalReservationId = externalReservationId,
        GuestName = "Ada Lovelace",
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 3)
    };

    private static OtaBookingReferenceRecord Reference(FakeOtaRepository repository, string externalReservationId, Guid bookingId) => new()
    {
        OtaBookingReferenceId = Guid.NewGuid(),
        BookingId = bookingId,
        HotelId = repository.Connection.HotelId,
        OtaConnectionId = repository.Connection.OtaConnectionId,
        OtaChannelId = repository.Connection.OtaChannelId,
        ExternalReservationId = externalReservationId
    };
}
