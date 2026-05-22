using FluentValidation;

namespace AtithiSuite.Application.Validators.Hotel;

public sealed class HotelMediaUploadRequest
{
    public string AssetType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeInBytes { get; set; }
}

public sealed class HotelMediaUploadValidator : AbstractValidator<HotelMediaUploadRequest>
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly string[] AllowedContentTypes = ["image/jpeg", "image/png", "image/webp"];

    public HotelMediaUploadValidator()
    {
        RuleFor(x => x.AssetType).NotEmpty().MaximumLength(30);
        RuleFor(x => x.FileName)
            .NotEmpty()
            .Must(name => AllowedExtensions.Contains(Path.GetExtension(name).ToLowerInvariant()))
            .WithMessage("Allowed file types are jpg, jpeg, png, and webp.");
        RuleFor(x => x.ContentType)
            .NotEmpty()
            .Must(contentType => AllowedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Allowed content types are image/jpeg, image/png, and image/webp.");
        RuleFor(x => x.FileSizeInBytes)
            .LessThanOrEqualTo(5 * 1024 * 1024)
            .WithMessage("Hotel media file size cannot exceed 5 MB.");
    }
}
