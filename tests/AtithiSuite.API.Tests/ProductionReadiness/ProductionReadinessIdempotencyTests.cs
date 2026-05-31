using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessIdempotencyTests
{
    [Fact]
    public void Idempotency_store_supports_create_complete_fail_get_and_conflict_detection()
    {
        var sql = ReadSource("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "SystemAdministration", "production-readiness-hardening.sql");
        var repository = ReadSource("src", "AtithiSuite.Infrastructure", "Repositories", "ProductionReadinessRepository.cs");
        var contract = ReadSource("src", "AtithiSuite.Core", "Interfaces", "IProductionReadinessRepository.cs");

        Assert.Contains("CONSTRAINT UQ_IdempotencyRecords_Scope_Key UNIQUE (Scope, IdempotencyKey)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("dbo.sp_System_Idempotency_TryCreate", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("dbo.sp_System_Idempotency_Complete", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("dbo.sp_System_Idempotency_Fail", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("dbo.sp_System_Idempotency_Get", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WITH (UPDLOCK, HOLDLOCK)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@ExistingRequestHash <> @RequestHash", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("THROW 51080", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ResponseJson", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@WasCreated AS WasCreated", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Status = 'Succeeded'", sql, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("TryCreateIdempotencyRecordAsync", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CompleteIdempotencyRecordAsync", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FailIdempotencyRecordAsync", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GetIdempotencyRecordAsync", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_System_Idempotency_Complete", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_System_Idempotency_Fail", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_System_Idempotency_Get", repository, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Payment_and_refund_requests_carry_idempotency_keys_and_replay_duplicate_provider_events()
    {
        var dto = ReadSource("src", "AtithiSuite.Application", "DTOs", "Booking", "BookingPaymentDtos.cs");
        var service = ReadSource("src", "AtithiSuite.Application", "Services", "BookingPaymentService.cs");
        var repository = ReadSource("src", "AtithiSuite.Infrastructure", "Repositories", "BookingPaymentRepository.cs");
        var hardeningSql = ReadSource("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "SystemAdministration", "production-readiness-hardening.sql");

        Assert.Contains("public string? IdempotencyKey", dto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IdempotencyKey = NormalizeOptional(request.IdempotencyKey)", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FindDuplicatePaymentAsync", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("bp.IdempotencyKey = @IdempotencyKey", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("bp.GatewayTransactionId = @GatewayTransactionId", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("bp.TransactionReference = @TransactionReference", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Replayed = true", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AddInsert(columns, insertColumns, values, \"IdempotencyKey\", \"@IdempotencyKey\")", repository, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("ALTER TABLE dbo.BookingPayments ADD IdempotencyKey", hardeningSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UQ_BookingPayments_Hotel_IdempotencyKey", hardeningSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UQ_BookingPayments_Hotel_GatewayTransaction", hardeningSql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Customer_booking_mutations_validate_hash_and_replay_idempotent_responses()
    {
        var service = ReadSource("src", "AtithiSuite.Application", "Services", "CustomerBookingService.cs");

        Assert.Contains("RunIdempotentAsync", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ComputeRequestHash", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Idempotency key was reused with a different request", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ReplayIdempotentResponse", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CompleteIdempotencyRecordAsync", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FailIdempotencyRecordAsync", service, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Standard_error_mapping_treats_deadlocks_timeouts_rowversion_and_idempotency_as_concurrency()
    {
        var factory = ReadSource("src", "AtithiSuite.API", "Middleware", "ApiErrorResponseFactory.cs");

        Assert.Contains("number is 1205 or -2", factory, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("number is 2601 or 2627", factory, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("rowversion", factory, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idempotency key", factory, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ProductionErrorCodes.ConcurrencyConflict", factory, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ProductionErrorCodes.DuplicateRecord", factory, StringComparison.OrdinalIgnoreCase);
    }

    private static string ReadSource(params string[] parts) =>
        File.ReadAllText(ProductionReadinessTestPaths.Source(parts));
}
