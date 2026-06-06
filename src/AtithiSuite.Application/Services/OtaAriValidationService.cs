using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaAriValidationService
{
    Task<IReadOnlyList<OtaAriValidationErrorRecord>> ValidateAsync(OtaHotelConnectionRecord connection, OtaAriUpdateRequest request, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaAriValidationErrorDto>> ListValidationErrorsAsync(OtaAriValidationErrorQuery query, CancellationToken cancellationToken = default);
    Task<OtaAriValidationErrorDto?> ResolveAsync(Guid validationErrorId, OtaAriValidationResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaAriValidationService : IOtaAriValidationService
{
    private readonly IOtaRepository _repository;
    private readonly IOtaProviderPolicyService _providerPolicy;

    public OtaAriValidationService(IOtaRepository repository, IOtaProviderPolicyService? providerPolicy = null)
    {
        _repository = repository;
        _providerPolicy = providerPolicy ?? new OtaProviderPolicyService(repository);
    }

    public async Task<IReadOnlyList<OtaAriValidationErrorRecord>> ValidateAsync(OtaHotelConnectionRecord connection, OtaAriUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var created = new List<OtaAriValidationErrorRecord>();
        foreach (var issue in await _providerPolicy.ValidateAriAsync(connection, request, cancellationToken))
        {
            created.Add(await RecordAsync(connection, issue.RoomTypeId, issue.RatePlanId, issue.FromDate, issue.ToDate, issue.ErrorCode, issue.ErrorMessage, cancellationToken));
        }

        if (request.Rooms.Count == 0)
        {
            created.Add(await RecordAsync(connection, null, null, request.FromDate, request.ToDate, "OTA_ARI_ROOM_MAPPING_MISSING", "No active OTA room mapping exists for this ARI request.", cancellationToken));
            return created;
        }

        if (!string.IsNullOrWhiteSpace(request.CurrencyCode) &&
            !request.CurrencyCode.Equals("INR", StringComparison.OrdinalIgnoreCase))
        {
            created.Add(await RecordAsync(connection, null, null, request.FromDate, request.ToDate, "OTA_ARI_CURRENCY_MISMATCH", "ARI currency does not match the hotel currency configured for PMS rates.", cancellationToken));
        }

        foreach (var room in request.Rooms)
        {
            if (string.IsNullOrWhiteSpace(room.ExternalRoomTypeCode))
            {
                created.Add(await RecordAsync(connection, room.RoomTypeId, null, request.FromDate, request.ToDate, "OTA_ARI_ROOM_MAPPING_MISSING", "OTA room type code is missing.", cancellationToken));
            }

            if (!request.SyncType.Equals("Availability", StringComparison.OrdinalIgnoreCase) &&
                room.Dates.Any(date => date.Rates.Count == 0))
            {
                created.Add(await RecordAsync(connection, room.RoomTypeId, null, request.FromDate, request.ToDate, "OTA_ARI_RATE_MAPPING_MISSING", "OTA rate plan mapping is missing for one or more dates.", cancellationToken));
            }

            var invalidAvailability = room.Dates.FirstOrDefault(date => date.RoomsToSell < 0);
            if (invalidAvailability is not null)
            {
                created.Add(await RecordAsync(connection, room.RoomTypeId, null, invalidAvailability.Date, invalidAvailability.Date, "OTA_ARI_NEGATIVE_AVAILABILITY", "Rooms to sell cannot be negative.", cancellationToken));
            }

            foreach (var date in room.Dates)
            {
                foreach (var rate in date.Rates)
                {
                    if (!request.SyncType.Equals("Availability", StringComparison.OrdinalIgnoreCase) && rate.Price is null or <= 0)
                    {
                        created.Add(await RecordAsync(connection, room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "OTA_ARI_RATE_MISSING", "A positive PMS rate is required before ARI rate sync.", cancellationToken));
                    }

                    if (rate.MinimumStay.HasValue && rate.MaximumStay.HasValue && rate.MinimumStay.Value > rate.MaximumStay.Value)
                    {
                        created.Add(await RecordAsync(connection, room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "OTA_ARI_RESTRICTION_CONFLICT", "Minimum stay cannot exceed maximum stay for ARI restrictions.", cancellationToken));
                    }
                }
            }
        }

        return created;
    }

    public async Task<OtaPagedResult<OtaAriValidationErrorDto>> ListValidationErrorsAsync(OtaAriValidationErrorQuery query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListAriValidationErrorsAsync(query, cancellationToken);
        return new OtaPagedResult<OtaAriValidationErrorDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaAriValidationErrorDto?> ResolveAsync(Guid validationErrorId, OtaAriValidationResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var record = await _repository.ResolveAriValidationErrorAsync(new ResolveOtaAriValidationErrorCommand
        {
            OtaAriValidationErrorId = validationErrorId,
            ResolutionStatus = string.IsNullOrWhiteSpace(request.ResolutionStatus) ? "Resolved" : request.ResolutionStatus.Trim(),
            ResolutionRemarks = request.Remarks,
            ActorId = actorId
        }, cancellationToken);

        return record is null ? null : Map(record);
    }

    private async Task<OtaAriValidationErrorRecord> RecordAsync(
        OtaHotelConnectionRecord connection,
        Guid? roomTypeId,
        Guid? ratePlanId,
        DateOnly? fromDate,
        DateOnly? toDate,
        string errorCode,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        var id = await _repository.RecordAriValidationErrorAsync(new RecordOtaAriValidationErrorCommand
        {
            OtaConnectionId = connection.OtaConnectionId,
            HotelId = connection.HotelId,
            OtaChannelId = connection.OtaChannelId,
            RoomTypeId = roomTypeId,
            RatePlanId = ratePlanId,
            FromDate = fromDate,
            ToDate = toDate,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage
        }, cancellationToken);

        return new OtaAriValidationErrorRecord
        {
            OtaAriValidationErrorId = id,
            OtaConnectionId = connection.OtaConnectionId,
            HotelId = connection.HotelId,
            OtaChannelId = connection.OtaChannelId,
            RoomTypeId = roomTypeId,
            RatePlanId = ratePlanId,
            FromDate = fromDate,
            ToDate = toDate,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage,
            ResolutionStatus = "Open",
            CreatedOnUtc = DateTime.UtcNow
        };
    }

    private static OtaAriValidationErrorDto Map(OtaAriValidationErrorRecord record) => new()
    {
        ValidationErrorId = record.OtaAriValidationErrorId,
        ConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        RoomTypeId = record.RoomTypeId,
        RatePlanId = record.RatePlanId,
        FromDate = record.FromDate,
        ToDate = record.ToDate,
        ErrorCode = record.ErrorCode,
        ErrorMessage = record.ErrorMessage,
        ResolutionStatus = record.ResolutionStatus,
        CreatedOnUtc = record.CreatedOnUtc
    };

}
