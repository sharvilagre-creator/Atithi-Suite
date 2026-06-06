using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaReservationParserTests
{
    [Fact]
    public void Parse_JsonBooking_NormalizesPaymentAndConfirmation()
    {
        var parser = new ExpediaReservationParser(new ExpediaPaymentMapper());

        var result = parser.Parse(new OtaWebhookRequest
        {
            Context = Context(),
            RawPayload = """
            {
              "eventId": "evt-expedia-1",
              "eventType": "Create",
              "reservation": {
                "id": "EXP-1",
                "confirmationNumber": "CNF-1",
                "roomTypeCode": "DLX",
                "ratePlanCode": "BAR",
                "checkInDate": "2026-06-10",
                "checkoutDate": "2026-06-12",
                "guestName": "Expedia Guest",
                "grossAmount": 4800,
                "netAmount": 4080,
                "currency": "INR",
                "businessModel": "ExpediaCollect",
                "virtualCard": {
                  "status": "Available",
                  "tokenReference": "vault://expedia/vcn",
                  "number": "4111111111111234"
                },
                "providerConfirmationStatus": "Pending"
              }
            }
            """
        });

        var normalized = JsonSerializer.Deserialize<OtaNormalizedReservationDto>(result.NormalizedPayloadJson!, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.True(result.Success);
        Assert.Equal("Create", result.EventType);
        Assert.Equal("EXP-1", normalized!.ExternalReservationId);
        Assert.Equal("DLX", normalized.ExternalRoomTypeCode);
        Assert.Equal("BAR", normalized.ExternalRatePlanCode);
        Assert.Equal(new DateOnly(2026, 6, 10), normalized.CheckInDate);
        Assert.Equal(new DateOnly(2026, 6, 12), normalized.CheckoutDate);
        Assert.Equal("Expedia Guest", normalized.GuestName);
        Assert.Equal(4800m, normalized.GrossAmount);
        Assert.Equal(4080m, normalized.NetAmount);
        Assert.Equal(720m, normalized.CommissionAmount);
        Assert.Equal("ExpediaCollect", normalized.PaymentCollectType);
        Assert.Equal("************1234", normalized.MaskedCardNumber);
        Assert.Equal("Pending", normalized.ProviderConfirmationStatus);
    }

    [Fact]
    public void Parse_XmlBooking_NormalizesStayPaymentAndConfirmation()
    {
        var parser = new ExpediaReservationParser(new ExpediaPaymentMapper());

        var result = parser.Parse(new OtaWebhookRequest
        {
            Context = Context(),
            Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["X-Expedia-Event-Type"] = "Create" },
            RawPayload = """
            <Reservation>
              <ReservationId>EXP-XML-1</ReservationId>
              <ConfirmationNumber>CNF-XML-1</ConfirmationNumber>
              <RoomTypeCode>STD</RoomTypeCode>
              <RatePlanCode>RACK</RatePlanCode>
              <CheckInDate>2026-07-01</CheckInDate>
              <CheckoutDate>2026-07-03</CheckoutDate>
              <GuestName>XML Guest</GuestName>
              <GrossAmount>3000</GrossAmount>
              <NetAmount>2550</NetAmount>
              <CurrencyCode>INR</CurrencyCode>
              <BusinessModel>Hotel Collect</BusinessModel>
              <ProviderConfirmationStatus>NotRequired</ProviderConfirmationStatus>
            </Reservation>
            """
        });

        var normalized = JsonSerializer.Deserialize<OtaNormalizedReservationDto>(result.NormalizedPayloadJson!, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.True(result.Success);
        Assert.Equal("EXP-XML-1", normalized!.ExternalReservationId);
        Assert.Equal("STD", normalized.ExternalRoomTypeCode);
        Assert.Equal("RACK", normalized.ExternalRatePlanCode);
        Assert.Equal(new DateOnly(2026, 7, 1), normalized.CheckInDate);
        Assert.Equal(new DateOnly(2026, 7, 3), normalized.CheckoutDate);
        Assert.Equal("HotelCollect", normalized.PaymentCollectType);
        Assert.Equal("NotRequired", normalized.ProviderConfirmationStatus);
    }

    [Fact]
    public void Parse_CancelHeader_ForcesCancelAction()
    {
        var parser = new ExpediaReservationParser(new ExpediaPaymentMapper());

        var result = parser.Parse(new OtaWebhookRequest
        {
            Context = Context(),
            Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["X-Expedia-Event-Type"] = "Cancel" },
            RawPayload = """{"reservation":{"id":"EXP-CANCEL-1","roomTypeCode":"DLX","ratePlanCode":"BAR"}}"""
        });

        var normalized = JsonSerializer.Deserialize<OtaNormalizedReservationDto>(result.NormalizedPayloadJson!, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.True(result.Success);
        Assert.Equal("Cancel", result.EventType);
        Assert.Equal("Cancel", normalized!.ReservationAction);
    }

    private static OtaConnectionContext Context() => new()
    {
        OtaCode = "EXPEDIA",
        ExternalHotelCode = "EXP100",
        ProviderMode = "EXPEDIA_CONNECT",
        Environment = "Sandbox",
        CredentialReference = "vault://expedia/credentials"
    };
}
