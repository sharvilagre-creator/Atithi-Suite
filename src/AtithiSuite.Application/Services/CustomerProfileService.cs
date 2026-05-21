using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface ICustomerProfileService
{
    Task<CustomerProfileDto> GetProfileAsync(Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerProfileDto> UpdateProfileAsync(CustomerProfileUpdateRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
}

public sealed class CustomerProfileService : ICustomerProfileService
{
    private static readonly HashSet<string> ForbiddenProfileFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "role",
        "roles",
        "permissions",
        "customerId",
        "linkedUserId",
        "isVip",
        "isBlacklisted",
        "identityVerified",
        "createdBy",
        "createdOnUtc",
        "modifiedBy",
        "modifiedOnUtc"
    };

    private readonly ICustomerBookingRepository _repository;
    private readonly ICustomerIdentityScopeService _scopeService;

    public CustomerProfileService(ICustomerBookingRepository repository, ICustomerIdentityScopeService scopeService)
    {
        _repository = repository;
        _scopeService = scopeService;
    }

    public async Task<CustomerProfileDto> GetProfileAsync(Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var profile = await _repository.GetProfileAsync(scope, cancellationToken);
        return profile is null ? new CustomerProfileDto { UserId = actorUserId } : Map(profile);
    }

    public async Task<CustomerProfileDto> UpdateProfileAsync(CustomerProfileUpdateRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.AdditionalData is not null)
        {
            var forbidden = request.AdditionalData.Keys.Where(ForbiddenProfileFields.Contains).ToArray();
            if (forbidden.Length > 0)
            {
                errors["request"] = [$"Customer profile cannot update staff/internal fields: {string.Join(", ", forbidden)}."];
            }
        }

        if (string.IsNullOrWhiteSpace(request.FirstName)) errors["firstName"] = ["First name is required."];
        if (string.IsNullOrWhiteSpace(request.MobileNumber)) errors["mobileNumber"] = ["Mobile number is required."];
        if (string.IsNullOrWhiteSpace(request.PreferredCurrency) || request.PreferredCurrency.Length != 3)
        {
            errors["preferredCurrency"] = ["Preferred currency must be a 3-character currency code."];
        }

        if (errors.Count > 0) throw new CustomerApiValidationException("Profile request is invalid.", errors);

        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var profile = await _repository.UpsertProfileAsync(new CustomerProfileUpdateCommand
        {
            UserId = actorUserId,
            FirstName = request.FirstName!.Trim(),
            LastName = Normalize(request.LastName),
            Email = Normalize(request.Email),
            MobileNumber = request.MobileNumber!.Trim(),
            PreferredCurrency = request.PreferredCurrency.Trim().ToUpperInvariant(),
            City = Normalize(request.Address?.City),
            State = Normalize(request.Address?.State),
            Country = Normalize(request.Address?.Country),
            PostalCode = Normalize(request.Address?.PostalCode)
        }, scope, cancellationToken);

        return Map(profile);
    }

    private static CustomerProfileDto Map(CustomerProfileRecord record) => new()
    {
        CustomerId = record.CustomerId,
        UserId = record.UserId,
        FirstName = record.FirstName,
        LastName = record.LastName,
        Email = record.Email,
        MobileNumber = record.MobileNumber,
        PreferredCurrency = record.PreferredCurrency,
        Address = new PublicAddressDto
        {
            City = record.City,
            State = record.State,
            Country = record.Country,
            PostalCode = record.PostalCode
        }
    };

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
