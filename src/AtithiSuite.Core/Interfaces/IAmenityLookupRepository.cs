namespace AtithiSuite.Core.Interfaces;

public interface IAmenityLookupRepository
{
    Task<IReadOnlyList<ActiveAmenityRecord>> ListActiveAmenitiesAsync(CancellationToken cancellationToken = default);
}

public sealed class ActiveAmenityRecord
{
    public int AmenityId { get; set; }
    public string AmenityName { get; set; } = string.Empty;
}
