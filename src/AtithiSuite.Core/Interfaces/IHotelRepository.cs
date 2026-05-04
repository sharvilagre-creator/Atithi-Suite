using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Queries;

namespace AtithiSuite.Core.Interfaces;

public interface IHotelRepository
{
    Task<Hotel?> GetByIdAsync(Guid hotelId);
    Task<List<Hotel>> GetByOwnerAsync(Guid ownerId);
    Task<Guid> CreateAsync(Hotel hotel);
    Task UpdateAsync(Hotel hotel);
    Task DeleteAsync(Guid hotelId);
    Task<bool> DeactivateAsync(Guid hotelId);
    Task<int?> GetPropertyTypeIdByCodeAsync(string propertyTypeCode);
    Task<int?> GetTimeZoneIdByCodeAsync(string timeZoneCode);
    Task<List<HotelSearchResult>> SearchAsync(HotelSearchRequest request);
}
