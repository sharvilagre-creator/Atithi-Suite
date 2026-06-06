namespace AtithiSuite.Application.DTOs.Distribution;

public sealed class OtaNeedsReviewItemDto
{
    public Guid NeedsReviewItemId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid OtaReservationImportId { get; set; }
    public string ReviewReason { get; set; } = string.Empty;
    public string? SuggestedAction { get; set; }
    public string ReviewStatus { get; set; } = "Open";
    public Guid? AssignedToUserId { get; set; }
    public string? ResolutionAction { get; set; }
    public string? ResolutionNote { get; set; }
    public Guid? ResolvedBy { get; set; }
    public DateTime? ResolvedOnUtc { get; set; }
    public string? AriQueueMessage { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaCancellationDecisionDto
{
    public bool CanAutoCancel { get; set; }
    public string Decision { get; set; } = "NeedsReview";
    public string Reason { get; set; } = string.Empty;
}

public sealed class OtaModificationDecisionDto
{
    public string Decision { get; set; } = "NeedsReview";
    public string Reason { get; set; } = "OTA modifications require manual review.";
}
