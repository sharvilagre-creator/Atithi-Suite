using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Filters;
using AtithiSuite.API.Hubs;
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
    ValidateProductionSecurityConfiguration(builder.Configuration, builder.Environment);

    // ── Serilog ───────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((ctx, svc, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(svc)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "AtithiSuite.API")
        .Enrich.WithProperty("Environment", ctx.HostingEnvironment.EnvironmentName)
        .WriteTo.Console()
        .WriteTo.Seq(ctx.Configuration["Seq:ServerUrl"] ?? "http://localhost:5341"));

    // ── Infrastructure (Dapper, repositories, JWT) ───────────────────
    builder.Services.AddInfrastructure(builder.Configuration);

    // ── Application services ──────────────────────────────────────────────────
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IIdentityAccessService, IdentityAccessService>();
    builder.Services.AddScoped<IUserSettingsService, UserSettingsService>();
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
    builder.Services.AddScoped<IAmenityLookupService, AmenityLookupService>();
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
    builder.Services.AddScoped<ILinenLaundryService, LinenLaundryService>();
    builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
    builder.Services.AddScoped<IRoomBlockService, RoomBlockService>();
    builder.Services.AddScoped<IRoomStatusService, RoomStatusService>();
    builder.Services.AddScoped<IReportsDashboardService, ReportsDashboardService>();
    builder.Services.AddScoped<INotificationService, NotificationService>();
    builder.Services.AddScoped<INotificationRenderingService, NotificationRenderingService>();
    builder.Services.AddScoped<INotificationEventPublisher, NotificationEventPublisher>();
    builder.Services.AddScoped<INewReservationService, NewReservationService>();
    builder.Services.Configure<WalkInBookingOptions>(options =>
    {
        options.QuoteTokenSecret = builder.Configuration["WalkInBooking:QuoteTokenSecret"]
            ?? builder.Configuration["Jwt:Key"]
            ?? options.QuoteTokenSecret;
        if (int.TryParse(builder.Configuration["WalkInBooking:QuoteTokenMinutes"], out var quoteTokenMinutes))
        {
            options.QuoteTokenMinutes = quoteTokenMinutes;
        }
        if (int.TryParse(builder.Configuration["WalkInBooking:RoomHoldMinutes"], out var roomHoldMinutes))
        {
            options.RoomHoldMinutes = roomHoldMinutes;
        }
    });
    builder.Services.AddSingleton<IWalkInRoomHoldService, InMemoryWalkInRoomHoldService>();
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
    builder.Services.AddScoped<IRealtimeNotificationSender, SignalRNotificationSender>();
    builder.Services.AddScoped<IProductionReadinessService, ProductionReadinessService>();
    builder.Services.AddScoped<IAuditLogService, AuditLogService>();
    builder.Services.AddScoped<IBackgroundJobAdminService, BackgroundJobAdminService>();
    builder.Services.AddScoped<ISystemHealthService, SystemHealthService>();
    builder.Services.AddScoped<IFileAssetService, FileAssetService>();
    builder.Services.AddScoped<IPaymentGatewayApplicationService, PaymentGatewayApplicationService>();
    builder.Services.AddScoped<IPaymentWebhookSignatureValidator, PaymentWebhookSignatureValidator>();
    builder.Services.AddScoped<IOtaWebhookSignatureValidator, OtaWebhookSignatureValidator>();
    builder.Services.AddScoped<IFinanceSetupService, FinanceSetupService>();
    builder.Services.AddScoped<IAccountingPostingService, AccountingPostingService>();
    builder.Services.AddScoped<IFinanceJournalService, FinanceJournalService>();
    builder.Services.AddScoped<IFinanceReceivableService, FinanceReceivableService>();
    builder.Services.AddScoped<IFinanceCashBankService, FinanceCashBankService>();
    builder.Services.AddScoped<ICashierShiftService, CashierShiftService>();
    builder.Services.AddScoped<IBankReconciliationService, BankReconciliationService>();
    builder.Services.AddScoped<IFinanceReportService, FinanceReportService>();
    builder.Services.AddScoped<IOtaConnectionService, OtaConnectionService>();
    builder.Services.AddScoped<IAgodaIntegrationService, AgodaIntegrationService>();
    builder.Services.AddScoped<IExpediaIntegrationService, ExpediaIntegrationService>();
    builder.Services.AddScoped<IOtaAriQueueService, OtaAriQueueService>();
    builder.Services.AddScoped<IOtaAriChangePublisher, OtaAriChangePublisher>();
    builder.Services.AddScoped<IOtaAriModelBuilder, OtaAriModelBuilder>();
    builder.Services.AddScoped<IOtaProviderPolicyService, OtaProviderPolicyService>();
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
    builder.Services.AddScoped<IOtaBookingImportApplicationService, OtaBookingImportApplicationService>();
    builder.Services.AddScoped<IOtaReservationImportService, OtaReservationImportService>();
    builder.Services.AddScoped<IOtaNeedsReviewService, OtaNeedsReviewService>();
    builder.Services.AddScoped<IOtaErrorCenterService, OtaErrorCenterService>();
    builder.Services.AddScoped<IOtaReconciliationService, OtaReconciliationService>();
    builder.Services.AddScoped<IOtaGoLiveReadinessService, OtaGoLiveReadinessService>();
    builder.Services.AddScoped<IOtaCertificationScenarioService, OtaCertificationScenarioService>();
    builder.Services.AddScoped<IOtaConnectionHealthService, OtaConnectionHealthService>();
    builder.Services.AddScoped<IOtaOperationalAlertService, OtaOperationalAlertService>();
    builder.Services.AddScoped<IOtaSupportActionService, OtaSupportActionService>();
    builder.Services.AddScoped<IOtaSettlementFinanceService, OtaSettlementFinanceService>();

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
    builder.Services.AddSignalR();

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
            opts.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    if (!string.IsNullOrWhiteSpace(accessToken) &&
                        context.HttpContext.Request.Path.StartsWithSegments("/hubs/notifications"))
                    {
                        context.Token = accessToken;
                    }

                    return Task.CompletedTask;
                }
            };
        });

    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy(HotelAccessRequirement.PolicyName, policy => policy.Requirements.Add(new HotelAccessRequirement()));

        void AddPermissionPolicy(string policyName, string permissionCode) =>
            options.AddPolicy(policyName, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.Requirements.Add(new PermissionRequirement(permissionCode));
            });

        void AddExactPermissionPolicy(string permissionCode) => AddPermissionPolicy(permissionCode, permissionCode);

        AddPermissionPolicy("room.move.view", ProductionPermissions.RoomMove);
        AddPermissionPolicy("room.move.create", ProductionPermissions.RoomMove);
        AddPermissionPolicy("room.move.history.view", ProductionPermissions.RoomMove);
        AddPermissionPolicy(CheckoutPermissions.DeparturesView, ProductionPermissions.BookingView);
        AddPermissionPolicy(CheckoutPermissions.View, CheckoutPermissions.View);
        AddPermissionPolicy(CheckoutPermissions.Perform, ProductionPermissions.CheckoutPerform);
        AddPermissionPolicy(CheckoutPermissions.WithBalance, CheckoutPermissions.WithBalance);
        AddPermissionPolicy(InvoicePermissions.Generate, ProductionPermissions.CheckoutPerform);
        AddPermissionPolicy(InvoicePermissions.View, InvoicePermissions.View);
        AddPermissionPolicy(InvoicePermissions.Print, InvoicePermissions.Print);
        AddPermissionPolicy(InvoicePermissions.Download, InvoicePermissions.View);
        AddPermissionPolicy(HousekeepingPermissions.DashboardView, HousekeepingPermissions.TaskView);
        AddExactPermissionPolicy(HousekeepingPermissions.TaskView);
        AddExactPermissionPolicy(HousekeepingPermissions.TaskCreate);
        AddExactPermissionPolicy(HousekeepingPermissions.TaskAssign);
        AddExactPermissionPolicy(HousekeepingPermissions.TaskStart);
        AddExactPermissionPolicy(HousekeepingPermissions.TaskComplete);
        AddExactPermissionPolicy(HousekeepingPermissions.TaskInspect);
        AddExactPermissionPolicy(HousekeepingPermissions.TaskFailInspection);
        AddExactPermissionPolicy(MaintenancePermissions.RequestView);
        AddExactPermissionPolicy(MaintenancePermissions.RequestCreate);
        AddExactPermissionPolicy(MaintenancePermissions.RequestAssign);
        AddExactPermissionPolicy(MaintenancePermissions.RequestStart);
        AddExactPermissionPolicy(MaintenancePermissions.RequestComplete);
        AddExactPermissionPolicy(MaintenancePermissions.RequestReopen);
        AddExactPermissionPolicy(MaintenancePermissions.RequestCancel);
        AddExactPermissionPolicy(RoomBlockPermissions.View);
        AddExactPermissionPolicy(RoomBlockPermissions.Create);
        AddExactPermissionPolicy(RoomBlockPermissions.Release);
        AddExactPermissionPolicy(RoomStatusPermissions.Override);
        AddExactPermissionPolicy(RoomStatusPermissions.HistoryView);
        foreach (var permission in new[]
        {
            LinenPermissions.DashboardView,
            LinenPermissions.ItemView,
            LinenPermissions.ItemManage,
            LinenPermissions.LocationView,
            LinenPermissions.LocationManage,
            LinenPermissions.StockView,
            LinenPermissions.StockAdjust,
            LinenPermissions.DirtyCollectionView,
            LinenPermissions.DirtyCollectionCreate,
            LinenPermissions.DirtyCollectionPost,
            LinenPermissions.LaundryOutwardView,
            LinenPermissions.LaundryOutwardCreate,
            LinenPermissions.LaundryOutwardPost,
            LinenPermissions.LaundryInwardView,
            LinenPermissions.LaundryInwardCreate,
            LinenPermissions.LaundryInwardPost,
            LinenPermissions.IssueView,
            LinenPermissions.IssueCreate,
            LinenPermissions.IssuePost,
            LinenPermissions.DamageLossView,
            LinenPermissions.DamageLossCreate,
            LinenPermissions.DamageLossApprove,
            LinenPermissions.DamageLossPost,
            LinenPermissions.DamageLossCreateGuestCharge,
            LinenPermissions.ReportView
        })
        {
            AddExactPermissionPolicy(permission);
        }
        AddPermissionPolicy(DashboardPermissions.ManagementView, ProductionPermissions.ReportView);
        AddPermissionPolicy(DashboardPermissions.FrontDeskView, ProductionPermissions.ReportView);
        AddPermissionPolicy(DashboardPermissions.RevenueView, ProductionPermissions.ReportView);
        AddPermissionPolicy(DashboardPermissions.HousekeepingView, ProductionPermissions.ReportView);
        AddPermissionPolicy(DashboardPermissions.MaintenanceView, ProductionPermissions.ReportView);
        AddPermissionPolicy(ReportPermissions.DefinitionView, ProductionPermissions.ReportView);
        AddExactPermissionPolicy(ReportPermissions.BookingView);
        AddExactPermissionPolicy(ReportPermissions.OccupancyView);
        AddExactPermissionPolicy(ReportPermissions.RevenueView);
        AddExactPermissionPolicy(ReportPermissions.PaymentView);
        AddPermissionPolicy(ReportPermissions.InvoiceView, ProductionPermissions.ReportView);
        AddExactPermissionPolicy(ReportPermissions.TaxView);
        AddPermissionPolicy(ReportPermissions.GuestView, ProductionPermissions.ReportView);
        AddExactPermissionPolicy(ReportPermissions.HousekeepingView);
        AddPermissionPolicy(ReportPermissions.MaintenanceView, ProductionPermissions.ReportView);
        AddExactPermissionPolicy(ReportPermissions.AuditView);
        AddExactPermissionPolicy(ReportPermissions.Export);
        AddPermissionPolicy(ReportPermissions.ExportExcel, ReportPermissions.Export);
        AddPermissionPolicy(ReportPermissions.ExportPdf, ReportPermissions.Export);
        AddPermissionPolicy(ReportPermissions.ExportCsv, ReportPermissions.Export);
        foreach (var permission in new[]
        {
            ProductionPermissions.FinanceChartOfAccountsView,
            ProductionPermissions.FinancePeriodView,
            ProductionPermissions.FinancePostingView,
            ProductionPermissions.FinanceJournalView,
            ProductionPermissions.FinanceReceivableView,
            ProductionPermissions.FinanceBankReconciliationView,
            ProductionPermissions.FinanceTaxView,
            ProductionPermissions.FinanceReportTrialBalance,
            ProductionPermissions.FinanceReportGeneralLedger,
            ProductionPermissions.FinanceReportProfitLoss,
            ProductionPermissions.FinanceReportBalanceSheet,
            ProductionPermissions.FinanceReportReceivables,
            ProductionPermissions.FinanceReportTax
        })
        {
            AddExactPermissionPolicy(permission);
        }

        foreach (var permission in new[]
        {
            ProductionPermissions.FinanceChartOfAccountsManage,
            ProductionPermissions.FinancePeriodManage,
            ProductionPermissions.FinancePeriodLock,
            ProductionPermissions.FinancePeriodReopen,
            ProductionPermissions.FinancePostingRetry,
            ProductionPermissions.FinancePostingManual,
            ProductionPermissions.FinanceJournalCreate,
            ProductionPermissions.FinanceJournalPost,
            ProductionPermissions.FinanceJournalReverse,
            ProductionPermissions.FinanceReceivableAdjust,
            ProductionPermissions.FinanceCashierApprove,
            ProductionPermissions.FinanceBankReconciliationManage,
            ProductionPermissions.FinanceTaxExport,
            ProductionPermissions.FinanceExport
        })
        {
            AddExactPermissionPolicy(permission);
        }

        AddExactPermissionPolicy(ProductionPermissions.FinanceCashierOpen);
        AddExactPermissionPolicy(ProductionPermissions.FinanceCashierClose);
        AddPermissionPolicy(NotificationPermissions.TemplateView, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.TemplateCreate, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.TemplateEdit, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.TemplateDelete, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.TemplateTest, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.QueueView, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.QueueRetry, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.QueueCancel, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.LogView, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.LogResend, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.InAppView, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.InAppSend, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.PushDevicesManage, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.PreferencesManage, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.RulesManage, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.RemindersManage, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.ManualSend, ProductionPermissions.NotificationManage);
        AddPermissionPolicy(NotificationPermissions.ProviderSettingsManage, ProductionPermissions.NotificationManage);
        foreach (var permission in new[]
        {
            ProductionPermissions.OtaGoLiveView,
            ProductionPermissions.OtaGoLiveValidate,
            ProductionPermissions.OtaGoLiveApprove,
            ProductionPermissions.OtaGoLiveMarkLive,
            ProductionPermissions.OtaGoLiveSuspend,
            ProductionPermissions.OtaTestScenarioView,
            ProductionPermissions.OtaTestScenarioRun,
            ProductionPermissions.OtaHealthView,
            ProductionPermissions.OtaMonitoringView,
            ProductionPermissions.OtaAlertView,
            ProductionPermissions.OtaAlertAcknowledge,
            ProductionPermissions.OtaAlertResolve,
            ProductionPermissions.OtaSupportTestConnection,
            ProductionPermissions.OtaSupportRetrySync,
            ProductionPermissions.OtaSupportFullRefresh,
            ProductionPermissions.OtaSupportReconciliation,
            ProductionPermissions.OtaSupportRefreshToken,
            ProductionPermissions.OtaSupportRawPayloadView,
            ProductionPermissions.OtaSettlementDashboardView,
            ProductionPermissions.OtaSettlementBatchView,
            ProductionPermissions.OtaSettlementBatchCreate,
            ProductionPermissions.OtaSettlementBatchEdit,
            ProductionPermissions.OtaSettlementImport,
            ProductionPermissions.OtaSettlementAutoMatch,
            ProductionPermissions.OtaSettlementManualMatch,
            ProductionPermissions.OtaSettlementAcceptDifference,
            ProductionPermissions.OtaSettlementCreateDispute,
            ProductionPermissions.OtaSettlementResolveDispute,
            ProductionPermissions.OtaSettlementBankMatch,
            ProductionPermissions.OtaSettlementPostAccounting,
            ProductionPermissions.OtaSettlementClose,
            ProductionPermissions.OtaSettlementReportView,
            ProductionPermissions.OtaSettlementRawPayloadView
        })
        {
            AddExactPermissionPolicy(permission);
        }

        options.AddPolicy("customer.self-service", policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireAssertion(context =>
            {
                var isCustomerIdentity =
                    context.User.IsInRole("Customer") ||
                    context.User.Claims.Any(claim => claim.Type == "user_type" && string.Equals(claim.Value, "Customer", StringComparison.OrdinalIgnoreCase)) ||
                    context.User.HasClaim(claim => claim.Type == "customer_account_id");

                var hasCustomerAccess = context.User.Claims.Any(claim =>
                    claim.Type == "permission" &&
                    string.Equals(claim.Value, ProductionPermissions.CustomerApiAccess, StringComparison.OrdinalIgnoreCase));

                return isCustomerIdentity && hasCustomerAccess;
            });
        });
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

    app.Use(async (context, next) =>
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

            if (!app.Environment.IsDevelopment())
            {
                headers["Content-Security-Policy"] =
                    "default-src 'self'; " +
                    "base-uri 'self'; " +
                    "object-src 'none'; " +
                    "frame-ancestors 'none'; " +
                    "img-src 'self' data: blob: https://www.google-analytics.com; " +
                    "style-src 'self' 'unsafe-inline'; " +
                    "script-src 'self' https://www.googletagmanager.com; " +
                    "font-src 'self' data:; " +
                    "connect-src 'self' ws: wss: https://www.google-analytics.com https://region1.google-analytics.com;";
            }
            return Task.CompletedTask;
        });

        await next();
    });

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
        app.UseHsts();
        app.UseHttpsRedirection();
    }
    app.UseDefaultFiles();
    app.UseStaticFiles();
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
    app.MapHub<NotificationHub>("/hubs/notifications");
    app.MapControllers();
    app.MapFallbackToFile("index.html");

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

