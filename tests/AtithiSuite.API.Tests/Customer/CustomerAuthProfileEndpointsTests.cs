using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Auth;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Application.Services;
using AtithiSuite.API.Tests.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerAuthProfileEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerAuthProfileEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CustomerProfileEndpoint_DeniesRequestsWithoutCustomerRole()
    {
        var profileService = new RecordingCustomerProfileService();
        using var factory = WithFakes(profileService: profileService);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Empty);

        var response = await client.GetAsync("/api/v1/customer/profile");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, profileService.GetProfileCallCount);
    }

    [Fact]
    public async Task CustomerProfileEndpoint_DeniesAdminToken()
    {
        var profileService = new RecordingCustomerProfileService();
        using var factory = WithFakes(profileService: profileService);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Admin");

        var response = await client.GetAsync("/api/v1/customer/profile");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, profileService.GetProfileCallCount);
    }

    [Fact]
    public async Task CustomerToken_CanReadCurrentCustomerAndProfile()
    {
        var authService = new RecordingCustomerAuthService
        {
            MeResult = CustomerUser(CustomerApiTestData.CustomerUserId)
        };
        var profileService = new RecordingCustomerProfileService
        {
            Profile = CustomerProfile(CustomerApiTestData.CustomerUserId)
        };
        using var factory = WithFakes(authService, profileService);
        var client = factory.CreateClient().WithCustomerIdentity();

        var meResponse = await client.GetAsync("/api/v1/customer/me");
        var profileResponse = await client.GetAsync("/api/v1/customer/profile");

        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        Assert.Equal(CustomerApiTestData.CustomerUserId, authService.LastMeUserId);
        Assert.Equal(CustomerApiTestData.CustomerUserId, profileService.LastGetProfileUserId);

        var meJson = await ReadJsonAsync(meResponse);
        var profileJson = await ReadJsonAsync(profileResponse);
        Assert.Equal(CustomerApiTestData.CustomerUserId, meJson.GetProperty("data").GetProperty("user").GetProperty("userId").GetGuid());
        Assert.Equal(CustomerApiTestData.CustomerId, profileJson.GetProperty("data").GetProperty("customerId").GetGuid());
    }

    [Theory]
    [InlineData("bad OTP")]
    [InlineData("too many attempts")]
    public async Task VerifyOtpEndpoint_ReturnsUnauthorizedWhenCustomerAuthRejectsOtp(string scenario)
    {
        var authService = new RecordingCustomerAuthService
        {
            VerifyOtpResult = null
        };
        using var factory = WithFakes(authService: authService);
        var client = factory.CreateClient();
        var otpRequestId = scenario == "bad OTP" ? Guid.NewGuid() : Guid.Parse("11111111-1111-1111-1111-111111111111");

        var response = await client.PostAsJsonAsync("/api/v1/customer/auth/verify-otp", new CustomerOtpVerifyRequest
        {
            OtpRequestId = otpRequestId,
            Otp = "000000",
            DeviceId = "web"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(otpRequestId, authService.LastVerifyOtpRequest?.OtpRequestId);

        var json = await ReadJsonAsync(response);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Contains("Invalid or expired OTP", json.GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task VerifyOtpEndpoint_ReturnsAccessTokenAndHttpOnlyRefreshCookie()
    {
        var authService = new RecordingCustomerAuthService
        {
            VerifyOtpResult = CustomerAuth("access-token", "refresh-token", CustomerApiTestData.CustomerUserId)
        };
        using var factory = WithFakes(authService: authService);
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/customer/auth/verify-otp", new CustomerOtpVerifyRequest
        {
            OtpRequestId = Guid.NewGuid(),
            Otp = "123456",
            DeviceId = "web"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("access-token", json.GetProperty("data").GetProperty("accessToken").GetString());
        Assert.False(json.GetProperty("data").TryGetProperty("refreshToken", out _));

        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("customerRefreshToken=refresh-token", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RefreshTokenEndpoint_RotatesRefreshCookie()
    {
        var authService = new RecordingCustomerAuthService
        {
            RefreshResult = CustomerAuth("new-access-token", "new-refresh-token", CustomerApiTestData.CustomerUserId)
        };
        using var factory = WithFakes(authService: authService);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", "customerRefreshToken=old-refresh-token");

        var response = await client.PostAsync("/api/v1/customer/auth/refresh-token", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("old-refresh-token", authService.LastRefreshToken);
        var json = await ReadJsonAsync(response);
        Assert.Equal("new-access-token", json.GetProperty("data").GetProperty("accessToken").GetString());

        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("customerRefreshToken=new-refresh-token", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LogoutEndpoint_RevokesAndClearsCustomerRefreshCookie()
    {
        var authService = new RecordingCustomerAuthService();
        using var factory = WithFakes(authService: authService);
        var client = factory.CreateClient().WithCustomerIdentity();
        client.DefaultRequestHeaders.Add("Cookie", "customerRefreshToken=refresh-to-revoke");

        var response = await client.PostAsync("/api/v1/customer/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("refresh-to-revoke", authService.LastRevokedToken);
        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("customerRefreshToken=", setCookie);
        Assert.Contains("expires=", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProfileUpdateEndpoint_ReturnsValidationEnvelope()
    {
        var profileService = new RecordingCustomerProfileService
        {
            UpdateProfileException = new CustomerApiValidationException("Profile request is invalid.", new Dictionary<string, string[]>
            {
                ["request"] = ["Customer profile cannot update staff/internal fields: role."]
            })
        };
        using var factory = WithFakes(profileService: profileService);
        var client = factory.CreateClient().WithCustomerIdentity();

        var response = await client.PutAsJsonAsync("/api/v1/customer/profile", new
        {
            firstName = "Asha",
            mobileNumber = "+919876543210",
            preferredCurrency = "INR",
            role = "Admin"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(CustomerApiTestData.CustomerUserId, profileService.LastUpdateProfileUserId);

        var json = await ReadJsonAsync(response);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal("Profile request is invalid.", json.GetProperty("message").GetString());
        Assert.Contains("role", json.GetProperty("errors").GetProperty("request")[0].GetString(), StringComparison.OrdinalIgnoreCase);
    }

    private WebApplicationFactory<Program> WithFakes(
        RecordingCustomerAuthService? authService = null,
        RecordingCustomerProfileService? profileService = null) =>
        _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                if (authService is not null)
                {
                    services.RemoveAll<ICustomerAuthService>();
                    services.AddSingleton<ICustomerAuthService>(authService);
                }

                if (profileService is not null)
                {
                    services.RemoveAll<ICustomerProfileService>();
                    services.AddSingleton<ICustomerProfileService>(profileService);
                }
            });
        });

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static AuthResponse CustomerAuth(string accessToken, string refreshToken, Guid userId) => new()
    {
        AccessToken = accessToken,
        RefreshToken = refreshToken,
        User = CustomerUser(userId)
    };

    private static UserDto CustomerUser(Guid userId) => new()
    {
        UserId = userId,
        FirstName = "Asha",
        LastName = "Patel",
        FullName = "Asha Patel",
        Email = "asha@example.test",
        MobileNumber = "+919876543210",
        UserType = "Customer",
        Roles = new List<string> { "Customer" },
        RoleCodes = new List<string> { "CUSTOMER" },
        Permissions = new List<string> { CustomerApiTestData.CustomerPermission }
    };

    private static CustomerProfileDto CustomerProfile(Guid userId) => new()
    {
        CustomerId = CustomerApiTestData.CustomerId,
        UserId = userId,
        FirstName = "Asha",
        LastName = "Patel",
        Email = "asha@example.test",
        MobileNumber = "+919876543210",
        PreferredCurrency = "INR",
        PreferredLanguageCode = "en-IN",
        Address = new PublicAddressDto
        {
            City = "Pune",
            State = "Maharashtra",
            Country = "India",
            PostalCode = "411001"
        }
    };

    private sealed class RecordingCustomerAuthService : ICustomerAuthService
    {
        public CustomerOtpRequestDto? LastOtpRequest { get; private set; }
        public CustomerOtpVerifyRequest? LastVerifyOtpRequest { get; private set; }
        public string? LastRefreshToken { get; private set; }
        public string? LastRevokedToken { get; private set; }
        public Guid? LastMeUserId { get; private set; }
        public CustomerOtpRequestResponse OtpResponse { get; set; } = new()
        {
            OtpRequestId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            ExpiresOnUtc = DateTime.UtcNow.AddMinutes(5),
            DeliveryStatus = "Queued"
        };
        public AuthResponse? VerifyOtpResult { get; set; }
        public AuthResponse? RefreshResult { get; set; }
        public UserDto? MeResult { get; set; }

        public Task<CustomerOtpRequestResponse> RequestOtpAsync(CustomerOtpRequestDto request, CancellationToken cancellationToken = default)
        {
            LastOtpRequest = request;
            return Task.FromResult(OtpResponse);
        }

        public Task<AuthResponse?> VerifyOtpAsync(CustomerOtpVerifyRequest request, LoginRequest context, CancellationToken cancellationToken = default)
        {
            LastVerifyOtpRequest = request;
            return Task.FromResult(VerifyOtpResult);
        }

        public Task<AuthResponse?> RefreshAsync(string? refreshToken, LoginRequest context, CancellationToken cancellationToken = default)
        {
            LastRefreshToken = refreshToken;
            return Task.FromResult(RefreshResult);
        }

        public Task RevokeTokenAsync(string? refreshToken, CancellationToken cancellationToken = default)
        {
            LastRevokedToken = refreshToken;
            return Task.CompletedTask;
        }

        public Task<UserDto?> GetMeAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            LastMeUserId = userId;
            return Task.FromResult(MeResult);
        }
    }

    private sealed class RecordingCustomerProfileService : ICustomerProfileService
    {
        public CustomerProfileDto Profile { get; set; } = CustomerProfile(CustomerApiTestData.CustomerUserId);
        public CustomerNotificationPreferencesDto NotificationPreferences { get; set; } = new();
        public CustomerApiValidationException? UpdateProfileException { get; set; }
        public int GetProfileCallCount { get; private set; }
        public Guid? LastGetProfileUserId { get; private set; }
        public Guid? LastUpdateProfileUserId { get; private set; }

        public Task<CustomerProfileDto> GetProfileAsync(Guid actorUserId, CancellationToken cancellationToken = default)
        {
            GetProfileCallCount++;
            LastGetProfileUserId = actorUserId;
            return Task.FromResult(Profile);
        }

        public Task<CustomerProfileDto> UpdateProfileAsync(CustomerProfileUpdateRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastUpdateProfileUserId = actorUserId;
            if (UpdateProfileException is not null)
            {
                throw UpdateProfileException;
            }

            return Task.FromResult(Profile);
        }

        public Task<CustomerProfileDto> UpdateLanguageAsync(CustomerLanguageUpdateRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            Profile.PreferredLanguageCode = request.PreferredLanguageCode;
            return Task.FromResult(Profile);
        }

        public Task<CustomerNotificationPreferencesDto> GetNotificationPreferencesAsync(Guid actorUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(NotificationPreferences);

        public Task<CustomerNotificationPreferencesDto> UpdateNotificationPreferencesAsync(CustomerNotificationPreferencesDto request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            NotificationPreferences = request;
            return Task.FromResult(NotificationPreferences);
        }
    }
}
