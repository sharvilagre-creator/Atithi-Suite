using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface ICustomerProfileService
{
    Task<CustomerProfileDto> GetProfileAsync(Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerProfileDto> UpdateProfileAsync(CustomerProfileUpdateRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerProfileDto> UpdateLanguageAsync(CustomerLanguageUpdateRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerNotificationPreferencesDto> GetNotificationPreferencesAsync(Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerNotificationPreferencesDto> UpdateNotificationPreferencesAsync(CustomerNotificationPreferencesDto request, Guid actorUserId, CancellationToken cancellationToken = default);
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

    public async Task<CustomerProfileDto> UpdateLanguageAsync(CustomerLanguageUpdateRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (!IsSupportedLanguage(request.PreferredLanguageCode))
        {
            throw new CustomerApiValidationException("Language request is invalid.", new Dictionary<string, string[]>
            {
                ["preferredLanguageCode"] = ["Language must be en-IN or mr-IN."]
            });
        }

        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        await _repository.UpdatePreferredLanguageAsync(new CustomerLanguageUpdateCommandRecord
        {
            UserId = actorUserId,
            PreferredLanguageCode = request.PreferredLanguageCode
        }, scope, cancellationToken);

        var profile = await GetProfileAsync(actorUserId, cancellationToken);
        profile.PreferredLanguageCode = request.PreferredLanguageCode;
        return profile;
    }

    public async Task<CustomerNotificationPreferencesDto> GetNotificationPreferencesAsync(Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var record = await _repository.GetNotificationPreferencesAsync(scope, cancellationToken);
        return record is null ? new CustomerNotificationPreferencesDto() : Map(record);
    }

    public async Task<CustomerNotificationPreferencesDto> UpdateNotificationPreferencesAsync(CustomerNotificationPreferencesDto request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (!IsSupportedLanguage(request.PreferredLanguageCode))
        {
            throw new CustomerApiValidationException("Notification preference request is invalid.", new Dictionary<string, string[]>
            {
                ["preferredLanguageCode"] = ["Language must be en-IN or mr-IN."]
            });
        }

        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var record = await _repository.UpsertNotificationPreferencesAsync(new CustomerNotificationPreferencesCommand
        {
            UserId = actorUserId,
            AllowEmail = request.AllowEmail,
            AllowSms = request.AllowSms,
            AllowWhatsApp = request.AllowWhatsApp,
            AllowPush = request.AllowPush,
            BookingUpdates = request.BookingUpdates,
            PaymentUpdates = request.PaymentUpdates,
            MarketingMessages = request.MarketingMessages,
            PreferredLanguageCode = request.PreferredLanguageCode
        }, scope, cancellationToken);
        return Map(record);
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
        PreferredLanguageCode = record.PreferredLanguageCode,
        Address = new PublicAddressDto
        {
            City = record.City,
            State = record.State,
            Country = record.Country,
            PostalCode = record.PostalCode
        }
    };

    private static CustomerNotificationPreferencesDto Map(CustomerNotificationPreferencesRecord record) => new()
    {
        AllowEmail = record.AllowEmail,
        AllowSms = record.AllowSms,
        AllowWhatsApp = record.AllowWhatsApp,
        AllowPush = record.AllowPush,
        BookingUpdates = record.BookingUpdates,
        PaymentUpdates = record.PaymentUpdates,
        MarketingMessages = record.MarketingMessages,
        PreferredLanguageCode = record.PreferredLanguageCode
    };

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsSupportedLanguage(string? languageCode) =>
        string.Equals(languageCode, "en-IN", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(languageCode, "mr-IN", StringComparison.OrdinalIgnoreCase);
}
