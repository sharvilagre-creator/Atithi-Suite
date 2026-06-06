using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Core.Queries;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Extensions.Logging;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public class HotelRepository : IHotelRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;
    private readonly ILogger<HotelRepository> _logger;

    public HotelRepository(
        IDbConnectionFactory db,
        IAsyncPolicy retry,
        ILogger<HotelRepository> logger)
    {
        _db = db;
        _retry = retry;
        _logger = logger;
    }

    public async Task<Hotel?> GetByIdAsync(Guid hotelId)
    {
        using var connection = _db.CreateConnection();
        return await LoadHotelGraphAsync(
            connection,
            "dbo.sp_PropertySetup_Hotels_LegacyGet",
            new { HotelId = hotelId });
    }

    public async Task<List<Hotel>> GetByOwnerAsync(Guid ownerId)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_PropertySetup_Hotels_LegacyListByOwner",
            new { OwnerId = ownerId },
            commandType: CommandType.StoredProcedure));

        var hotels = (await multi.ReadAsync<Hotel>()).ToList();
        var addresses = (await multi.ReadAsync<HotelAddress>()).ToList();
        var settings = (await multi.ReadAsync<HotelOperationalSettings>()).ToList();

        foreach (var hotel in hotels)
        {
            hotel.Addresses = addresses.Where(address => address.HotelId == hotel.HotelId).ToList();
            hotel.OperationalSettings = settings.FirstOrDefault(setting => setting.HotelId == hotel.HotelId);
        }

        return hotels;
    }

    public async Task<Guid> CreateAsync(Hotel hotel)
    {
        hotel.HotelId = hotel.HotelId == Guid.Empty ? Guid.NewGuid() : hotel.HotelId;
        hotel.CreatedAt = DateTime.UtcNow;

        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_PropertySetup_Hotels_LegacyCreate",
            ToHotelParameters(hotel),
            commandType: CommandType.StoredProcedure));

        _logger.LogInformation("Hotel created {HotelId}", hotel.HotelId);
        return hotel.HotelId;
    }

    public async Task UpdateAsync(Hotel hotel)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_PropertySetup_Hotels_LegacyUpdate",
            ToHotelParameters(hotel),
            commandType: CommandType.StoredProcedure));
    }

    public async Task DeleteAsync(Guid hotelId)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_PropertySetup_Hotels_LegacyDelete",
            new { HotelId = hotelId },
            commandType: CommandType.StoredProcedure));
    }

    public async Task<bool> DeactivateAsync(Guid hotelId)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_PropertySetup_Hotels_LegacyDeactivate",
            new { HotelId = hotelId, DeletedOnUtc = DateTime.UtcNow },
            commandType: CommandType.StoredProcedure));

        return affected > 0;
    }

    public async Task<int?> GetPropertyTypeIdByCodeAsync(string propertyTypeCode)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<int?>(new CommandDefinition(
            "dbo.sp_PropertySetup_PropertyTypes_GetIdByCode",
            new { PropertyTypeCode = NormalizeCode(propertyTypeCode), PropertyTypeName = propertyTypeCode },
            commandType: CommandType.StoredProcedure));
    }

    public async Task<int?> GetTimeZoneIdByCodeAsync(string timeZoneCode)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<int?>(new CommandDefinition(
            "dbo.sp_PropertySetup_TimeZones_GetIdByCode",
            new { TimeZoneCode = timeZoneCode },
            commandType: CommandType.StoredProcedure));
    }

    public async Task<List<HotelSearchResult>> SearchAsync(HotelSearchRequest request)
    {
        return await _retry.ExecuteAsync(async () =>
        {
            using var conn = _db.CreateConnection();
            var results = await conn.QueryAsync<HotelSearchResult>(new CommandDefinition(
                "dbo.sp_Hotels_Search",
                new
                {
                    request.City,
                    CheckIn = request.CheckIn.ToDateTime(TimeOnly.MinValue),
                    CheckOut = request.CheckOut.ToDateTime(TimeOnly.MinValue),
                    request.Adults,
                    RoomCount = request.Rooms
                },
                commandType: CommandType.StoredProcedure));
            return results.ToList();
        });
    }

    private static async Task<Hotel?> LoadHotelGraphAsync(IDbConnection connection, string procedureName, object parameters)
    {
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            procedureName,
            parameters,
            commandType: CommandType.StoredProcedure));

        var hotel = await multi.ReadSingleOrDefaultAsync<Hotel>();
        if (hotel is null)
        {
            return null;
        }

        hotel.Addresses = (await multi.ReadAsync<HotelAddress>()).ToList();
        hotel.OperationalSettings = await multi.ReadSingleOrDefaultAsync<HotelOperationalSettings>();
        var hotelAmenities = (await multi.ReadAsync<HotelAmenity>()).ToList();
        var amenities = (await multi.ReadAsync<Amenity>()).ToDictionary(amenity => amenity.AmenityId);
        foreach (var hotelAmenity in hotelAmenities)
        {
            if (amenities.TryGetValue(hotelAmenity.AmenityId, out var amenity))
            {
                hotelAmenity.Amenity = amenity;
            }
        }

        hotel.HotelAmenities = hotelAmenities;
        hotel.RoomTypes = (await multi.ReadAsync<RoomType>()).ToList();
        return hotel;
    }

    private static object ToHotelParameters(Hotel hotel) => new
    {
        hotel.HotelId,
        hotel.OwnerId,
        hotel.HotelCode,
        hotel.Name,
        hotel.LegalName,
        hotel.PropertyTypeId,
        hotel.Description,
        hotel.StarRating,
        hotel.EstablishedYear,
        hotel.DefaultCurrencyCode,
        hotel.TimeZoneId,
        hotel.DefaultLanguageCode,
        hotel.Status,
        hotel.IsDefaultHotel,
        hotel.DisplayOrder,
        hotel.Remarks,
        hotel.IsActive,
        hotel.CreatedAt,
        hotel.CreatedBy,
        hotel.ModifiedBy,
        hotel.ModifiedOnUtc,
        hotel.IsDeleted,
        hotel.DeletedBy,
        hotel.DeletedOnUtc
    };

    private static string NormalizeCode(string value)
        => value.Trim().Replace(" ", "_").Replace("-", "_").ToUpperInvariant();
}
