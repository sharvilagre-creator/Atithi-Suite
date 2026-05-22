using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessServiceHardeningTests
{
    [Fact]
    public async Task Customer_scope_rejects_mismatched_repository_identity()
    {
        var requestedUserId = Guid.NewGuid();
        var service = new CustomerIdentityScopeService(new CustomerScopeRepository(new CustomerIdentityScopeRecord
        {
            UserId = Guid.NewGuid(),
            CustomerIds = [Guid.NewGuid()]
        }));

        await Assert.ThrowsAsync<CustomerApiForbiddenException>(() => service.ResolveAsync(requestedUserId));
    }

    [Fact]
    public async Task Refund_processing_requires_audit_reason()
    {
        var repository = new RefundRepository();
        var service = new BookingPaymentService(repository, NullLogger<BookingPaymentService>.Instance);

        var exception = await Assert.ThrowsAsync<BookingPaymentValidationException>(() =>
            service.ProcessRefundAsync(Guid.NewGuid(), new ProcessRefundRequest
            {
                RefundMethodId = 1,
                PaymentMode = "Cash",
                RefundAmount = 10m,
                CurrencyCode = "INR",
                Remarks = " "
            }, Guid.NewGuid()));

        Assert.Contains("remarks", exception.Errors.Keys);
        Assert.False(repository.ProcessRefundCalled);
    }

    private sealed class CustomerScopeRepository : ICustomerBookingRepository
    {
        private readonly CustomerIdentityScopeRecord _scope;

        public CustomerScopeRepository(CustomerIdentityScopeRecord scope) => _scope = scope;

        public Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(_scope);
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
        public Task<CustomerProfileRecord?> GetProfileAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerProfileRecord> UpsertProfileAsync(CustomerProfileUpdateCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RefundRepository : IBookingPaymentRepository
    {
        public bool ProcessRefundCalled { get; private set; }

        public Task<BookingPaymentSummaryRecord?> GetPaymentSummaryAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            Task.FromResult<BookingPaymentSummaryRecord?>(new BookingPaymentSummaryRecord
            {
                BookingId = bookingId,
                BookingNumber = "BK-1001",
                HotelId = Guid.NewGuid(),
                HotelName = "Atithi",
                GuestName = "Guest",
                CheckInDate = DateOnly.FromDateTime(DateTime.UtcNow.Date),
                CheckoutDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(1)),
                BookingStatus = "Cancelled",
                PaymentStatus = "RefundDue",
                CurrencyCode = "INR",
                GrandTotalAmount = 100m,
                PaidAmount = 100m,
                BalanceAmount = 0m,
                RefundDueAmount = 25m
            });

        public Task<ProcessRefundResult?> ProcessRefundAsync(ProcessRefundCommand command, CancellationToken cancellationToken = default)
        {
            ProcessRefundCalled = true;
            return Task.FromResult<ProcessRefundResult?>(new ProcessRefundResult());
        }

        public Task<IReadOnlyList<BookingPaymentHistoryRecord>> GetBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CollectPaymentResult?> CollectPaymentAsync(CollectPaymentCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentReceiptRecord?> GetReceiptAsync(Guid paymentId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPaymentDueResult> GetBookingsDueAsync(BookingPaymentDueCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RefundDueResult> GetRefundsDueAsync(RefundDueCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BookingRefundHistoryRecord>> GetBookingRefundsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HotelPaymentHistoryResult> GetPaymentHistoryAsync(PaymentHistoryCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
