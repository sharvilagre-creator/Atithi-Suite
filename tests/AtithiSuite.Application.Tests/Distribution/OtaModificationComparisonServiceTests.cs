using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaModificationComparisonServiceTests
{
    private readonly OtaModificationComparisonService _service = new();

    [Fact]
    public void Compare_CreatesStayAndAriImpactRows()
    {
        var result = _service.Compare(Import(new
        {
            checkInDate = "2026-06-02",
            checkoutDate = "2026-06-05",
            externalRoomTypeCode = "DLX",
            externalRatePlanCode = "BAR"
        }), Reference());

        Assert.Contains(result.Changes, change => change.ChangeGroup == "Stay" && change.FieldName == "CheckInDate");
        Assert.Contains(result.Changes, change => change.ChangeGroup == "Stay" && change.RequiresInventoryRecheck);
        Assert.True(result.ImpactSummary.AriImpact);
        Assert.Equal("StayDates", result.ModificationType);
    }

    [Fact]
    public void Compare_CreatesLowRiskGuestAndRequestRows()
    {
        var result = _service.Compare(Import(new
        {
            guestName = "Ada Byron",
            guestEmail = "ada@example.test",
            guestMobile = "9999999999",
            specialRequest = "Late arrival"
        }), Reference());

        Assert.Contains(result.Changes, change => change.ChangeGroup == "Guest" && change.ChangeSeverity == "Low");
        Assert.Contains(result.Changes, change => change.ChangeGroup == "Request" && change.FieldName == "SpecialRequest");
        Assert.False(result.ImpactSummary.InventoryImpact);
    }

    [Fact]
    public void Compare_CreatesMixedHighImpactRowsForRoomRatePriceAndPayment()
    {
        var result = _service.Compare(Import(new
        {
            externalRoomTypeCode = "STE",
            externalRatePlanCode = "NRF",
            totalAmount = 24000m,
            paymentCollectType = "OTACollect"
        }), Reference());

        Assert.Equal("Mixed", result.ModificationType);
        Assert.Contains(result.Changes, change => change.ChangeGroup == "Room");
        Assert.Contains(result.Changes, change => change.ChangeGroup == "Rate");
        Assert.Contains(result.Changes, change => change.ChangeGroup == "Price" && change.RequiresPaymentUpdate);
        Assert.Contains(result.Changes, change => change.ChangeGroup == "Payment");
    }

    private static OtaReservationImportRecord Import(object normalized) => new()
    {
        OtaReservationImportId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        HotelId = Guid.NewGuid(),
        OtaChannelId = 1,
        ReservationAction = "Modify",
        ExternalReservationId = "res-1",
        ExternalRoomTypeCode = "DLX",
        ExternalRatePlanCode = "BAR",
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 3),
        GuestName = "Ada Lovelace",
        GuestEmail = "old@example.test",
        GuestMobile = "8888888888",
        Adults = 1,
        Children = 0,
        TotalAmount = 12000m,
        CurrencyCode = "INR",
        PaymentCollectType = "HotelCollect",
        NormalizedPayloadJson = JsonSerializer.Serialize(normalized, new JsonSerializerOptions(JsonSerializerDefaults.Web))
    };

    private static OtaBookingReferenceRecord Reference() => new()
    {
        OtaBookingReferenceId = Guid.NewGuid(),
        BookingId = Guid.NewGuid(),
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaChannelId = 1,
        ExternalReservationId = "res-1"
    };
}
