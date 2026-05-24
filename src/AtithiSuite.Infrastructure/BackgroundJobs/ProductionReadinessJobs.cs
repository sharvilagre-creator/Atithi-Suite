using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public interface IProductionReadinessBackgroundJob
{
    string JobName { get; }
    Task ExecuteAsync(CancellationToken cancellationToken = default);
}

public abstract class ProductionReadinessBackgroundJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly ILogger _logger;

    protected ProductionReadinessBackgroundJob(string jobName, IBackgroundJobRepository backgroundJobs, ILogger logger)
    {
        JobName = jobName;
        _backgroundJobs = backgroundJobs;
        _logger = logger;
    }

    public string JobName { get; }

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"{JobName} worker stub is registered.", cancellationToken);
        _logger.LogInformation("Production readiness job {JobName} stub executed", JobName);
    }
}

public sealed class BookingHoldExpiryJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IPaymentGatewayApplicationService _paymentGatewayService;
    private readonly ILogger<BookingHoldExpiryJob> _logger;

    public BookingHoldExpiryJob(
        IBackgroundJobRepository backgroundJobs,
        IPaymentGatewayApplicationService paymentGatewayService,
        ILogger<BookingHoldExpiryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _paymentGatewayService = paymentGatewayService;
        _logger = logger;
    }

    public string JobName => "BookingPaymentHoldExpiryJob";

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var expired = await _paymentGatewayService.ExpireHoldsAsync(DateTime.UtcNow, Guid.Empty, cancellationToken);
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Expired {expired} unpaid booking payment holds.", cancellationToken);
        _logger.LogInformation("Booking hold expiry job expired {ExpiredCount} unpaid holds", expired);
    }
}

public sealed class NotificationRetryJob : ProductionReadinessBackgroundJob
{
    public NotificationRetryJob(IBackgroundJobRepository backgroundJobs, ILogger<NotificationRetryJob> logger) : base(nameof(NotificationRetryJob), backgroundJobs, logger) { }
}

public sealed class CheckInReminderJob : ProductionReadinessBackgroundJob
{
    public CheckInReminderJob(IBackgroundJobRepository backgroundJobs, ILogger<CheckInReminderJob> logger) : base(nameof(CheckInReminderJob), backgroundJobs, logger) { }
}

public sealed class CheckoutReminderJob : ProductionReadinessBackgroundJob
{
    public CheckoutReminderJob(IBackgroundJobRepository backgroundJobs, ILogger<CheckoutReminderJob> logger) : base(nameof(CheckoutReminderJob), backgroundJobs, logger) { }
}

public sealed class PaymentReminderJob : ProductionReadinessBackgroundJob
{
    public PaymentReminderJob(IBackgroundJobRepository backgroundJobs, ILogger<PaymentReminderJob> logger) : base(nameof(PaymentReminderJob), backgroundJobs, logger) { }
}

public sealed class DailyManagerSummaryJob : ProductionReadinessBackgroundJob
{
    public DailyManagerSummaryJob(IBackgroundJobRepository backgroundJobs, ILogger<DailyManagerSummaryJob> logger) : base(nameof(DailyManagerSummaryJob), backgroundJobs, logger) { }
}

public sealed class HousekeepingOverdueTaskJob : ProductionReadinessBackgroundJob
{
    public HousekeepingOverdueTaskJob(IBackgroundJobRepository backgroundJobs, ILogger<HousekeepingOverdueTaskJob> logger) : base(nameof(HousekeepingOverdueTaskJob), backgroundJobs, logger) { }
}

public sealed class MaintenanceOverdueRequestJob : ProductionReadinessBackgroundJob
{
    public MaintenanceOverdueRequestJob(IBackgroundJobRepository backgroundJobs, ILogger<MaintenanceOverdueRequestJob> logger) : base(nameof(MaintenanceOverdueRequestJob), backgroundJobs, logger) { }
}

public sealed class ReportAggregationJob : ProductionReadinessBackgroundJob
{
    public ReportAggregationJob(IBackgroundJobRepository backgroundJobs, ILogger<ReportAggregationJob> logger) : base(nameof(ReportAggregationJob), backgroundJobs, logger) { }
}

public sealed class DatabaseCleanupJob : ProductionReadinessBackgroundJob
{
    public DatabaseCleanupJob(IBackgroundJobRepository backgroundJobs, ILogger<DatabaseCleanupJob> logger) : base(nameof(DatabaseCleanupJob), backgroundJobs, logger) { }
}

public static class ProductionReadinessJobRegistration
{
    public static IServiceCollection AddProductionReadinessBackgroundJobs(this IServiceCollection services)
    {
        services.AddScoped<IProductionReadinessBackgroundJob, BookingHoldExpiryJob>();
        services.AddScoped<RoomBlockExpiryJob>();
        services.AddScoped<IProductionReadinessBackgroundJob>(sp => sp.GetRequiredService<RoomBlockExpiryJob>());
        services.AddScoped<IProductionReadinessBackgroundJob, NotificationRetryJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, CheckInReminderJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, CheckoutReminderJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, PaymentReminderJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, DailyManagerSummaryJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, HousekeepingOverdueTaskJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, MaintenanceOverdueRequestJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, ReportAggregationJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, DatabaseCleanupJob>();
        return services;
    }
}
