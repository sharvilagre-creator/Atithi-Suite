using AtithiSuite.Application.Caching;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IAmenityLookupService
{
    Task<IReadOnlyList<ActiveAmenityDto>> ListActiveAmenitiesAsync(CancellationToken cancellationToken = default);
}

public sealed class AmenityLookupService : IAmenityLookupService
{
    private readonly IAmenityLookupRepository _repository;
    private readonly IAppCache? _cache;

    public AmenityLookupService(IAmenityLookupRepository repository, IAppCache? cache = null)
    {
        _repository = repository;
        _cache = cache;
    }

    public Task<IReadOnlyList<ActiveAmenityDto>> ListActiveAmenitiesAsync(CancellationToken cancellationToken = default)
    {
        if (_cache is null)
        {
            return ListActiveAmenitiesCoreAsync(cancellationToken);
        }

        return _cache.GetOrCreateAsync(
            CacheDomain.MasterData,
            CacheKeyScope.Global,
            "amenities:active",
            ListActiveAmenitiesCoreAsync,
            cancellationToken: cancellationToken);
    }

    private async Task<IReadOnlyList<ActiveAmenityDto>> ListActiveAmenitiesCoreAsync(CancellationToken cancellationToken)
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
