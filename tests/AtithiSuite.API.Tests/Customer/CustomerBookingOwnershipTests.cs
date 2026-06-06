using System.Security.Claims;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerBookingOwnershipTests
{
    private static readonly Guid ActorUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OwnedBookingId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ForeignBookingId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid ForeignPaymentId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid ForeignInvoiceId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public async Task List_ReturnsOnlyOwnedBookingsAndUsesCurrentCustomerActor()
    {
        var service = new RecordingCustomerBookingService();
        var controller = BookingController(service);

        var action = await controller.List(new CustomerBookingListQuery { Status = "Confirmed", Page = 2, PageSize = 5 }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(action);
        var page = Assert.IsType<CustomerPagedResult<CustomerBookingSummaryDto>>(ok.Value);
        var booking = Assert.Single(page.Items);
        Assert.Equal(OwnedBookingId, booking.BookingId);
        Assert.Equal(ActorUserId, service.LastActorUserId);
        Assert.DoesNotContain(page.Items, item => item.BookingId == ForeignBookingId);
    }

    [Fact]
    public async Task NonOwnedBookingLookups_ReturnGenericNotFoundWithoutForeignIdentifiers()
    {
        var service = new RecordingCustomerBookingService();
        var controller = BookingController(service);

        var byId = await controller.Get(ForeignBookingId, CancellationToken.None);
        var byReference = await controller.GetByReference("FOREIGN-1001", CancellationToken.None);
        var payments = await controller.Payments(ForeignBookingId, CancellationToken.None);

        AssertNotFoundWithoutLeak(byId, ForeignBookingId.ToString(), "FOREIGN-1001");
        AssertNotFoundWithoutLeak(byReference, ForeignBookingId.ToString(), "FOREIGN-1001");
        AssertNotFoundWithoutLeak(payments, ForeignBookingId.ToString(), "FOREIGN-1001");
    }

    [Fact]
    public async Task NonOwnedPaymentSession_ReturnsForbiddenWithoutSessionPayload()
    {
        var service = new RecordingCustomerBookingService();
        var controller = BookingController(service);

        var action = await controller.PaymentSession(ForeignPaymentId, CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(action);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);
        var error = Assert.IsType<CustomerApiErrorResponse>(forbidden.Value);
        Assert.Contains("does not belong", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(ForeignPaymentId.ToString(), error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task NonOwnedVoucherInvoiceAndReceiptEndpoints_ReturnGenericNotFound()
    {
        var service = new RecordingCustomerDocumentService();
        var controller = DocumentController(service);

        var voucher = await controller.Voucher(ForeignBookingId, CancellationToken.None);
        var invoice = await controller.Invoice(ForeignInvoiceId, CancellationToken.None);
        var invoiceDownload = await controller.InvoiceDownload(ForeignInvoiceId, CancellationToken.None);
        var receipt = await controller.Receipt(ForeignPaymentId, CancellationToken.None);
        var receiptDownload = await controller.ReceiptDownload(ForeignPaymentId, CancellationToken.None);

        AssertNotFoundWithoutLeak(voucher, ForeignBookingId.ToString(), "FOREIGN-1001");
        AssertNotFoundWithoutLeak(invoice, ForeignInvoiceId.ToString(), "INV-FOREIGN");
        AssertNotFoundWithoutLeak(invoiceDownload, ForeignInvoiceId.ToString(), "INV-FOREIGN");
        AssertNotFoundWithoutLeak(receipt, ForeignPaymentId.ToString(), "RCT-FOREIGN");
        AssertNotFoundWithoutLeak(receiptDownload, ForeignPaymentId.ToString(), "RCT-FOREIGN");
        Assert.Equal(ActorUserId, service.LastActorUserId);
    }

    private static CustomerBookingsController BookingController(ICustomerBookingService service) => new(service)
    {
        ControllerContext = new ControllerContext { HttpContext = HttpContext() }
    };

    private static CustomerDocumentsController DocumentController(ICustomerDocumentService service) => new(service, new ConfigurationManager())
    {
        ControllerContext = new ControllerContext { HttpContext = HttpContext() }
    };

    private static DefaultHttpContext HttpContext() => new()
    {
        User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, ActorUserId.ToString())],
            authenticationType: "Test"))
    };

    private static void AssertNotFoundWithoutLeak(IActionResult action, params string[] leakedValues)
    {
        var notFound = Assert.IsType<NotFoundObjectResult>(action);
        var error = Assert.IsType<CustomerApiErrorResponse>(notFound.Value);
        Assert.Contains("not found", error.Message, StringComparison.OrdinalIgnoreCase);
        foreach (var leakedValue in leakedValues)
        {
            Assert.DoesNotContain(leakedValue, error.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    private sealed class RecordingCustomerBookingService : ICustomerBookingService
    {
        public Guid LastActorUserId { get; private set; }

        public Task<CustomerPagedResult<CustomerBookingSummaryDto>> ListBookingsAsync(CustomerBookingListQuery query, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastActorUserId = actorUserId;
            return Task.FromResult(new CustomerPagedResult<CustomerBookingSummaryDto>
            {
                Items =
                [
                    new CustomerBookingSummaryDto
                    {
                        BookingId = OwnedBookingId,
                        BookingNumber = "OWNED-1001",
                        HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        HotelName = "Atithi Grand Pune",
                        RoomTypeName = "Deluxe Room",
                        CheckInDate = new DateOnly(2026, 6, 10),
                        CheckoutDate = new DateOnly(2026, 6, 12),
                        BookingStatus = "Confirmed",
                        PaymentStatus = "Paid",
                        GrandTotalAmount = 2360m
                    }
                ],
                TotalCount = 1,
                Page = query.Page,
                PageSize = query.PageSize
            });
        }

        public Task<CustomerBookingDetailDto> GetBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) =>
            bookingId == OwnedBookingId
                ? Task.FromResult(new CustomerBookingDetailDto { BookingId = OwnedBookingId, BookingNumber = "OWNED-1001" })
                : throw new CustomerApiNotFoundException("Booking was not found.");

        public Task<CustomerBookingDetailDto> GetBookingByReferenceAsync(string bookingNumber, Guid actorUserId, CancellationToken cancellationToken = default) =>
            bookingNumber.Equals("OWNED-1001", StringComparison.OrdinalIgnoreCase)
                ? Task.FromResult(new CustomerBookingDetailDto { BookingId = OwnedBookingId, BookingNumber = "OWNED-1001" })
                : throw new CustomerApiNotFoundException("Booking was not found.");

        public Task<IReadOnlyList<CustomerPaymentHistoryDto>> GetPaymentHistoryAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) =>
            bookingId == OwnedBookingId
                ? Task.FromResult<IReadOnlyList<CustomerPaymentHistoryDto>>(Array.Empty<CustomerPaymentHistoryDto>())
                : throw new CustomerApiNotFoundException("Booking was not found.");

        public Task<CustomerPaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new PaymentGatewayForbiddenException("Payment session does not belong to this customer.");

        public Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAvailabilitySearchResponse> SearchAvailabilityAsync(CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAvailabilityOptionDto> QuoteAsync(CustomerBookingQuoteRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingResponse> CreateBookingAsync(CustomerBookingCreateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerCancellationQuoteDto> QuoteCancellationAsync(Guid bookingId, CustomerCancellationQuoteRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> CancelAsync(Guid bookingId, CustomerCancelBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> InitiatePaymentAsync(Guid bookingId, CustomerPaymentInitiateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> ConfirmPaymentAsync(Guid bookingId, CustomerPaymentConfirmRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPaymentStatusDto> GetPaymentStatusAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingCustomerDocumentService : ICustomerDocumentService
    {
        public Guid LastActorUserId { get; private set; }

        public Task<CustomerDocumentDto> GetVoucherAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastActorUserId = actorUserId;
            throw new CustomerApiNotFoundException("Voucher was not found.");
        }

        public Task<CustomerInvoiceDto> GetInvoiceAsync(Guid invoiceId, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastActorUserId = actorUserId;
            throw new CustomerApiNotFoundException("Invoice was not found.");
        }

        public Task<CustomerInvoiceDto> GetInvoiceDownloadAsync(Guid invoiceId, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastActorUserId = actorUserId;
            throw new CustomerApiNotFoundException("Invoice was not found.");
        }

        public Task<CustomerReceiptDto> GetReceiptAsync(Guid paymentId, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastActorUserId = actorUserId;
            throw new CustomerApiNotFoundException("Receipt was not found.");
        }

        public Task<CustomerReceiptDto> GetReceiptDownloadAsync(Guid paymentId, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastActorUserId = actorUserId;
            throw new CustomerApiNotFoundException("Receipt was not found.");
        }

        public Task<IReadOnlyList<CustomerDocumentDto>> GetDocumentsAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CustomerInvoiceDto>> GetInvoicesAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerInvoiceDto> GetLatestInvoiceForBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CustomerReceiptDto>> GetReceiptsAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerIdProofUploadResponse> UploadIdProofAsync(CustomerIdProofUploadCommand command, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerIdProofUploadResponse> UploadDocumentAsync(CustomerIdProofUploadCommand command, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeleteDocumentAsync(Guid bookingId, Guid documentId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
