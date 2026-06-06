using System.Security.Claims;
using System.Text.Encodings.Web;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class AtithiSuiteApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"AtithiSuiteTests_{Guid.NewGuid()}";
    private readonly TestDataStore _dataStore = new();
    private const string JwtKey = "AtithiSuiteTests-Local-Jwt-Key-For-Integration-Tests";
    private const string JwtIssuer = "AtithiSuite.Tests";
    private const string JwtAudience = "AtithiSuite.Tests";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = "Server=(localdb)\\mssqllocaldb;Database=AtithiSuiteTests;Trusted_Connection=True;",
                ["Jwt:Key"] = JwtKey,
                ["Jwt:Issuer"] = JwtIssuer,
                ["Jwt:Audience"] = JwtAudience,
                ["AllowedOrigins:0"] = "http://localhost:5173",
                ["BackgroundJobs:Enabled"] = "false",
                ["ThemeAssets:RootPath"] = Path.Combine(Path.GetTempPath(), _databaseName, "theme-assets"),
                ["ThemeAssets:RequestPath"] = "/theme-assets"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TestDataStore>();
            services.RemoveAll<IAuditLogService>();
            services.RemoveAll<INotificationRepository>();
            services.RemoveAll<ICommunicationRepository>();
            services.RemoveAll<ILocalizationRepository>();
            services.RemoveAll<IIdentityAccessRepository>();
            services.RemoveAll<IHotelPropertyManagementRepository>();
            services.RemoveAll<IThemeMasterRepository>();
            services.RemoveAll<IAvailabilitySearchRepository>();
            services.RemoveAll<IBookingQuoteRepository>();
            services.RemoveAll<IAmenityMasterRepository>();
            services.RemoveAll<IRoomSetupRepository>();
            services.RemoveAll<ISourceChannelRepository>();
            services.RemoveAll<IRateInventoryRepository>();
            services.RemoveAll<IGuestCustomerRepository>();
            services.RemoveAll<IBillingPromotionsRepository>();
            services.AddSingleton(_dataStore);
            services.AddSingleton<IAuditLogService, NoopAuditLogService>();
            services.AddScoped<INotificationRepository, InMemoryNotificationRepository>();
            services.AddScoped<ICommunicationRepository, InMemoryCommunicationRepository>();
            services.AddSingleton<ILocalizationRepository, InMemoryLocalizationRepository>();
            services.AddScoped<IIdentityAccessRepository, InMemoryIdentityAccessRepository>();
            services.AddScoped<IHotelPropertyManagementRepository, InMemoryHotelPropertyManagementRepository>();
            services.AddScoped<IThemeMasterRepository, InMemoryThemeMasterRepository>();
            services.AddScoped<IAvailabilitySearchRepository, InMemoryAvailabilitySearchRepository>();
            services.AddScoped<IBookingQuoteRepository, InMemoryBookingQuoteRepository>();
            services.AddScoped<IAmenityMasterRepository, InMemoryAmenityMasterRepository>();
            services.AddScoped<IRoomSetupRepository, InMemoryRoomSetupRepository>();
            services.AddScoped<ISourceChannelRepository, InMemorySourceChannelRepository>();
            services.AddScoped<IRateInventoryRepository, InMemoryRateInventoryRepository>();
            services.AddScoped<IGuestCustomerRepository, InMemoryGuestCustomerRepository>();
            services.AddScoped<IBillingPromotionsRepository, InMemoryBillingPromotionsRepository>();
            services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }

    public async Task ResetDatabaseAsync(Action<TestDataStore>? seed = null)
    {
        _dataStore.Reset();

        AmenityTestData.SeedBase(_dataStore);
        CustomerApiTestData.SeedCustomerUser(_dataStore);
        seed?.Invoke(_dataStore);

        await _dataStore.PersistAsync();
    }

    public HttpClient CreateAuthorizedClient(params string[] roles)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Join(",", roles.Length == 0 ? ["Admin"] : roles));
        return client;
    }

    public HttpClient CreateCustomerClient(Guid? userId = null)
    {
        return CreateAuthorizedClient("Customer")
            .WithCustomerIdentity(userId ?? CustomerApiTestData.CustomerUserId, CustomerApiTestData.CustomerAccountId);
    }

    public HttpClient CreateNonOwnerCustomerClient() =>
        CreateAuthorizedClient("Customer").WithNonOwnerCustomerIdentity();

    private sealed class NoopAuditLogService : IAuditLogService
    {
        public Task<Guid> WriteAsync(AuditLogWriteRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(Guid.NewGuid());

        public Task<PagedResponse<AuditLogDto>> ListAsync(AuditLogListQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResponse<AuditLogDto>());

        public Task<AuditLogDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<AuditLogDto?>(null);
    }
}

public sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Test";
    public const string RolesHeader = "X-Test-Roles";
    public const string UserIdHeader = "X-Test-UserId";
    public const string CustomerAccountIdHeader = "X-Test-CustomerAccountId";
    public const string PermissionsHeader = "X-Test-Permissions";
    public const string HotelAccessHeader = "X-Test-HotelAccess";

    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var roles = Request.Headers.TryGetValue(RolesHeader, out var rawRoles)
            ? rawRoles.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : ["Admin"];
        var userId = Request.Headers.TryGetValue(UserIdHeader, out var rawUserId) && Guid.TryParse(rawUserId, out var parsedUserId)
            ? parsedUserId
            : AmenityTestData.OwnerId;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, "Test Owner")
        };
        if (Request.Headers.TryGetValue(CustomerAccountIdHeader, out var rawCustomerAccountId) &&
            Guid.TryParse(rawCustomerAccountId, out var customerAccountId))
        {
            claims.Add(new Claim("customer_account_id", customerAccountId.ToString()));
        }

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        if (Request.Headers.TryGetValue(PermissionsHeader, out var rawPermissions))
        {
            claims.AddRange(rawPermissions.ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(permission => new Claim("permission", permission)));
        }

        if (roles.Any(IsFullPermissionRole))
        {
            claims.AddRange(AllElevatedPermissions().Select(permission => new Claim("permission", permission)));
        }
        else
        {
            claims.AddRange(RoleDefaultPermissions(roles).Select(permission => new Claim("permission", permission)));
        }

        if (Request.Headers.TryGetValue(HotelAccessHeader, out var rawHotelAccess))
        {
            claims.AddRange(rawHotelAccess.ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(hotelId => new Claim("hotel_access", hotelId)));
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private static bool IsFullPermissionRole(string role) =>
        role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
        role.Equals("Owner", StringComparison.OrdinalIgnoreCase) ||
        role.Equals("Manager", StringComparison.OrdinalIgnoreCase) ||
        role.Equals("Hotel Admin", StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> AllProductionPermissions() =>
        typeof(ProductionPermissions)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Distinct(StringComparer.OrdinalIgnoreCase);

    private static IEnumerable<string> AllElevatedPermissions() =>
        AllProductionPermissions()
            .Concat([
                CheckoutPermissions.View,
                CheckoutPermissions.DeparturesView,
                CheckoutPermissions.Perform,
                CheckoutPermissions.WithBalance,
                InvoicePermissions.View,
                InvoicePermissions.Generate,
                InvoicePermissions.Print,
                InvoicePermissions.Download,
                InvoicePermissions.Send,
                InvoicePermissions.Cancel,
                InvoicePermissions.Void
            ])
            .Distinct(StringComparer.OrdinalIgnoreCase);

    private static IEnumerable<string> RoleDefaultPermissions(IEnumerable<string> roles)
    {
        var roleSet = roles.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (roleSet.Contains("Customer"))
        {
            return [ProductionPermissions.CustomerApiAccess];
        }

        var permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (roleSet.Overlaps(["Staff", "Front Desk", "Reservation Staff", "Accounts", "Accountant"]))
        {
            permissions.Add(ProductionPermissions.BookingView);
            permissions.Add(CheckoutPermissions.View);
            permissions.Add(CheckoutPermissions.DeparturesView);
            permissions.Add(InvoicePermissions.View);
        }

        if (roleSet.Overlaps(["Accounts", "Accountant"]))
        {
            permissions.Add(ProductionPermissions.CheckoutPerform);
            permissions.Add(InvoicePermissions.Generate);
        }

        return permissions;
    }
}
