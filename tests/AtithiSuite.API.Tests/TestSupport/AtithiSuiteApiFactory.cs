using System.Security.Claims;
using System.Text.Encodings.Web;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using AtithiSuite.Infrastructure.Data;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class AtithiSuiteApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"AtithiSuiteTests_{Guid.NewGuid()}";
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
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<IAuditLogService>();
            services.RemoveAll<INotificationRepository>();
            services.RemoveAll<ILocalizationRepository>();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_databaseName));
            services.AddSingleton<IAuditLogService, NoopAuditLogService>();
            services.AddScoped<INotificationRepository, InMemoryNotificationRepository>();
            services.AddSingleton<ILocalizationRepository, InMemoryLocalizationRepository>();
            services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }

    public async Task ResetDatabaseAsync(Action<AppDbContext>? seed = null)
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        AmenityTestData.SeedBase(context);
        CustomerApiTestData.SeedCustomerUser(context);
        seed?.Invoke(context);

        await context.SaveChangesAsync();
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
        else if (roles.Any(role => string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)))
        {
            claims.Add(new Claim("permission", ProductionPermissions.AdminManage));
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
}
