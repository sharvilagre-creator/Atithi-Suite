using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Application.Validators.Housekeeping;
using Xunit;

namespace AtithiSuite.Application.Tests.Housekeeping;

public sealed class LinenLaundryServiceTests
{
    [Fact]
    public void Inward_validation_requires_outward_line_and_reason_for_exceptions()
    {
        var errors = new Dictionary<string, string[]>();
        var request = new SaveLinenDocumentRequest
        {
            LaundryOutwardId = Guid.NewGuid(),
            CleanDestinationLocationId = Guid.NewGuid(),
            Lines =
            [
                new SaveLinenDocumentLineRequest
                {
                    LinenItemId = Guid.NewGuid(),
                    SentQuantity = 2,
                    ReceivedCleanQuantity = 1,
                    DamagedQuantity = 1
                }
            ]
        };

        LinenLaundryValidators.ValidateDocument("laundry-inwards", request, errors);

        Assert.Contains("lines[0].sourceLineId", errors.Keys);
        Assert.Contains("lines[0].reason", errors.Keys);
    }

    [Fact]
    public void Dirty_collection_validation_requires_source_destination_and_positive_lines()
    {
        var errors = new Dictionary<string, string[]>();
        var request = new SaveLinenDocumentRequest
        {
            Lines =
            [
                new SaveLinenDocumentLineRequest
                {
                    LinenItemId = Guid.NewGuid(),
                    Quantity = 0
                }
            ]
        };

        LinenLaundryValidators.ValidateDocument("dirty-collections", request, errors);

        Assert.Contains("source", errors.Keys);
        Assert.Contains("dirtyDestinationLocationId", errors.Keys);
        Assert.Contains("lines[0].quantity", errors.Keys);
    }

    [Fact]
    public void Service_maps_floor_and_booking_fields_for_documents()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "LinenLaundryService.cs"));

        Assert.Contains("FloorId = request.FloorId", source, StringComparison.Ordinal);
        Assert.Contains("BookingId = request.BookingId", source, StringComparison.Ordinal);
        Assert.Contains("FloorId = record.FloorId", source, StringComparison.Ordinal);
        Assert.Contains("BookingId = record.BookingId", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Repository_uses_stock_posting_procedure_and_safe_line_projection()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "LinenLaundryRepository.cs"));

        Assert.Contains("dbo.sp_LinenStock_PostTransaction", source, StringComparison.Ordinal);
        Assert.Contains("AsTableValuedParameter(\"dbo.LinenStockPostingLineType\")", source, StringComparison.Ordinal);
        Assert.Contains("var sourceProjection", source, StringComparison.Ordinal);
        Assert.DoesNotContain("l.CAST(NULL AS UNIQUEIDENTIFIER)", source, StringComparison.Ordinal);
        Assert.Contains("c.BookingId", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Service_preserves_repository_page_metadata()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "LinenLaundryService.cs"));

        Assert.Contains("PageNumber = page.PageNumber", source, StringComparison.Ordinal);
        Assert.Contains("PageSize = page.PageSize", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Repository_scopes_linen_document_actions_and_guest_charges_to_hotel()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "LinenLaundryRepository.cs"));

        Assert.Contains("ReadDocumentAsync(connection, null, DocumentDefinition.For(documentType), hotelId, documentId", source, StringComparison.Ordinal);
        Assert.Contains("ReadDocumentAsync(connection, transaction, definition, hotelId, documentId", source, StringComparison.Ordinal);
        Assert.Contains("AND h.HotelId = @HotelId", source, StringComparison.Ordinal);
        Assert.Contains("AND HotelId = @HotelId", source, StringComparison.Ordinal);
        Assert.Contains("WHERE FolioId = @FolioId AND HotelId = @HotelId", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Repository_validates_linen_reference_ownership_by_hotel()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "LinenLaundryRepository.cs"));

        Assert.Contains("EnsureStockAdjustmentReferencesBelongToHotelAsync", source, StringComparison.Ordinal);
        Assert.Contains("EnsureDocumentReferencesBelongToHotelAsync", source, StringComparison.Ordinal);
        Assert.Contains("\"dbo.LinenItems\"", source, StringComparison.Ordinal);
        Assert.Contains("\"dbo.LinenLocations\"", source, StringComparison.Ordinal);
        Assert.Contains("\"dbo.Rooms\"", source, StringComparison.Ordinal);
        Assert.Contains("\"dbo.Bookings\"", source, StringComparison.Ordinal);
        Assert.Contains("\"dbo.GuestFolios\"", source, StringComparison.Ordinal);
        Assert.Contains("SELECT COUNT(DISTINCT {keyColumn}) FROM {tableName} WHERE HotelId = @HotelId AND {keyColumn} IN @Ids;", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Repository_rejects_laundry_inward_over_receipt()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "LinenLaundryRepository.cs"));

        Assert.Contains("EnsureLaundryInwardReceiptWithinRemainingAsync", source, StringComparison.Ordinal);
        Assert.Contains("var remaining = line.SentQuantity - alreadyReceived", source, StringComparison.Ordinal);
        Assert.Contains("Laundry inward quantity cannot exceed the remaining outward quantity.", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Repository_applies_linen_report_filters()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "LinenLaundryRepository.cs"));

        Assert.Contains("BuildReportSql", source, StringComparison.Ordinal);
        Assert.Contains("CONVERT(date, {dateColumn}) >= @FromDate", source, StringComparison.Ordinal);
        Assert.Contains("CONVERT(date, {dateColumn}) <= @ToDate", source, StringComparison.Ordinal);
        Assert.Contains("@LinenLocationId", source, StringComparison.Ordinal);
        Assert.Contains("@LinenItemId", source, StringComparison.Ordinal);
        Assert.Contains("@Status", source, StringComparison.Ordinal);
        Assert.Contains("@SearchLike", source, StringComparison.Ordinal);
    }

    private static string Source(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, ".specify", "feature.json")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return Path.Combine(new[] { directory!.FullName }.Concat(parts).ToArray());
    }
}
