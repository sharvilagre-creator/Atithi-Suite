using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class CheckoutControllerEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CheckoutControllerEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Departures_ReturnsDepartureRows()
    {
        var service = new StubCheckoutService();
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICheckoutService>();
                services.AddSingleton<ICheckoutService>(service);
            });
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Staff");
        client.DefaultRequestHeaders.Add(TestAuthHandler.HotelAccessHeader, NewReservationTestData.HotelId.ToString());
        var response = await client.GetAsync($"/api/v1/hotels/{NewReservationTestData.HotelId}/departures?departureDate=2026-06-04&balanceStatus=Due&search=BK-000777");
        var payload = await response.Content.ReadFromJsonAsync<DepartureListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payload);
        Assert.Single(payload.Items);
        Assert.Equal(NewReservationTestData.HotelId, service.LastDepartureHotelId);
        Assert.Equal(new DateOnly(2026, 6, 4), service.LastDepartureQuery?.DepartureDate);
        Assert.Equal("Due", service.LastDepartureQuery?.BalanceStatus);
        Assert.Equal("BK-000777", service.LastDepartureQuery?.Search);
        Assert.Equal(AmenityTestData.OwnerId, service.LastActorId);
        Assert.Equal("King Bed", payload.Items[0].BedTypeName);
    }

    [Fact]
    public async Task ConfirmCheckout_ForManagerPassesBalanceOverridePermission()
    {
        var service = new StubCheckoutService();
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICheckoutService>();
                services.AddSingleton<ICheckoutService>(service);
            });
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Manager");
        client.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, ProductionPermissions.CheckoutPerform);
        var request = new ConfirmCheckoutRequest
        {
            BookingRowVersion = "AAAAAAAAB9E=",
            FolioRowVersion = "AAAAAAAACDE=",
            BillingTo = "Guest",
            BillingName = "Asha Patel",
            RoomKeysReturned = true,
            MiniBarChecked = true,
            HousekeepingNotified = true,
            BalanceAllowed = true,
            BalanceAllowedReason = "Corporate credit approved"
        };

        var response = await client.PostAsJsonAsync($"/api/v1/bookings/{NewReservationTestData.BookingId}/checkout", request);
        var payload = await response.Content.ReadFromJsonAsync<CheckoutApiResponse<CheckoutConfirmationDto>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payload?.Data);
        Assert.Equal("INV-2026-000026", payload.Data.InvoiceNumber);
        Assert.Equal(NewReservationTestData.BookingId, service.LastCheckoutBookingId);
        Assert.True(service.LastHasBalanceOverridePermission);
        Assert.Equal(AmenityTestData.OwnerId, service.LastActorId);
        Assert.Equal("Asha Patel", service.LastCheckoutRequest?.BillingName);
    }

    [Fact]
    public async Task Readiness_ReturnsBadRequestForValidationFailures()
    {
        var service = new StubCheckoutService { ThrowReadinessValidation = true };
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICheckoutService>();
                services.AddSingleton<ICheckoutService>(service);
            });
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Staff");
        var response = await client.GetAsync($"/api/v1/bookings/{NewReservationTestData.BookingId}/checkout-readiness");
        var payload = await response.Content.ReadFromJsonAsync<NewReservationErrorResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(payload);
        Assert.Contains("Booking must be checked in", payload.Message);
    }

    [Fact]
    public async Task InvoicePreview_ReturnsSnapshotLinesWithoutInvoiceNumber()
    {
        var service = new StubCheckoutService();
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICheckoutService>();
                services.AddSingleton<ICheckoutService>(service);
            });
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Accounts");
        client.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, ProductionPermissions.CheckoutPerform);
        var response = await client.PostAsJsonAsync($"/api/v1/bookings/{NewReservationTestData.BookingId}/invoice-preview", new InvoiceBillingRequest
        {
            BillingTo = "Guest",
            BillingName = "Asha Patel"
        });
        var payload = await response.Content.ReadFromJsonAsync<InvoicePreviewResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payload?.InvoicePreview);
        Assert.Null(payload.InvoicePreview.InvoiceNumber);
        Assert.Single(payload.InvoicePreview.Lines);
        Assert.Equal("RoomCharge", payload.InvoicePreview.Lines[0].LineType);
        Assert.Equal("Asha Patel", service.LastPreviewRequest?.BillingName);
    }

    [Fact]
    public async Task ConfirmCheckout_ReturnsConflictWhenServiceRejectsTransaction()
    {
        var service = new StubCheckoutService { ThrowConflictOnConfirm = true };
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICheckoutService>();
                services.AddSingleton<ICheckoutService>(service);
            });
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Staff");
        client.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, ProductionPermissions.CheckoutPerform);
        var response = await client.PostAsJsonAsync($"/api/v1/bookings/{NewReservationTestData.BookingId}/checkout", new ConfirmCheckoutRequest
        {
            BillingTo = "Guest",
            BillingName = "Asha Patel",
            RoomKeysReturned = true,
            MiniBarChecked = true,
            HousekeepingNotified = true
        });
        var payload = await response.Content.ReadFromJsonAsync<NewReservationErrorResponse>();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.NotNull(payload);
        Assert.Contains("rolled back", payload.Message);
    }

    [Fact]
    public async Task InvoiceDetailAndList_ReturnIssuedInvoiceSnapshots()
    {
        var service = new StubCheckoutService();
        var invoiceId = Guid.Parse("88888888-8888-8888-8888-888888888888");
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICheckoutService>();
                services.AddSingleton<ICheckoutService>(service);
            });
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Accounts");
        client.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, ProductionPermissions.BookingView);
        client.DefaultRequestHeaders.Add(TestAuthHandler.HotelAccessHeader, NewReservationTestData.HotelId.ToString());
        var detailResponse = await client.GetAsync($"/api/v1/invoices/{invoiceId}");
        var detail = await detailResponse.Content.ReadFromJsonAsync<InvoiceDetailDto>();
        var listResponse = await client.GetAsync($"/api/v1/hotels/{NewReservationTestData.HotelId}/invoices?fromDate=2026-06-01&toDate=2026-06-30&search=INV");
        var list = await listResponse.Content.ReadFromJsonAsync<InvoiceListResponse>();

        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.NotNull(detail);
        Assert.Equal("INV-2026-000026", detail.InvoiceNumber);
        Assert.NotNull(list);
        Assert.Single(list.Items);
        Assert.Equal("INV", service.LastInvoiceListQuery?.Search);
    }

    private sealed class StubCheckoutService : ICheckoutService
    {
        public Guid LastDepartureHotelId { get; private set; }
        public DepartureListQuery? LastDepartureQuery { get; private set; }
        public InvoiceBillingRequest? LastPreviewRequest { get; private set; }
        public InvoiceListQuery? LastInvoiceListQuery { get; private set; }
        public Guid LastCheckoutBookingId { get; private set; }
        public ConfirmCheckoutRequest? LastCheckoutRequest { get; private set; }
        public Guid LastActorId { get; private set; }
        public bool LastHasBalanceOverridePermission { get; private set; }
        public bool ThrowReadinessValidation { get; init; }
        public bool ThrowConflictOnConfirm { get; init; }

        public Task<DepartureListResponse> GetDeparturesAsync(Guid hotelId, DepartureListQuery query, Guid actorId, CancellationToken cancellationToken = default)
        {
            LastDepartureHotelId = hotelId;
            LastDepartureQuery = query;
            LastActorId = actorId;

            return Task.FromResult(new DepartureListResponse
            {
                HotelId = hotelId,
                DepartureDate = query.DepartureDate ?? new DateOnly(2026, 6, 4),
                TotalCount = 1,
                PageNumber = 1,
                PageSize = 50,
                Items =
                [
                    new()
                    {
                        BookingId = NewReservationTestData.BookingId,
                        BookingNumber = "BK-000777",
                        GuestName = "Asha Patel",
                        MobileNumber = "+91-9876543210",
                        RoomNumber = "101",
                        RoomTypeName = "Deluxe",
                        BedTypeName = "King Bed",
                        CheckInDate = new DateOnly(2026, 6, 1),
                        CheckoutDate = new DateOnly(2026, 6, 4),
                        Nights = 3,
                        FolioTotal = 12000,
                        PaidAmount = 9000,
                        BalanceAmount = 3000,
                        PaymentStatus = "PartiallyPaid",
                        FolioStatus = "Open",
                        BookingStatus = "CheckedIn",
                        CurrencyCode = "INR",
                        CanCheckout = false
                    }
                ]
            });
        }

        public Task<CheckoutReadinessDto> GetReadinessAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
        {
            if (ThrowReadinessValidation)
            {
                throw new CheckoutValidationException("Booking must be checked in before checkout.", new Dictionary<string, string[]>
                {
                    ["bookingStatus"] = ["Booking must be checked in."]
                });
            }

            return Task.FromResult(new CheckoutReadinessDto { BookingId = bookingId, BookingNumber = "BK-000777", CanCheckout = true });
        }

        public Task<InvoicePreviewResponse> PreviewInvoiceAsync(Guid bookingId, InvoiceBillingRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            LastPreviewRequest = request;
            return Task.FromResult(new InvoicePreviewResponse
            {
                InvoicePreview = new InvoicePreviewDto
                {
                    BillingName = request.BillingName,
                    CurrencyCode = "INR",
                    SubTotalAmount = 12000,
                    TaxAmount = 1440,
                    GrandTotalAmount = 13440,
                    PaidAmount = 13440,
                    Lines =
                    [
                        new()
                        {
                            LineType = "RoomCharge",
                            ServiceDate = new DateOnly(2026, 6, 1),
                            Description = "Deluxe Room",
                            Quantity = 1,
                            UnitAmount = 12000,
                            GrossAmount = 12000,
                            TaxPercentage = 12,
                            TaxAmount = 1440,
                            NetAmount = 13440,
                            DisplayOrder = 1
                        }
                    ],
                    TaxBreakdowns =
                    [
                        new()
                        {
                            TaxName = "GST 12%",
                            TaxPercentage = 12,
                            TaxableAmount = 12000,
                            TaxAmount = 1440
                        }
                    ]
                }
            });
        }

        public Task<CheckoutApiResponse<CheckoutConfirmationDto>> ConfirmCheckoutAsync(Guid bookingId, ConfirmCheckoutRequest request, Guid actorId, bool hasBalanceOverridePermission, CancellationToken cancellationToken = default)
        {
            if (ThrowConflictOnConfirm)
            {
                throw new CheckoutConflictException("Checkout transaction rolled back because the folio changed.");
            }

            LastCheckoutBookingId = bookingId;
            LastCheckoutRequest = request;
            LastActorId = actorId;
            LastHasBalanceOverridePermission = hasBalanceOverridePermission;

            return Task.FromResult(new CheckoutApiResponse<CheckoutConfirmationDto>
            {
                Success = true,
                Message = "Checkout completed successfully.",
                Data = new CheckoutConfirmationDto
                {
                    BookingId = bookingId,
                    BookingNumber = "BK-000777",
                    BookingStatus = "CheckedOut",
                    InvoiceId = Guid.Parse("88888888-8888-8888-8888-888888888888"),
                    InvoiceNumber = "INV-2026-000026",
                    FolioStatus = "Closed",
                    RoomStatus = "Vacant",
                    HousekeepingStatus = "Dirty",
                    CheckedOutOnUtc = new DateTime(2026, 6, 4, 7, 30, 0, DateTimeKind.Utc)
                }
            });
        }

        public Task<InvoiceDetailDto> GetInvoiceAsync(Guid invoiceId, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new InvoiceDetailDto
            {
                InvoiceId = invoiceId,
                InvoiceIdValue = invoiceId,
                InvoiceNumber = "INV-2026-000026",
                BillingName = "Asha Patel",
                CurrencyCode = "INR",
                GrandTotalAmount = 13440,
                PaidAmount = 13440,
                HotelName = "Sunshine Grand Hotel",
                BookingId = NewReservationTestData.BookingId,
                BookingNumber = "BK-000777",
                GuestName = "Asha Patel",
                Lines =
                [
                    new()
                    {
                        LineType = "RoomCharge",
                        Description = "Deluxe Room",
                        Quantity = 1,
                        UnitAmount = 12000,
                        GrossAmount = 12000,
                        TaxAmount = 1440,
                        NetAmount = 13440
                    }
                ]
            });

        public Task<InvoiceListResponse> GetInvoicesAsync(Guid hotelId, InvoiceListQuery query, Guid actorId, CancellationToken cancellationToken = default)
        {
            LastInvoiceListQuery = query;
            return Task.FromResult(new InvoiceListResponse
            {
                HotelId = hotelId,
                TotalCount = 1,
                Items =
                [
                    new()
                    {
                        InvoiceId = Guid.Parse("88888888-8888-8888-8888-888888888888"),
                        InvoiceNumber = "INV-2026-000026",
                        BookingId = NewReservationTestData.BookingId,
                        BookingNumber = "BK-000777",
                        GuestName = "Asha Patel",
                        BillingName = "Asha Patel",
                        InvoiceDateUtc = new DateTime(2026, 6, 4, 7, 30, 0, DateTimeKind.Utc),
                        BillingTo = "Guest",
                        CurrencyCode = "INR",
                        GrandTotalAmount = 13440,
                        PaidAmount = 13440,
                        InvoiceStatus = "Issued"
                    }
                ]
            });
        }
    }
}
