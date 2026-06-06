using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtReservationParserTests
{
    [Fact]
    public void ParseWebhook_NormalizesMakeMyTripReservationMetadata()
    {
        var parser = new GoMmtResponseParser();

        var result = parser.ParseWebhook(new OtaWebhookRequest
        {
            RawPayload = """
            {
              "eventId": "evt-1",
              "eventType": "BookingCreated",
              "bookingId": "MMT-100",
              "bookingCode": "VCH-100",
              "brand": "MakeMyTrip",
              "voucherUrl": "https://voucher.makemytrip.com/MMT-100",
              "roomTypeCode": "DLX",
              "ratePlanCode": "BAR",
              "packageCode": "DLX-BAR-BF",
              "checkInDate": "2026-06-10",
              "checkOutDate": "2026-06-12",
              "guestName": "Ada Lovelace",
              "guestEmail": "ada@example.com",
              "guestMobile": "9999999999",
              "adults": 2,
              "children": 1,
              "bookingAmount": 7200,
              "currencyCode": "INR",
              "paymentStatus": "Paid",
              "customerPaymentStatus": "Prepaid",
              "invoiceStatus": "Pending",
              "myBiz": true,
              "payment": {
                "collectType": "OTA Collect",
                "grossAmount": 7200,
                "netAmount": 6500
              }
            }
            """
        });

        var normalized = JsonSerializer.Deserialize<OtaNormalizedReservationDto>(result.NormalizedPayloadJson!, JsonOptions)!;

        Assert.True(result.Success);
        Assert.Equal("evt-1", result.EventId);
        Assert.Equal("MMT-100", result.ExternalReservationId);
        Assert.Equal("Create", normalized.ReservationAction);
        Assert.Equal("MAKEMYTRIP", normalized.OtaBookingBrandCode);
        Assert.Equal("https://voucher.makemytrip.com/MMT-100", normalized.GoMmtBookingVoucherUrl);
        Assert.Equal("DLX", normalized.ExternalRoomTypeCode);
        Assert.Equal("BAR", normalized.ExternalRatePlanCode);
        Assert.Equal(new DateOnly(2026, 6, 10), normalized.CheckInDate);
        Assert.Equal(new DateOnly(2026, 6, 12), normalized.CheckoutDate);
        Assert.Equal("Paid", normalized.GoMmtPaymentStatus);
        Assert.Equal("Prepaid", normalized.GoMmtCustomerPaymentStatus);
        Assert.Equal("Pending", normalized.GoMmtInvoiceStatus);
        Assert.True(normalized.IsMyBizBooking);
        Assert.Equal("OTACollect", normalized.PaymentCollectType);
        Assert.NotNull(normalized.GoMmtRawPaymentJson);
    }

    [Theory]
    [InlineData("goibibo booking", "GOIBIBO")]
    [InlineData("untrusted-source", "UNKNOWN")]
    public void ParseWebhook_MapsGoibiboAndUnknownBrands(string brand, string expected)
    {
        var parser = new GoMmtResponseParser();

        var result = parser.ParseWebhook(new OtaWebhookRequest
        {
            RawPayload = $$"""{"eventType":"Create","bookingId":"GI-1","brand":"{{brand}}"}"""
        });
        var normalized = JsonSerializer.Deserialize<OtaNormalizedReservationDto>(result.NormalizedPayloadJson!, JsonOptions)!;

        Assert.True(result.Success);
        Assert.Equal(expected, normalized.OtaBookingBrandCode);
    }

    [Theory]
    [InlineData("BookingCancelled", "Cancel")]
    [InlineData("BookingModified", "Modify")]
    public void ParseWebhook_NormalizesCancellationAndModificationActions(string eventType, string expectedAction)
    {
        var parser = new GoMmtResponseParser();

        var result = parser.ParseWebhook(new OtaWebhookRequest
        {
            RawPayload = $$"""{"eventType":"{{eventType}}","bookingId":"MMT-200","brand":"MMT"}"""
        });
        var normalized = JsonSerializer.Deserialize<OtaNormalizedReservationDto>(result.NormalizedPayloadJson!, JsonOptions)!;

        Assert.True(result.Success);
        Assert.Equal(expectedAction, normalized.ReservationAction);
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
}
