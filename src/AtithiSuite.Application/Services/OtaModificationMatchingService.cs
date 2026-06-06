using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaModificationMatchingService
{
    Task<OtaBookingReferenceRecord?> MatchAsync(OtaReservationImportRecord import, CancellationToken cancellationToken = default);
}

public sealed class OtaModificationMatchingService : IOtaModificationMatchingService
{
    private readonly IOtaRepository _repository;

    public OtaModificationMatchingService(IOtaRepository repository) => _repository = repository;

    public async Task<OtaBookingReferenceRecord?> MatchAsync(OtaReservationImportRecord import, CancellationToken cancellationToken = default)
    {
        var direct = await _repository.GetBookingReferenceAsync(import.OtaConnectionId, import.ExternalReservationId, cancellationToken);
        if (direct is not null)
        {
            return direct;
        }

        var sourceReference = await _repository.FindBookingReferenceByBookingSourceAsync(import.OtaConnectionId, import.ExternalReservationId, cancellationToken);
        if (sourceReference is not null)
        {
            return sourceReference;
        }

        var originalImports = await _repository.ListReservationImportsAsync(new OtaReservationImportQuery
        {
            HotelId = import.HotelId,
            OtaConnectionId = import.OtaConnectionId,
            Search = import.ExternalReservationId,
            PageNumber = 1,
            PageSize = 25
        }, cancellationToken);

        var originalCreate = originalImports.Items
            .Where(item => item.ReservationAction.Equals("Create", StringComparison.OrdinalIgnoreCase))
            .Where(item => item.ExternalReservationId.Equals(import.ExternalReservationId, StringComparison.OrdinalIgnoreCase))
            .Where(item => item.LinkedBookingId.HasValue)
            .OrderByDescending(item => item.ProcessedOnUtc ?? item.ModifiedOnUtc ?? item.CreatedOnUtc)
            .FirstOrDefault();

        if (originalCreate?.LinkedBookingId is not { } bookingId)
        {
            return null;
        }

        return new OtaBookingReferenceRecord
        {
            OtaBookingReferenceId = Guid.Empty,
            BookingId = bookingId,
            HotelId = originalCreate.HotelId,
            OtaConnectionId = originalCreate.OtaConnectionId,
            OtaChannelId = originalCreate.OtaChannelId,
            ExternalReservationId = originalCreate.ExternalReservationId,
            ExternalReservationCode = originalCreate.ExternalReservationCode,
            CreatedOnUtc = originalCreate.CreatedOnUtc
        };
    }
}
