using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Xunit;
using ProductionAuditLogQuery = AtithiSuite.Core.Entities.AuditLogQuery;
using ProductionAuditLogRecord = AtithiSuite.Core.Entities.AuditLogRecord;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessAuditTests
{
    [Fact]
    public async Task Audit_service_masks_sensitive_values_before_persisting()
    {
        var repository = new CapturingAuditLogRepository();
        var service = new AuditLogService(repository);

        await service.WriteAsync(new AuditLogWriteRequest
        {
            EntityName = "Users",
            EntityId = "user-1",
            ActionType = "Update",
            NewValueJson = "{\"email\":\"guest@example.com\",\"password\":\"PlainText\",\"nested\":{\"apiKey\":\"secret-key\",\"otp\":\"123456\"},\"authorization\":\"Bearer abc.def\"}"
        });

        var json = repository.LastInserted?.NewValueJson ?? string.Empty;
        Assert.Contains("\"email\":\"guest@example.com\"", json);
        Assert.Contains("\"password\":\"***\"", json);
        Assert.Contains("\"apiKey\":\"***\"", json);
        Assert.Contains("\"otp\":\"***\"", json);
        Assert.Contains("\"authorization\":\"***\"", json);
        Assert.DoesNotContain("PlainText", json);
        Assert.DoesNotContain("secret-key", json);
        Assert.DoesNotContain("123456", json);
        Assert.DoesNotContain("abc.def", json);
    }

    [Theory]
    [InlineData("src", "AtithiSuite.Application", "Services", "HotelOperationalSettingsService.cs", "HotelOperationalSettings")]
    [InlineData("src", "AtithiSuite.Application", "Services", "RoomSetupService.cs", "RoomType")]
    [InlineData("src", "AtithiSuite.Application", "Services", "RoomSetupService.cs", "Room")]
    [InlineData("src", "AtithiSuite.Application", "Services", "RoomSetupService.cs", "RoomStatus")]
    [InlineData("src", "AtithiSuite.Application", "Services", "RateInventoryService.cs", "RatePlan")]
    [InlineData("src", "AtithiSuite.Application", "Services", "RateInventoryService.cs", "RoomRate")]
    [InlineData("src", "AtithiSuite.Application", "Services", "RateInventoryService.cs", "RoomInventory")]
    [InlineData("src", "AtithiSuite.Application", "Services", "NewReservationService.cs", "Booking")]
    [InlineData("src", "AtithiSuite.Application", "Services", "BookingOperationsService.cs", "Booking")]
    [InlineData("src", "AtithiSuite.Application", "Services", "BookingLifecycleService.cs", "Booking")]
    [InlineData("src", "AtithiSuite.Application", "Services", "BookingPaymentService.cs", "BookingPayment")]
    [InlineData("src", "AtithiSuite.Application", "Services", "GuestFolioService.cs", "FolioCharge")]
    [InlineData("src", "AtithiSuite.Application", "Services", "CheckInService.cs", "CheckIn")]
    [InlineData("src", "AtithiSuite.Application", "Services", "CheckInService.cs", "RoomAssignment")]
    [InlineData("src", "AtithiSuite.Application", "Services", "RoomMoveService.cs", "RoomMove")]
    [InlineData("src", "AtithiSuite.Application", "Services", "CheckoutService.cs", "Checkout")]
    [InlineData("src", "AtithiSuite.Application", "Services", "CheckoutService.cs", "Invoice")]
    [InlineData("src", "AtithiSuite.Application", "Services", "RoomBlockService.cs", "RoomMaintenanceBlock")]
    [InlineData("src", "AtithiSuite.Application", "Services", "NotificationService.cs", "NotificationProviderSetting")]
    [InlineData("src", "AtithiSuite.Application", "Services", "CommunicationService.cs", "NotificationTemplate")]
    [InlineData("src", "AtithiSuite.Application", "Services", "IdentityAccessService.cs", "Users")]
    [InlineData("src", "AtithiSuite.Application", "Services", "IdentityAccessService.cs", "Roles")]
    public void Transaction_services_write_audit_log_entries(string src, string project, string folder, string fileName, string entityName)
    {
        var path = ProductionReadinessTestPaths.Source(src, project, folder, fileName);
        var source = File.ReadAllText(path);

        Assert.Contains("AuditLogWriter.WriteAsync", source);
        Assert.Contains($"\"{entityName}\"", source);
    }

    private sealed class CapturingAuditLogRepository : IAuditLogRepository
    {
        public ProductionAuditLogRecord? LastInserted { get; private set; }

        public Task<Guid> InsertAsync(ProductionAuditLogRecord record, CancellationToken cancellationToken = default)
        {
            record.Id = Guid.NewGuid();
            LastInserted = record;
            return Task.FromResult(record.Id);
        }

        public Task<PagedResult<ProductionAuditLogRecord>> ListAsync(ProductionAuditLogQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<ProductionAuditLogRecord>());

        public Task<ProductionAuditLogRecord?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<ProductionAuditLogRecord?>(null);
    }
}
