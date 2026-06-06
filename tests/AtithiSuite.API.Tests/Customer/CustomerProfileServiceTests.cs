using System.Text.Json;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerProfileServiceTests
{
    [Fact]
    public async Task GetProfileAsync_UsesLinkedCustomerAndGuestScope()
    {
        var actorUserId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var guestId = Guid.NewGuid();
        var scope = Scope(actorUserId, customerId, guestId);
        var repository = new RecordingCustomerBookingRepository
        {
            ProfileRecord = new CustomerProfileRecord
            {
                CustomerId = customerId,
                UserId = actorUserId,
                FirstName = "Anaya",
                LastName = "Patil",
                Email = "anaya@example.com",
                MobileNumber = "+919876543210",
                PreferredCurrency = "INR",
                PreferredLanguageCode = "mr-IN",
                City = "Pune",
                State = "Maharashtra",
                Country = "India",
                PostalCode = "411001"
            }
        };
        var scopeService = new FixedCustomerIdentityScopeService(scope);
        var service = new CustomerProfileService(repository, scopeService);

        var profile = await service.GetProfileAsync(actorUserId);

        Assert.Equal(actorUserId, scopeService.LastUserId);
        Assert.Same(scope, repository.LastGetProfileScope);
        Assert.Contains(customerId, repository.LastGetProfileScope!.CustomerIds);
        Assert.Contains(guestId, repository.LastGetProfileScope.GuestIds);
        Assert.Equal(customerId, profile.CustomerId);
        Assert.Equal("Anaya", profile.FirstName);
        Assert.Equal("mr-IN", profile.PreferredLanguageCode);
        Assert.Equal("Pune", profile.Address?.City);
    }

    [Fact]
    public async Task UpdateProfileAsync_PersistsOnlyEditableFieldsWithinLinkedScope()
    {
        var actorUserId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var guestId = Guid.NewGuid();
        var scope = Scope(actorUserId, customerId, guestId);
        var repository = new RecordingCustomerBookingRepository();
        var service = new CustomerProfileService(repository, new FixedCustomerIdentityScopeService(scope));

        var profile = await service.UpdateProfileAsync(new CustomerProfileUpdateRequest
        {
            FirstName = "  Anaya  ",
            LastName = "  Patil ",
            Email = " anaya@example.com ",
            MobileNumber = " +919876543210 ",
            PreferredCurrency = "inr",
            Address = new PublicAddressDto
            {
                AddressLine1 = "Internal address line should not be persisted by profile updates",
                City = " Pune ",
                State = " Maharashtra ",
                Country = " India ",
                PostalCode = " 411001 ",
                Latitude = 18.5204m,
                Longitude = 73.8567m
            },
            AdditionalData = new Dictionary<string, JsonElement>
            {
                ["nickname"] = Element("\"Ana\"")
            }
        }, actorUserId);

        Assert.Equal(1, repository.UpsertProfileCallCount);
        Assert.Same(scope, repository.LastUpsertProfileScope);

        var command = repository.LastProfileCommand;
        Assert.NotNull(command);
        Assert.Equal(actorUserId, command!.UserId);
        Assert.Equal("Anaya", command.FirstName);
        Assert.Equal("Patil", command.LastName);
        Assert.Equal("anaya@example.com", command.Email);
        Assert.Equal("+919876543210", command.MobileNumber);
        Assert.Equal("INR", command.PreferredCurrency);
        Assert.Equal("Pune", command.City);
        Assert.Equal("Maharashtra", command.State);
        Assert.Equal("India", command.Country);
        Assert.Equal("411001", command.PostalCode);

        Assert.Equal(customerId, profile.CustomerId);
        Assert.Equal("INR", profile.PreferredCurrency);
        Assert.Equal("Pune", profile.Address?.City);
    }

    [Fact]
    public async Task UpdateProfileAsync_RejectsStaffOnlyFieldsBeforeRepositoryWrite()
    {
        var actorUserId = Guid.NewGuid();
        var repository = new RecordingCustomerBookingRepository();
        var service = new CustomerProfileService(repository, new FixedCustomerIdentityScopeService(Scope(actorUserId, Guid.NewGuid(), Guid.NewGuid())));

        var exception = await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            service.UpdateProfileAsync(new CustomerProfileUpdateRequest
            {
                FirstName = "Anaya",
                MobileNumber = "+919876543210",
                PreferredCurrency = "INR",
                AdditionalData = new Dictionary<string, JsonElement>
                {
                    ["role"] = Element("\"Admin\""),
                    ["isVip"] = Element("true"),
                    ["createdBy"] = Element("\"staff-user\"")
                }
            }, actorUserId));

        Assert.Contains("request", exception.Errors.Keys);
        Assert.Contains("role", exception.Errors["request"][0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("isVip", exception.Errors["request"][0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("createdBy", exception.Errors["request"][0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, repository.UpsertProfileCallCount);
    }

    [Fact]
    public async Task UpdateLanguageAsync_PersistsPreferredLanguageAndReturnsUpdatedProfile()
    {
        var actorUserId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var scope = Scope(actorUserId, customerId, Guid.NewGuid());
        var repository = new RecordingCustomerBookingRepository
        {
            ProfileRecord = new CustomerProfileRecord
            {
                CustomerId = customerId,
                UserId = actorUserId,
                FirstName = "Anaya",
                MobileNumber = "+919876543210",
                PreferredCurrency = "INR",
                PreferredLanguageCode = "en-IN"
            }
        };
        var service = new CustomerProfileService(repository, new FixedCustomerIdentityScopeService(scope));

        var profile = await service.UpdateLanguageAsync(new CustomerLanguageUpdateRequest
        {
            PreferredLanguageCode = "mr-IN"
        }, actorUserId);

        Assert.Equal(1, repository.UpdateLanguageCallCount);
        Assert.Same(scope, repository.LastLanguageScope);
        Assert.Equal(actorUserId, repository.LastLanguageCommand?.UserId);
        Assert.Equal("mr-IN", repository.LastLanguageCommand?.PreferredLanguageCode);
        Assert.Equal("mr-IN", profile.PreferredLanguageCode);
        Assert.Equal(customerId, profile.CustomerId);
    }

    [Fact]
    public async Task UpdateNotificationPreferencesAsync_PersistsPreferencesWithinLinkedScope()
    {
        var actorUserId = Guid.NewGuid();
        var scope = Scope(actorUserId, Guid.NewGuid(), Guid.NewGuid());
        var repository = new RecordingCustomerBookingRepository();
        var service = new CustomerProfileService(repository, new FixedCustomerIdentityScopeService(scope));

        var preferences = await service.UpdateNotificationPreferencesAsync(new CustomerNotificationPreferencesDto
        {
            AllowEmail = true,
            AllowSms = false,
            AllowWhatsApp = true,
            AllowPush = false,
            BookingUpdates = true,
            PaymentUpdates = false,
            MarketingMessages = true,
            PreferredLanguageCode = "mr-IN"
        }, actorUserId);

        Assert.Equal(1, repository.UpsertNotificationPreferencesCallCount);
        Assert.Same(scope, repository.LastNotificationPreferencesScope);

        var command = repository.LastNotificationPreferencesCommand;
        Assert.NotNull(command);
        Assert.Equal(actorUserId, command!.UserId);
        Assert.True(command.AllowEmail);
        Assert.False(command.AllowSms);
        Assert.True(command.AllowWhatsApp);
        Assert.False(command.AllowPush);
        Assert.True(command.BookingUpdates);
        Assert.False(command.PaymentUpdates);
        Assert.True(command.MarketingMessages);
        Assert.Equal("mr-IN", command.PreferredLanguageCode);

        Assert.True(preferences.AllowEmail);
        Assert.False(preferences.AllowSms);
        Assert.True(preferences.AllowWhatsApp);
        Assert.False(preferences.AllowPush);
        Assert.True(preferences.BookingUpdates);
        Assert.False(preferences.PaymentUpdates);
        Assert.True(preferences.MarketingMessages);
        Assert.Equal("mr-IN", preferences.PreferredLanguageCode);
    }

    private static CustomerIdentityScopeRecord Scope(Guid userId, Guid customerId, Guid guestId) => new()
    {
        UserId = userId,
        CustomerAccountId = Guid.NewGuid(),
        CustomerIds = [customerId],
        GuestIds = [guestId],
        Email = "anaya@example.com",
        MobileNumber = "+919876543210"
    };

    private static JsonElement Element(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private sealed class FixedCustomerIdentityScopeService : ICustomerIdentityScopeService
    {
        private readonly CustomerIdentityScopeRecord _scope;

        public FixedCustomerIdentityScopeService(CustomerIdentityScopeRecord scope) => _scope = scope;

        public Guid? LastUserId { get; private set; }

        public Task<CustomerIdentityScopeRecord> ResolveAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            LastUserId = userId;
            return Task.FromResult(_scope);
        }
    }

    private sealed class RecordingCustomerBookingRepository : ICustomerBookingRepository
    {
        public CustomerProfileRecord? ProfileRecord { get; set; }
        public CustomerIdentityScopeRecord? LastGetProfileScope { get; private set; }
        public CustomerIdentityScopeRecord? LastUpsertProfileScope { get; private set; }
        public CustomerProfileUpdateCommand? LastProfileCommand { get; private set; }
        public int UpsertProfileCallCount { get; private set; }
        public CustomerIdentityScopeRecord? LastLanguageScope { get; private set; }
        public CustomerLanguageUpdateCommandRecord? LastLanguageCommand { get; private set; }
        public int UpdateLanguageCallCount { get; private set; }
        public CustomerNotificationPreferencesCommand? LastNotificationPreferencesCommand { get; private set; }
        public CustomerIdentityScopeRecord? LastNotificationPreferencesScope { get; private set; }
        public int UpsertNotificationPreferencesCallCount { get; private set; }

        public Task<CustomerProfileRecord?> GetProfileAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastGetProfileScope = scope;
            return Task.FromResult(ProfileRecord);
        }

        public Task<CustomerProfileRecord> UpsertProfileAsync(CustomerProfileUpdateCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastProfileCommand = command;
            LastUpsertProfileScope = scope;
            UpsertProfileCallCount++;

            var firstCustomerId = scope.CustomerIds.FirstOrDefault();
            ProfileRecord = new CustomerProfileRecord
            {
                CustomerId = firstCustomerId == Guid.Empty ? null : firstCustomerId,
                UserId = command.UserId,
                FirstName = command.FirstName,
                LastName = command.LastName,
                Email = command.Email,
                MobileNumber = command.MobileNumber,
                PreferredCurrency = command.PreferredCurrency,
                PreferredLanguageCode = "en-IN",
                City = command.City,
                State = command.State,
                Country = command.Country,
                PostalCode = command.PostalCode
            };

            return Task.FromResult(ProfileRecord);
        }

        public Task<string> UpdatePreferredLanguageAsync(CustomerLanguageUpdateCommandRecord command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastLanguageCommand = command;
            LastLanguageScope = scope;
            UpdateLanguageCallCount++;

            if (ProfileRecord is not null)
            {
                ProfileRecord.PreferredLanguageCode = command.PreferredLanguageCode;
            }

            return Task.FromResult(command.PreferredLanguageCode);
        }

        public Task<CustomerNotificationPreferencesRecord> UpsertNotificationPreferencesAsync(CustomerNotificationPreferencesCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastNotificationPreferencesCommand = command;
            LastNotificationPreferencesScope = scope;
            UpsertNotificationPreferencesCallCount++;

            return Task.FromResult<CustomerNotificationPreferencesRecord>(new CustomerNotificationPreferencesRecord
            {
                AllowEmail = command.AllowEmail,
                AllowSms = command.AllowSms,
                AllowWhatsApp = command.AllowWhatsApp,
                AllowPush = command.AllowPush,
                BookingUpdates = command.BookingUpdates,
                PaymentUpdates = command.PaymentUpdates,
                MarketingMessages = command.MarketingMessages,
                PreferredLanguageCode = command.PreferredLanguageCode
            });
        }

        public Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPagedResultRecord<PublicHotelRecord>> SearchPublicHotelsAsync(PublicHotelSearchCriteria criteria, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetPublicBookingSourceIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetDefaultCustomerTypeIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetDefaultGuestTypeIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> IsPayAtHotelAllowedAsync(Guid hotelId, Guid ratePlanId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOwnedBookingRecord?> GetOwnedBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOwnedBookingRecord?> GetOwnedBookingByNumberAsync(string bookingNumber, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPagedResultRecord<CustomerOwnedBookingRecord>> ListOwnedBookingsAsync(CustomerBookingListCriteria criteria, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CustomerOwnedBookingRoomRecord>> GetOwnedBookingRoomsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CustomerOwnedPaymentRecord>> GetOwnedBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOwnedPaymentRecord?> GetOwnedPaymentAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionRecord> CreatePaymentSessionAsync(CustomerPaymentSessionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
