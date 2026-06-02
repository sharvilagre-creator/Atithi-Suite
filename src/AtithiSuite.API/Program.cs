using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Filters;
using AtithiSuite.API.Middleware;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Application.DTOs.Reports;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Application.Validators;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure;
using AtithiSuite.Infrastructure.Distribution;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Threading.RateLimiting;

// ── Bootstrap Serilog early so startup errors are logged ──────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ── Serilog ───────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((ctx, svc, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(svc)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "AtithiSuite.API")
        .Enrich.WithProperty("Environment", ctx.HostingEnvironment.EnvironmentName)
        .WriteTo.Console()
        .WriteTo.Seq(ctx.Configuration["Seq:ServerUrl"] ?? "http://localhost:5341"));

    // ── Infrastructure (EF Core, Dapper, repositories, JWT) ───────────────────
    builder.Services.AddInfrastructure(builder.Configuration);

    // ── Application services ──────────────────────────────────────────────────
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IIdentityAccessService, IdentityAccessService>();
    builder.Services.AddScoped<ICustomerAuthService, CustomerAuthService>();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<IHotelService, HotelService>();
    builder.Services.AddScoped<IHotelPropertyManagementService, HotelPropertyManagementService>();
    builder.Services.AddScoped<IHotelOperationalSettingsService, HotelOperationalSettingsService>();
    builder.Services.AddScoped<IHotelBookingPolicySettingsService, HotelBookingPolicySettingsService>();
    builder.Services.AddScoped<IGuestCustomerService, GuestCustomerService>();
    builder.Services.AddScoped<ISourceChannelService, SourceChannelService>();
    builder.Services.AddScoped<ICommunicationService, CommunicationService>();
    builder.Services.AddScoped<IThemeMasterService, ThemeMasterService>();
    builder.Services.AddScoped<IRateInventoryService, RateInventoryService>();
    builder.Services.AddScoped<IAvailabilitySearchService, AvailabilitySearchService>();
    builder.Services.AddScoped<IBookingQuoteService, BookingQuoteService>();
    builder.Services.AddScoped<IBookingPlannerService, BookingPlannerService>();
    builder.Services.AddScoped<IDemandCalendarService, DemandCalendarService>();
    builder.Services.AddScoped<IBookingOperationsService, BookingOperationsService>();
    builder.Services.AddScoped<IBookingLifecycleService, BookingLifecycleService>();
    builder.Services.AddScoped<IBookingPaymentService, BookingPaymentService>();
    builder.Services.AddScoped<IGuestFolioService, GuestFolioService>();
    builder.Services.AddScoped<ICheckoutService, CheckoutService>();
    builder.Services.AddScoped<IHousekeepingService, HousekeepingService>();
    builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
    builder.Services.AddScoped<IRoomBlockService, RoomBlockService>();
    builder.Services.AddScoped<IRoomStatusService, RoomStatusService>();
    builder.Services.AddScoped<IReportsDashboardService, ReportsDashboardService>();
    builder.Services.AddScoped<INotificationService, NotificationService>();
    builder.Services.AddScoped<INotificationRenderingService, NotificationRenderingService>();
    builder.Services.AddScoped<INotificationEventPublisher, NotificationEventPublisher>();
    builder.Services.AddScoped<INewReservationService, NewReservationService>();
    builder.Services.AddScoped<IWalkInBookingService, WalkInBookingService>();
    builder.Services.AddScoped<ICheckInService, CheckInService>();
    builder.Services.AddScoped<IRoomMoveService, RoomMoveService>();
    builder.Services.AddScoped<IBillingPromotionsService, BillingPromotionsService>();
    builder.Services.AddScoped<IRoomService, RoomService>();
    builder.Services.AddScoped<IRoomSetupService, RoomSetupService>();
    builder.Services.AddScoped<IBookingService, BookingService>();
    builder.Services.AddScoped<IReviewService, ReviewService>();
    builder.Services.AddScoped<ICustomerIdentityScopeService, CustomerIdentityScopeService>();
    builder.Services.AddScoped<ICustomerBookingService, CustomerBookingService>();
    builder.Services.AddScoped<ICustomerDocumentService, CustomerDocumentService>();
    builder.Services.AddScoped<ICustomerProfileService, CustomerProfileService>();
    builder.Services.AddScoped<IMissingTranslationService, MissingTranslationService>();
    builder.Services.AddScoped<ILocalizationService, LocalizationService>();
    builder.Services.AddScoped<ILocalizedMessageService, LocalizedMessageService>();
    builder.Services.AddSingleton<ILocalizationCacheService, LocalizationCacheService>();
    builder.Services.AddScoped<IMasterDataTranslationService, MasterDataTranslationService>();
    builder.Services.AddSingleton<IReportLabelLocalizationService, ReportLabelLocalizationService>();
    builder.Services.AddScoped<IProductionReadinessService, ProductionReadinessService>();
    builder.Services.AddScoped<IAuditLogService, AuditLogService>();
    builder.Services.AddScoped<IBackgroundJobAdminService, BackgroundJobAdminService>();
    builder.Services.AddScoped<ISystemHealthService, SystemHealthService>();
    builder.Services.AddScoped<IFileAssetService, FileAssetService>();
    builder.Services.AddScoped<IPaymentGatewayApplicationService, PaymentGatewayApplicationService>();
    builder.Services.AddScoped<IPaymentWebhookSignatureValidator, PaymentWebhookSignatureValidator>();
    builder.Services.AddScoped<IOtaConnectionService, OtaConnectionService>();
    builder.Services.AddScoped<IAgodaIntegrationService, AgodaIntegrationService>();
    builder.Services.AddScoped<IOtaAriQueueService, OtaAriQueueService>();
    builder.Services.AddScoped<IOtaAriChangePublisher, OtaAriChangePublisher>();
    builder.Services.AddScoped<IOtaAriModelBuilder, OtaAriModelBuilder>();
    builder.Services.AddScoped<IOtaAriValidationService, OtaAriValidationService>();
    builder.Services.AddScoped<IOtaAriSyncStateService, OtaAriSyncStateService>();
    builder.Services.AddScoped<IOtaAriSyncService, OtaAriSyncService>();
    builder.Services.AddScoped<IOtaModificationComparisonService, OtaModificationComparisonService>();
    builder.Services.AddScoped<IOtaModificationMatchingService, OtaModificationMatchingService>();
    builder.Services.AddScoped<IOtaModificationRiskService, OtaModificationRiskService>();
    builder.Services.AddScoped<IOtaModificationValidationService, OtaModificationValidationService>();
    builder.Services.AddScoped<IOtaModificationAriImpactService, OtaModificationAriImpactService>();
    builder.Services.AddScoped<IOtaModificationApplyService, OtaModificationApplyService>();
    builder.Services.AddScoped<IOtaModificationReviewService, OtaModificationReviewService>();
    builder.Services.AddScoped<IOtaReservationImportService, OtaReservationImportService>();
    builder.Services.AddScoped<IOtaNeedsReviewService, OtaNeedsReviewService>();
    builder.Services.AddScoped<IOtaErrorCenterService, OtaErrorCenterService>();
    builder.Services.AddScoped<IOtaReconciliationService, OtaReconciliationService>();

    builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
    builder.Services.Configure<RequestLocalizationOptions>(options =>
    {
        CultureInfo[] supportedCultures =
        [
            new("en-IN"),
            new("mr-IN")
        ];

        options.DefaultRequestCulture = new RequestCulture("en-IN");
        options.SupportedCultures = supportedCultures;
        options.SupportedUICultures = supportedCultures;
        options.RequestCultureProviders =
        [
            new QueryStringRequestCultureProvider
            {
                QueryStringKey = "lang",
                UIQueryStringKey = "lang"
            },
            new CookieRequestCultureProvider(),
            new AcceptLanguageHeaderRequestCultureProvider()
        ];
    });

    // ── FluentValidation ──────────────────────────────────────────────────────
    builder.Services.AddFluentValidationAutoValidation();
    builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

    // ── Controllers + ValidationFilter ────────────────────────────────────────
    builder.Services
        .AddControllers(opts =>
        {
            opts.Filters.Add<ValidationFilter>();
            opts.Filters.Add<CustomerApiEnvelopeFilter>();
        })
        .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    builder.Services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = true);

    // ── JWT Authentication ────────────────────────────────────────────────────
    var jwtKey = builder.Configuration["Jwt:Key"]
        ?? throw new InvalidOperationException("JWT Key not configured.");

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(opts =>
        {
            opts.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer           = true,
                ValidateAudience         = true,
                ValidateLifetime         = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer              = builder.Configuration["Jwt:Issuer"],
                ValidAudience            = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ClockSkew                = TimeSpan.Zero
            };
        });

    builder.Services.AddAuthorization(options =>
    {
        var frontDeskRoles = new[] { "Admin", "Owner", "Manager", "Staff", "Front Desk", "Reservation Staff" };
        var housekeepingRoles = new[] { "Admin", "Owner", "Manager", "Staff", "Housekeeping Staff", "Housekeeping Supervisor" };
        var housekeepingExecutionRoles = new[] { "Admin", "Manager", "Staff", "Housekeeping Staff", "Housekeeping Supervisor" };
        var housekeepingSupervisorRoles = new[] { "Admin", "Manager", "Housekeeping Supervisor" };
        var maintenanceRoles = new[] { "Admin", "Owner", "Manager", "Staff", "Maintenance Staff", "Maintenance Supervisor", "Housekeeping Staff", "Housekeeping Supervisor" };
        var maintenanceExecutionRoles = new[] { "Admin", "Manager", "Staff", "Maintenance Staff", "Maintenance Supervisor" };
        var maintenanceSupervisorRoles = new[] { "Admin", "Manager", "Maintenance Supervisor" };
        var operationalStatusRoles = new[] { "Admin", "Manager", "Staff", "Housekeeping Staff", "Housekeeping Supervisor", "Maintenance Staff", "Maintenance Supervisor" };

        options.AddPolicy(HotelAccessRequirement.PolicyName, policy => policy.Requirements.Add(new HotelAccessRequirement()));
        options.AddPolicy("room.move.view", policy => policy.RequireRole("Admin", "Manager", "Staff"));
        options.AddPolicy("room.move.create", policy => policy.RequireRole("Admin", "Manager", "Staff"));
        options.AddPolicy("room.move.history.view", policy => policy.RequireRole("Admin", "Manager", "Staff"));
        options.AddPolicy(CheckoutPermissions.DeparturesView, policy => policy.RequireRole("Admin", "Manager", "Staff"));
        options.AddPolicy(CheckoutPermissions.View, policy => policy.RequireRole("Admin", "Manager", "Staff"));
        options.AddPolicy(CheckoutPermissions.Perform, policy => policy.RequireRole("Admin", "Manager", "Staff"));
        options.AddPolicy(CheckoutPermissions.WithBalance, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy(InvoicePermissions.Generate, policy => policy.RequireRole("Admin", "Manager", "Staff", "Accounts"));
        options.AddPolicy(InvoicePermissions.View, policy => policy.RequireRole("Admin", "Manager", "Staff", "Accounts"));
        options.AddPolicy(InvoicePermissions.Print, policy => policy.RequireRole("Admin", "Manager", "Staff", "Accounts"));
        options.AddPolicy(InvoicePermissions.Download, policy => policy.RequireRole("Admin", "Manager", "Accounts"));
        options.AddPolicy(HousekeepingPermissions.DashboardView, policy => policy.RequireRole(housekeepingRoles));
        options.AddPolicy(HousekeepingPermissions.TaskView, policy => policy.RequireRole(housekeepingRoles));
        options.AddPolicy(HousekeepingPermissions.TaskCreate, policy => policy.RequireRole(housekeepingRoles));
        options.AddPolicy(HousekeepingPermissions.TaskAssign, policy => policy.RequireRole(housekeepingSupervisorRoles));
        options.AddPolicy(HousekeepingPermissions.TaskStart, policy => policy.RequireRole(housekeepingExecutionRoles));
        options.AddPolicy(HousekeepingPermissions.TaskComplete, policy => policy.RequireRole(housekeepingExecutionRoles));
        options.AddPolicy(HousekeepingPermissions.TaskInspect, policy => policy.RequireRole(housekeepingSupervisorRoles));
        options.AddPolicy(HousekeepingPermissions.TaskFailInspection, policy => policy.RequireRole(housekeepingSupervisorRoles));
        options.AddPolicy(MaintenancePermissions.RequestView, policy => policy.RequireRole(maintenanceRoles));
        options.AddPolicy(MaintenancePermissions.RequestCreate, policy => policy.RequireRole(maintenanceRoles));
        options.AddPolicy(MaintenancePermissions.RequestAssign, policy => policy.RequireRole(maintenanceSupervisorRoles));
        options.AddPolicy(MaintenancePermissions.RequestStart, policy => policy.RequireRole(maintenanceExecutionRoles));
        options.AddPolicy(MaintenancePermissions.RequestComplete, policy => policy.RequireRole(maintenanceExecutionRoles));
        options.AddPolicy(MaintenancePermissions.RequestReopen, policy => policy.RequireRole(maintenanceSupervisorRoles));
        options.AddPolicy(MaintenancePermissions.RequestCancel, policy => policy.RequireRole(maintenanceSupervisorRoles));
        options.AddPolicy(RoomBlockPermissions.View, policy => policy.RequireRole(operationalStatusRoles));
        options.AddPolicy(RoomBlockPermissions.Create, policy => policy.RequireRole("Admin", "Manager", "Housekeeping Supervisor", "Maintenance Supervisor"));
        options.AddPolicy(RoomBlockPermissions.Release, policy => policy.RequireRole("Admin", "Manager", "Housekeeping Supervisor", "Maintenance Supervisor"));
        options.AddPolicy(RoomStatusPermissions.Override, policy => policy.RequireRole("Admin", "Manager", "Housekeeping Supervisor"));
        options.AddPolicy(RoomStatusPermissions.HistoryView, policy => policy.RequireRole(operationalStatusRoles));
        options.AddPolicy(DashboardPermissions.ManagementView, policy => policy.RequireRole("Admin", "Owner", "Manager"));
        options.AddPolicy(DashboardPermissions.FrontDeskView, policy => policy.RequireRole(frontDeskRoles));
        options.AddPolicy(DashboardPermissions.RevenueView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Accounts"));
        options.AddPolicy(DashboardPermissions.HousekeepingView, policy => policy.RequireRole(housekeepingRoles));
        options.AddPolicy(DashboardPermissions.MaintenanceView, policy => policy.RequireRole(maintenanceRoles));
        options.AddPolicy(ReportPermissions.DefinitionView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff", "Accounts"));
        options.AddPolicy(ReportPermissions.BookingView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff", "Accounts"));
        options.AddPolicy(ReportPermissions.OccupancyView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff"));
        options.AddPolicy(ReportPermissions.RevenueView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Accounts"));
        options.AddPolicy(ReportPermissions.PaymentView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff", "Accounts"));
        options.AddPolicy(ReportPermissions.InvoiceView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff", "Accounts"));
        options.AddPolicy(ReportPermissions.TaxView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Accounts"));
        options.AddPolicy(ReportPermissions.GuestView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff"));
        options.AddPolicy(ReportPermissions.HousekeepingView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff"));
        options.AddPolicy(ReportPermissions.MaintenanceView, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff"));
        options.AddPolicy(ReportPermissions.AuditView, policy => policy.RequireRole("Admin", "Owner", "Manager"));
        options.AddPolicy(ReportPermissions.Export, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff", "Accounts"));
        options.AddPolicy(ReportPermissions.ExportExcel, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff", "Accounts"));
        options.AddPolicy(ReportPermissions.ExportPdf, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff", "Accounts"));
        options.AddPolicy(ReportPermissions.ExportCsv, policy => policy.RequireRole("Admin", "Owner", "Manager", "Staff", "Accounts"));
        options.AddPolicy(NotificationPermissions.TemplateView, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy(NotificationPermissions.TemplateCreate, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy(NotificationPermissions.TemplateEdit, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy(NotificationPermissions.TemplateDelete, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy(NotificationPermissions.TemplateTest, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy(NotificationPermissions.QueueView, policy => policy.RequireRole("Admin", "Manager", "Staff", "Accounts"));
        options.AddPolicy(NotificationPermissions.QueueRetry, policy => policy.RequireRole("Admin", "Manager", "Staff", "Accounts"));
        options.AddPolicy(NotificationPermissions.QueueCancel, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy(NotificationPermissions.LogView, policy => policy.RequireRole("Admin", "Manager", "Staff", "Accounts"));
        options.AddPolicy(NotificationPermissions.LogResend, policy => policy.RequireRole("Admin", "Manager", "Staff", "Accounts"));
        options.AddPolicy(NotificationPermissions.InAppView, policy => policy.RequireRole("Admin", "Manager", "Staff", "Accounts"));
        options.AddPolicy(NotificationPermissions.InAppSend, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy(NotificationPermissions.RulesManage, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy(NotificationPermissions.RemindersManage, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy(NotificationPermissions.ManualSend, policy => policy.RequireRole("Admin", "Manager", "Staff", "Accounts"));
        options.AddPolicy(NotificationPermissions.ProviderSettingsManage, policy => policy.RequireRole("Admin", "Manager"));
        options.AddPolicy("customer.self-service", policy => policy
            .RequireRole("Customer"));
    });
    builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
    builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
    builder.Services.AddScoped<IAuthorizationHandler, HotelAccessAuthorizationHandler>();

    // ── CORS ──────────────────────────────────────────────────────────────────
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:5173"];

    builder.Services.AddCors(opts => opts.AddPolicy("VueDev", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()));

    // ── Rate Limiting ─────────────────────────────────────────────────────────
    var rateLimiting = builder.Configuration.GetSection("RateLimiting");
    builder.Services.AddRateLimiter(opts =>
    {
        opts.AddFixedWindowLimiter("LoginPolicy", o =>
        {
            var settings = rateLimiting.GetSection("LoginPolicy");
            o.Window          = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit     = settings.GetValue<int?>("PermitLimit") ?? 5;
            o.QueueLimit      = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter("SearchPolicy", o =>
        {
            var settings = rateLimiting.GetSection("SearchPolicy");
            o.Window          = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit     = settings.GetValue<int?>("PermitLimit") ?? 30;
            o.QueueLimit      = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter("BookingPolicy", o =>
        {
            var settings = rateLimiting.GetSection("BookingPolicy");
            o.Window          = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit     = settings.GetValue<int?>("PermitLimit") ?? 10;
            o.QueueLimit      = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter("PublicApiPolicy", o =>
        {
            var settings = rateLimiting.GetSection("PublicApiPolicy");
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 60;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter("CustomerApiPolicy", o =>
        {
            var settings = rateLimiting.GetSection("CustomerApiPolicy");
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 60;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter("UploadPolicy", o =>
        {
            var settings = rateLimiting.GetSection("UploadPolicy");
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 20;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter(ProductionRatePolicies.CustomerOtp, o =>
        {
            var settings = rateLimiting.GetSection(ProductionRatePolicies.CustomerOtp);
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 5;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter(ProductionRatePolicies.PublicAvailability, o =>
        {
            var settings = rateLimiting.GetSection(ProductionRatePolicies.PublicAvailability);
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 30;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter(ProductionRatePolicies.BookingCreate, o =>
        {
            var settings = rateLimiting.GetSection(ProductionRatePolicies.BookingCreate);
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 6;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter(ProductionRatePolicies.PaymentSession, o =>
        {
            var settings = rateLimiting.GetSection(ProductionRatePolicies.PaymentSession);
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 10;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter(ProductionRatePolicies.DocumentUpload, o =>
        {
            var settings = rateLimiting.GetSection(ProductionRatePolicies.DocumentUpload);
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 10;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter(ProductionRatePolicies.BookingLookup, o =>
        {
            var settings = rateLimiting.GetSection(ProductionRatePolicies.BookingLookup);
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 60;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter(ProductionRatePolicies.MobileApi, o =>
        {
            var settings = rateLimiting.GetSection(ProductionRatePolicies.MobileApi);
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 90;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter(ProductionRatePolicies.SuspiciousTraffic, o =>
        {
            var settings = rateLimiting.GetSection(ProductionRatePolicies.SuspiciousTraffic);
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 20;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter("WebhookPolicy", o =>
        {
            var settings = rateLimiting.GetSection("WebhookPolicy");
            o.Window = TimeSpan.FromSeconds(settings.GetValue<int?>("WindowSeconds") ?? 60);
            o.PermitLimit = settings.GetValue<int?>("PermitLimit") ?? 120;
            o.QueueLimit = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.RejectionStatusCode = 429;
        opts.OnRejected = async (context, cancellationToken) =>
        {
            context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.HttpContext.Response.ContentType = "application/json";
            var response = new AtithiSuite.Application.DTOs.SystemAdministration.ApiErrorResponse
            {
                Success = false,
                Message = "Too many requests.",
                Errors =
                [
                    new AtithiSuite.Application.DTOs.SystemAdministration.ApiErrorDetail
                    {
                        Code = AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.RateLimited
                    }
                ],
                TraceId = ApiErrorResponseFactory.CurrentTraceId(context.HttpContext)
            };
            object payload = CustomerApiEnvelopeFactory.Applies(context.HttpContext)
                ? CustomerApiEnvelopeFactory.FromApiError(context.HttpContext, response, AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.RateLimited)
                : response;
            await context.HttpContext.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web)), cancellationToken);
        };
    });

    builder.Services.AddHealthChecks();

    // ── Swagger / OpenAPI ─────────────────────────────────────────────────────
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(opts =>
    {
        opts.SwaggerDoc("v1", new() { Title = "Atithi Suite API", Version = "v1" });
        opts.OperationFilter<LocalizationOpenApiOperationFilter>();
        opts.OperationFilter<StandardErrorOpenApiOperationFilter>();
        opts.OperationFilter<ProductionReadinessOpenApiOperationFilter>();

        // JWT Bearer input in Swagger
        opts.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Name         = "Authorization",
            Type         = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme       = "bearer",
            BearerFormat = "JWT",
            In           = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description  = "Enter JWT token (without 'Bearer ' prefix)"
        });
        opts.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id   = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
    });

    // ── Build + Pipeline ──────────────────────────────────────────────────────
    var app = builder.Build();

    app.UseMiddleware<ExceptionMiddleware>();
    app.UseMiddleware<RequestTelemetryMiddleware>();
    app.UseSerilogRequestLogging();
    app.UseRequestLocalization(app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value);
    app.Use(async (context, next) =>
    {
        context.Response.OnStarting(() =>
        {
            var languageCode = CultureInfo.CurrentUICulture.Name;
            context.Response.Headers.ContentLanguage = languageCode is "mr-IN" ? "mr-IN" : "en-IN";
            return Task.CompletedTask;
        });

        await next();
    });

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }
    var themeAssetRoot = app.Configuration["ThemeAssets:RootPath"];
    themeAssetRoot = string.IsNullOrWhiteSpace(themeAssetRoot)
        ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "theme-assets")
        : (Path.IsPathRooted(themeAssetRoot) ? themeAssetRoot : Path.GetFullPath(themeAssetRoot));
    Directory.CreateDirectory(themeAssetRoot);
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(themeAssetRoot),
        RequestPath = app.Configuration["ThemeAssets:RequestPath"] ?? "/theme-assets"
    });
    var roomPhotoRoot = app.Configuration["RoomPhotos:RootPath"];
    roomPhotoRoot = string.IsNullOrWhiteSpace(roomPhotoRoot)
        ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "room-photos")
        : (Path.IsPathRooted(roomPhotoRoot) ? roomPhotoRoot : Path.GetFullPath(roomPhotoRoot));
    Directory.CreateDirectory(roomPhotoRoot);
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(roomPhotoRoot),
        RequestPath = app.Configuration["RoomPhotos:RequestPath"] ?? "/room-photos"
    });
    app.UseCors("VueDev");
    app.UseRateLimiter();
    app.UseMiddleware<StatusCodeEnvelopeMiddleware>();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application failed to start.");
}
finally
{
    Log.CloseAndFlush();
}

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

public partial class Program;
