using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Auth;
using AtithiSuite.Infrastructure.BackgroundJobs;
using AtithiSuite.Infrastructure.Caching;
using AtithiSuite.Infrastructure.Distribution;
using AtithiSuite.Infrastructure.Notifications;
using AtithiSuite.Infrastructure.Persistence;
using AtithiSuite.Infrastructure.Payments;
using AtithiSuite.Infrastructure.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Serilog;

namespace AtithiSuite.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config)
    {
        DapperTypeHandlers.Register();

        // Dapper and SQL Server stored procedures are the persistence path.
        services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();
        services.AddMemoryCache();
        services.Configure<CacheOptions>(config.GetSection("Cache"));
        services.PostConfigure<CacheOptions>(options =>
        {
            options.EnvironmentName = config["Cache:EnvironmentName"]
                ?? config["ASPNETCORE_ENVIRONMENT"]
                ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                ?? "Development";
            options.ApplyDefaults();
        });

        var cacheSection = config.GetSection("Cache");
        var cacheEnabled = ReadBool(cacheSection["Enabled"], false);
        var cacheProvider = Enum.TryParse<AtithiSuite.Application.Caching.CacheProviderMode>(cacheSection["Provider"], ignoreCase: true, out var parsedProvider)
            ? parsedProvider
            : AtithiSuite.Application.Caching.CacheProviderMode.None;
        var redisConnectionString = cacheSection["Redis:ConnectionString"];
        if (cacheEnabled && cacheProvider == AtithiSuite.Application.Caching.CacheProviderMode.Redis && !string.IsNullOrWhiteSpace(redisConnectionString))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnectionString;
                options.InstanceName = cacheSection["Redis:InstanceName"] ?? "atithi:pms:";
            });
        }

        services.AddSingleton<AtithiSuite.Application.Caching.ICacheKeyBuilder, CacheKeyBuilder>();
        services.AddSingleton<NoOpAppCache>();
        services.AddSingleton<AtithiSuite.Application.Caching.IAppCache>(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<CacheOptions>>().Value;
            options.ApplyDefaults();
            if (!options.Enabled || options.Provider == AtithiSuite.Application.Caching.CacheProviderMode.None)
            {
                return sp.GetRequiredService<NoOpAppCache>();
            }

            return new HybridAppCache(
                sp.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(),
                sp.GetRequiredService<AtithiSuite.Application.Caching.ICacheKeyBuilder>(),
                sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<CacheOptions>>(),
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<HybridAppCache>>(),
                sp.GetService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>());
        });
        services.AddSingleton<AtithiSuite.Application.Caching.ICacheInvalidator>(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<CacheOptions>>().Value;
            options.ApplyDefaults();
            if (!options.Enabled || options.Provider == AtithiSuite.Application.Caching.CacheProviderMode.None)
            {
                return sp.GetRequiredService<NoOpAppCache>();
            }

            return new CacheInvalidator(
                sp.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(),
                sp.GetRequiredService<AtithiSuite.Application.Caching.ICacheKeyBuilder>(),
                sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<CacheOptions>>(),
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<CacheInvalidator>>(),
                sp.GetService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>());
        });
        services.AddSingleton<AtithiSuite.Application.Caching.ICacheHealthProbe, CacheHealthProbe>();
        Log.Information("Cache configuration loaded. Enabled={CacheEnabled}, Provider={CacheProvider}", cacheEnabled, cacheProvider);

        // Polly retry for transient SQL errors (Dapper path)
        var retryPolicy = Policy
            .Handle<SqlException>(ex => ex.Number is 1205 or 1222 or -2 or 4060 or 40197 or 40501 or 40613)
            .Or<TimeoutException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt => TimeSpan.FromMilliseconds(200 * attempt),
                onRetry: (ex, delay, attempt, _) =>
                    Log.Warning(ex, "SQL transient error. Retry {Attempt} after {Delay}ms", attempt, delay.TotalMilliseconds));

        services.AddSingleton<IAsyncPolicy>(retryPolicy);

        // Auth
        services.AddScoped<IJwtService, JwtService>();

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IHotelRepository, HotelRepository>();
        services.AddScoped<IHotelPropertyManagementRepository, HotelPropertyManagementRepository>();
        services.AddScoped<IGuestCustomerRepository, GuestCustomerRepository>();
        services.AddScoped<ISourceChannelRepository, SourceChannelRepository>();
        services.AddScoped<ICommunicationRepository, CommunicationRepository>();
        services.AddScoped<IThemeMasterRepository, ThemeMasterRepository>();
        services.AddScoped<IRateInventoryRepository, RateInventoryRepository>();
        services.AddScoped<IAmenityMasterRepository, AmenityMasterRepository>();
        services.AddScoped<IAmenityLookupRepository, AmenityLookupRepository>();
        services.AddScoped<IAvailabilitySearchRepository, AvailabilitySearchRepository>();
        services.AddScoped<IBookingQuoteRepository, BookingQuoteRepository>();
        services.AddScoped<IBookingPlannerRepository, BookingPlannerRepository>();
        services.AddScoped<IDemandCalendarRepository, DemandCalendarRepository>();
        services.AddScoped<IBookingOperationsRepository, BookingOperationsRepository>();
        services.AddScoped<IBookingLifecycleRepository, BookingLifecycleRepository>();
        services.AddScoped<IBookingPaymentRepository, BookingPaymentRepository>();
        services.AddScoped<IGuestFolioRepository, GuestFolioRepository>();
        services.AddScoped<ICheckoutRepository, CheckoutRepository>();
        services.AddScoped<IHousekeepingRepository, HousekeepingRepository>();
        services.AddScoped<ILinenLaundryRepository, LinenLaundryRepository>();
        services.AddScoped<IMaintenanceRepository, MaintenanceRepository>();
        services.AddScoped<IRoomBlockRepository, RoomBlockRepository>();
        services.AddScoped<IRoomStatusRepository, RoomStatusRepository>();
        services.AddScoped<IReportsDashboardRepository, ReportsDashboardRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<ILocalizationRepository, LocalizationRepository>();
        services.AddScoped<IOtaBookingImportLookupRepository, OtaBookingImportLookupRepository>();
        services.AddScoped<INotificationProvider, EmailNotificationSender>();
        services.AddScoped<IRealtimeNotificationSender, NoOpRealtimeNotificationSender>();
        services.AddHttpClient<FcmPushNotificationSender>((_, client) =>
        {
            client.Timeout = TimeSpan.FromSeconds(ReadInt(config["Notifications:PushHttpTimeoutSeconds"], 15));
        });
        services.AddScoped<IPushNotificationSender>(sp => sp.GetRequiredService<FcmPushNotificationSender>());
        services.AddScoped<PushNotificationProcessor>();
        services.Configure<NotificationWorkerOptions>(options =>
        {
            options.BatchSize = ReadInt(config["Notifications:BatchSize"], 25);
            options.PollIntervalSeconds = ReadInt(config["Notifications:PollIntervalSeconds"], 60);
            options.ProcessingTimeoutMinutes = ReadInt(config["Notifications:ProcessingTimeoutMinutes"], 10);
        });
        services.Configure<NotificationPushOptions>(options =>
        {
            options.RealtimeEnabled = ReadBool(config["Notifications:RealtimeEnabled"], true);
            options.PushEnabled = ReadBool(config["Notifications:PushEnabled"], false);
            options.PushBatchSize = ReadInt(config["Notifications:PushBatchSize"], 50);
            options.PushHttpTimeoutSeconds = ReadInt(config["Notifications:PushHttpTimeoutSeconds"], 15);
            options.FirebaseProjectId = config["Notifications:FirebaseProjectId"];
            options.FirebaseCredentialSecretReference = config["Notifications:FirebaseCredentialSecretReference"];
            options.FirebaseVapidPublicKey = config["Notifications:FirebaseVapidPublicKey"];
        });
        services.Configure<OperationalReminderOptions>(options =>
        {
            options.OperationalTimeZoneId = config["OperationalReminders:OperationalTimeZoneId"]
                ?? config["CheckInReminders:TimeZoneId"]
                ?? "India Standard Time";
            options.DefaultCheckInTimeLocal = config["OperationalReminders:DefaultCheckInTimeLocal"]
                ?? config["CheckInReminders:DefaultCheckInTimeLocal"]
                ?? "02:00 PM";
            options.DefaultCheckoutTimeLocal = config["OperationalReminders:DefaultCheckoutTimeLocal"] ?? "11:00 AM";
            options.ReminderDueWindowMinutes = ReadInt(
                config["OperationalReminders:ReminderDueWindowMinutes"] ?? config["CheckInReminders:DueWindowMinutes"],
                15);
        });
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.Configure<RoomBlockExpiryJobOptions>(options =>
        {
            options.TimeZoneId = config["BackgroundJobs:RoomBlockExpiryJob:TimeZoneId"]
                ?? config["RoomBlocks:ExpiryTimeZoneId"]
                ?? config["OperationalReminders:OperationalTimeZoneId"]
                ?? "India Standard Time";
        });
        services.Configure<ReportAggregationJobOptions>(options =>
        {
            options.TimeZoneId = config["ReportAggregation:TimeZoneId"]
                ?? config["BackgroundJobs:ReportAggregationJob:TimeZoneId"]
                ?? config["OperationalReminders:OperationalTimeZoneId"]
                ?? "India Standard Time";
            options.BackfillDays = ReadInt(
                config["ReportAggregation:BackfillDays"] ?? config["BackgroundJobs:ReportAggregationJob:BackfillDays"],
                3);
        });
        services.Configure<BackgroundJobSchedulerOptions>(options =>
        {
            options.Enabled = ReadBool(config["BackgroundJobs:Enabled"], true);
            options.PollIntervalSeconds = ReadInt(config["BackgroundJobs:PollIntervalSeconds"], 30);
            options.MaxRunsPerPoll = ReadInt(config["BackgroundJobs:MaxRunsPerPoll"], 5);
            options.LeaseSeconds = ReadInt(config["BackgroundJobs:LeaseSeconds"], 180);
            options.HeartbeatIntervalSeconds = ReadInt(config["BackgroundJobs:HeartbeatIntervalSeconds"], 30);
            options.StaleRunTimeoutSeconds = ReadInt(config["BackgroundJobs:StaleRunTimeoutSeconds"], 900);
            options.Jobs.Clear();

            foreach (var section in config.GetSection("BackgroundJobs").GetChildren())
            {
                if (!section.GetChildren().Any())
                {
                    continue;
                }

                options.Jobs[section.Key] = new BackgroundJobScheduleOptions
                {
                    Enabled = ReadBool(section["Enabled"], false),
                    IntervalSeconds = ReadNullableInt(section["IntervalSeconds"]),
                    IntervalMinutes = ReadNullableInt(section["IntervalMinutes"]),
                    Cron = section["Cron"],
                    TimeZoneId = section["TimeZoneId"]
                };
            }
        });
        services.Configure<DatabaseCleanupJobOptions>(options =>
        {
            options.ApiErrorRetentionDays = ReadInt(config["DatabaseCleanup:ApiErrorRetentionDays"], 90);
            options.BackgroundJobRunRetentionDays = ReadInt(config["DatabaseCleanup:BackgroundJobRunRetentionDays"], 30);
            options.NotificationLogRetentionDays = ReadInt(config["DatabaseCleanup:NotificationLogRetentionDays"], 180);
            options.NotificationQueueRetentionDays = ReadInt(config["DatabaseCleanup:NotificationQueueRetentionDays"], 30);
            options.IdempotencyRetentionDays = ReadInt(config["DatabaseCleanup:IdempotencyRetentionDays"], 7);
            options.SupportOperationRetentionDays = ReadInt(config["DatabaseCleanup:SupportOperationRetentionDays"], 180);
            options.ReportExportRetentionDays = ReadInt(config["DatabaseCleanup:ReportExportRetentionDays"], 30);
            options.BatchSize = ReadInt(config["DatabaseCleanup:BatchSize"], 1000);
        });
        services.Configure<AccountingPostingWorkerOptions>(options =>
        {
            options.BatchSize = ReadInt(config["Finance:PostingWorker:BatchSize"], 50);
        });
        services.Configure<CashierShiftOptions>(options =>
        {
            options.TimeZoneId = config["Finance:CashierShift:TimeZoneId"] ?? "India Standard Time";
            options.DefaultGraceMinutesAfterEnd = ReadInt(config["Finance:CashierShift:DefaultGraceMinutesAfterEnd"], 30);
        });
        services.Configure<CashierShiftOverdueJobOptions>(options =>
        {
            options.BatchSize = ReadInt(config["Finance:CashierShiftOverdueJob:BatchSize"], 100);
            options.Reason = config["Finance:CashierShiftOverdueJob:Reason"] ?? "Shift was not closed after planned end time.";
        });
        services.AddHostedService<BackgroundJobSchedulerWorker>();
        services.AddScoped<INewReservationRepository, NewReservationRepository>();
        services.AddScoped<IWalkInBookingRepository, WalkInBookingRepository>();
        services.AddScoped<ICheckInRepository, CheckInRepository>();
        services.AddScoped<IRoomMoveRepository, RoomMoveRepository>();
        services.AddScoped<IBillingPromotionsRepository, BillingPromotionsRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IRoomSetupRepository, RoomSetupRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IIdentityAccessRepository, IdentityAccessRepository>();
        services.AddScoped<IUserSettingsRepository, UserSettingsRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<ICustomerBookingRepository, CustomerBookingRepository>();
        services.AddScoped<ICustomerPaymentHoldExpiryRepository>(sp =>
            (ICustomerPaymentHoldExpiryRepository)sp.GetRequiredService<ICustomerBookingRepository>());
        services.AddScoped<ICustomerDocumentRepository, CustomerDocumentRepository>();
        services.AddScoped<IProductionReadinessRepository, ProductionReadinessRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IBackgroundJobRepository, BackgroundJobRepository>();
        services.AddScoped<IPaymentGatewayRepository, PaymentGatewayRepository>();
        services.AddScoped<IFinanceRepository, FinanceRepository>();
        services.AddScoped<IAccountingPostingRepository, AccountingPostingRepository>();
        services.AddScoped<IFinanceReportRepository, FinanceReportRepository>();
        services.AddScoped<IOtaRepository, OtaRepository>();
        services.AddScoped<IOtaSettlementRepository, OtaSettlementRepository>();
        services.AddHttpClient<RazorpayPaymentGatewayService>(client =>
        {
            client.BaseAddress = new Uri(config["Payments:Razorpay:BaseUrl"] ?? "https://api.razorpay.com/");
            client.Timeout = TimeSpan.FromSeconds(ReadInt(config["Payments:Razorpay:TimeoutSeconds"], 30));
        });
        services.AddScoped<IPaymentGatewayFactory, PaymentGatewayFactory>();
        services.AddScoped<IOtaProviderAdapter, BookingComAdapter>();
        services.AddScoped<IOtaProviderAdapter, ExpediaAdapter>();
        services.AddScoped<IOtaProviderAdapter, AgodaAdapter>();
        services.AddScoped<IOtaProviderAdapter, GoMmtAdapter>();
        services.AddScoped<IOtaProviderAdapter, MakeMyTripAdapter>();
        services.AddScoped<IOtaAriPayloadBuilder, BookingComAriPayloadBuilder>();
        services.AddScoped<IOtaAriPayloadBuilder, AgodaAriPayloadBuilder>();
        services.AddScoped<IOtaAriPayloadBuilder, ExpediaPayloadBuilder>();
        services.AddScoped<IOtaAriPayloadBuilder, GoMmtPayloadBuilder>();
        services.Configure<AgodaOptions>(config.GetSection("Agoda"));
        services.Configure<ExpediaOptions>(config.GetSection("Expedia"));
        services.Configure<GoMmtOptions>(config.GetSection("GoMmt"));
        services.AddScoped<IAgodaTokenCacheService, AgodaTokenCacheService>();
        services.AddScoped<IAgodaAuthService, AgodaAuthService>();
        services.AddScoped<IGoMmtIntegrationService, GoMmtIntegrationService>();
        services.AddScoped<AgodaErrorMapper>();
        services.AddScoped<AgodaProductMapper>();
        services.AddScoped<AgodaBookingParser>();
        services.AddScoped<AgodaCancellationParser>();
        services.AddScoped<AgodaYcsClient>();
        services.AddScoped<AgodaOtaDirectClient>();
        services.AddScoped<ExpediaErrorMapper>();
        services.AddScoped<ExpediaAuthHandler>();
        services.AddScoped<ExpediaPaymentMapper>();
        services.AddScoped<ExpediaProductMapper>();
        services.AddScoped<ExpediaReservationParser>();
        services.AddScoped<ExpediaAvailabilityRateClient>();
        services.AddScoped<ExpediaReservationClient>();
        services.AddScoped<GoMmtAuthService>();
        services.AddHttpClient<GoMmtAriClient>();
        services.AddScoped<GoMmtBookingClient>();
        services.AddScoped<GoMmtPaymentClient>();
        services.AddScoped<GoMmtInvoiceClient>();
        services.AddScoped<GoMmtPayloadBuilder>();
        services.AddScoped<GoMmtResponseParser>();
        services.AddScoped<GoMmtReservationMapper>();
        services.AddScoped<GoMmtPaymentMapper>();
        services.AddScoped<GoMmtSettlementMapper>();
        services.AddScoped<GoMmtErrorMapper>();
        services.AddScoped<GoMmtBookingPullJob>();
        services.AddScoped<GoMmtPaymentStatusSyncJob>();
        services.AddScoped<GoMmtSettlementSyncJob>();
        services.AddScoped<GoMmtInvoiceUploadRetryJob>();
        services.AddScoped<GoMmtReconciliationJob>();
        services.AddScoped<AccountingPostingWorker>();
        services.AddScoped<CashierShiftOverdueJob>();
        services.AddScoped<IOtaProviderFactory, OtaProviderFactory>();
        services.AddScoped<IBackgroundJobExecutionDispatcher, BackgroundJobExecutionDispatcher>();
        services.AddProductionReadinessBackgroundJobs();

        return services;
    }

    private static bool ReadBool(string? value, bool fallback) =>
        bool.TryParse(value, out var parsed) ? parsed : fallback;

    private static int ReadInt(string? value, int fallback) =>
        int.TryParse(value, out var parsed) ? parsed : fallback;

    private static int? ReadNullableInt(string? value) =>
        int.TryParse(value, out var parsed) ? parsed : null;
}
