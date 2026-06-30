namespace AtithiSuite.Application.Services.Localization;

public static class SeoMetadataPolicy
{
    public const int MaxTitleLength = 70;
    public const int MaxDescriptionLength = 160;

    public static IReadOnlyDictionary<string, string[]> Validate(string? seoTitle, string? seoDescription)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateField(errors, "seoTitle", seoTitle, MaxTitleLength);
        ValidateField(errors, "seoDescription", seoDescription, MaxDescriptionLength);
        return errors;
    }

    public static void ThrowIfInvalid(string? seoTitle, string? seoDescription)
    {
        var errors = Validate(seoTitle, seoDescription);
        if (errors.Count > 0)
        {
            throw new LocalizationValidationException("SEO metadata is invalid.", errors);
        }
    }

    private static void ValidateField(Dictionary<string, string[]> errors, string fieldName, string? value, int maxLength)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            return;
        }

        if (normalized.Length > maxLength)
        {
            errors[fieldName] = [$"Must be {maxLength} characters or fewer."];
            return;
        }

        if (normalized.Contains('<', StringComparison.Ordinal) ||
            normalized.Contains('>', StringComparison.Ordinal) ||
            normalized.Any(char.IsControl))
        {
            errors[fieldName] = ["Must not contain HTML tags or control characters."];
        }
    }
}

public sealed class LocalizationValidationException : Exception
{
    public LocalizationValidationException(string message, IReadOnlyDictionary<string, string[]> errors)
        : base(message)
    {
        Errors = errors;
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
