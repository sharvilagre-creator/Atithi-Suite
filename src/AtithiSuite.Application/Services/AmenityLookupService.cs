using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IAmenityLookupService
{
    Task<IReadOnlyList<ActiveAmenityDto>> ListActiveAmenitiesAsync(CancellationToken cancellationToken = default);
}

public sealed class AmenityLookupService : IAmenityLookupService
{
    private readonly IAmenityLookupRepository _repository;

    public AmenityLookupService(IAmenityLookupRepository repository) => _repository = repository;

    public async Task<IReadOnlyList<ActiveAmenityDto>> ListActiveAmenitiesAsync(CancellationToken cancellationToken = default)
    {
        var amenities = await _repository.ListActiveAmenitiesAsync(cancellationToken);
        return amenities
            .Select(amenity => new ActiveAmenityDto
            {
                AmenityId = amenity.AmenityId,
                Name = amenity.AmenityName
            })
            .ToList();
    }
}

public sealed class ActiveAmenityDto
{
    public int AmenityId { get; set; }
    public string Name { get; set; } = string.Empty;
}