static void ValidateProductionSecurityConfiguration(IConfiguration configuration, IWebHostEnvironment environment)
{
    if (environment.IsDevelopment())
    {
        return;
    }

    var errors = new List<string>();
    var jwtKey = configuration["Jwt:Key"];
    if (IsPlaceholderSecret(jwtKey) || jwtKey!.Length < 32)
    {
        errors.Add("Jwt:Key must be a non-placeholder secret with at least 32 characters.");
    }

    var connectionString = configuration.GetConnectionString("Default");
    if (Contains(connectionString, "TrustServerCertificate=True"))
    {
        errors.Add("ConnectionStrings:Default must not use TrustServerCertificate=True in production.");
    }

    if (string.Equals(configuration["AllowedHosts"], "*", StringComparison.Ordinal))
    {
        errors.Add("AllowedHosts must be restricted in production.");
    }

    var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? configuration.GetSection("AllowedOrigins").Get<string[]>()
        ?? [];
    if (allowedOrigins.Any(origin =>
            origin == "*" ||
            Contains(origin, "localhost") ||
            Contains(origin, "127.0.0.1")))
    {
        errors.Add("CORS allowed origins must not include wildcards or localhost origins in production.");
    }

    if (configuration.GetValue<bool>("Identity:ExposeDevelopmentSecrets"))
    {
        errors.Add("Identity:ExposeDevelopmentSecrets must be false in production.");
    }

    if (configuration.GetValue<bool>("CustomerApi:OnlinePaymentEnabled"))
    {
        var provider = configuration["CustomerApi:PaymentProviderName"] ?? "ConfiguredGateway";
        if (!configuration.GetValue<bool>($"Payments:{provider}:LiveMode"))
        {
            errors.Add($"Payments:{provider}:LiveMode must be true when online payments are enabled in production.");
        }

        if (IsPlaceholderSecret(configuration[$"Payments:{provider}:WebhookSecret"]))
        {
            errors.Add($"Payments:{provider}:WebhookSecret must be configured in production.");
        }
    }

    if (configuration.GetValue<bool>("CustomerApi:DocumentUploadEnabled") &&
        !configuration.GetValue<bool>("Storage:VirusScanEnabled"))
    {
        errors.Add("Storage:VirusScanEnabled must be true when document uploads are enabled in production.");
    }

    if (Contains(configuration["WalkInDocumentUploads:RootPath"], "wwwroot"))
    {
        errors.Add("WalkInDocumentUploads:RootPath must be outside wwwroot in production.");
    }

    if (errors.Count > 0)
    {
        throw new InvalidOperationException("Production security configuration is invalid: " + string.Join(" ", errors));
    }
}

static bool IsPlaceholderSecret(string? value) =>
    string.IsNullOrWhiteSpace(value) ||
    Contains(value, "CHANGE_ME") ||
    Contains(value, "CONFIGURE_IN_SECRET_STORE") ||
    Contains(value, "PLACEHOLDER");

static bool Contains(string? value, string expected) =>
    value?.Contains(expected, StringComparison.OrdinalIgnoreCase) == true;

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

public partial class Program;
