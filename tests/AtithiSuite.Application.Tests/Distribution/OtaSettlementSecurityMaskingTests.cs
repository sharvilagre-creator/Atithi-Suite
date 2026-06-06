using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaSettlementSecurityMaskingTests
{
    [Fact]
    public async Task ImportFile_MasksGuestNamesAndSensitiveRawPayloadValues()
    {
        var settlements = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var service = OtaSettlementServiceFactory.Create(settlements, ota);
        var request = OtaSettlementBatchImportServiceTests.ImportRequest(ota, fileHash: "hash-sensitive");
        request.FileContent =
            "externalReservationId,externalBookingNumber,bookingNumber,guestName,checkIn,checkOut,collectType,gross,commission,tax,tds,net\n" +
            "4111111111111111,token=abc123,vault://ota/credential-secret,Priya Shah,2026-06-01,2026-06-03,bank=123456789012,1000,80,20,0,900\n";

        await service.ImportFileAsync(request, Guid.NewGuid());

        var line = Assert.Single(settlements.Lines);
        Assert.Equal("P***h", line.GuestName);
        Assert.NotNull(line.RawSourceJson);
        Assert.DoesNotContain("4111111111111111", line.RawSourceJson);
        Assert.DoesNotContain("abc123", line.RawSourceJson);
        Assert.DoesNotContain("credential-secret", line.RawSourceJson);
        Assert.DoesNotContain("123456789012", line.RawSourceJson);
        Assert.DoesNotContain("Priya Shah", line.RawSourceJson);
        Assert.Contains("***MASKED", line.RawSourceJson);
    }

    [Fact]
    public async Task LineDetail_HidesRawPayloadUnlessExplicitlyRequested()
    {
        var settlements = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var service = OtaSettlementServiceFactory.Create(settlements, ota);
        await service.ImportFileAsync(OtaSettlementBatchImportServiceTests.ImportRequest(ota, fileHash: "hash-raw-toggle"), Guid.NewGuid());
        var line = Assert.Single(settlements.Lines);

        var hidden = await service.GetLineAsync(line.LineId, includeRawPayload: false);
        var shown = await service.GetLineAsync(line.LineId, includeRawPayload: true);

        Assert.Null(hidden!.RawSourceJson);
        Assert.NotNull(shown!.RawSourceJson);
    }
}
