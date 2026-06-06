namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class RoomImportTemplateDto
{
    public string FileName { get; set; } = "room-import-template.csv";
    public string ContentType { get; set; } = "text/csv";
    public string Content { get; set; } = string.Empty;
}

public sealed class RoomImportValidateRequest
{
    public string? FileName { get; set; }
    public string Content { get; set; } = string.Empty;
}

public sealed class RoomImportValidationResultDto
{
    public Guid BatchId { get; set; }
    public int TotalRows { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public IReadOnlyList<RoomImportRowResultDto> Rows { get; set; } = [];
}

public sealed class RoomImportCommitResultDto
{
    public Guid BatchId { get; set; }
    public int CreatedCount { get; set; }
    public int FailedCount { get; set; }
    public IReadOnlyList<RoomImportRowResultDto> Rows { get; set; } = [];
}

public sealed class RoomImportRowResultDto
{
    public int RowNumber { get; set; }
    public string? RoomNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Message { get; set; }
    public Guid? RoomId { get; set; }
}
