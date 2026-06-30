using AtithiSuite.Application.Services.Localization;
using Xunit;

namespace AtithiSuite.Application.Tests.Localization;

public sealed class SeoMetadataPolicyTests
{
    [Fact]
    public void Seo_metadata_policy_allows_empty_or_recommended_length_values()
    {
        var errors = SeoMetadataPolicy.Validate(
            "Ocean View Suite in Mumbai",
            "Book an ocean view suite with breakfast, live availability, and secure online confirmation.");

        Assert.Empty(errors);
    }

    [Fact]
    public void Seo_metadata_policy_rejects_overlong_values_and_markup()
    {
        var errors = SeoMetadataPolicy.Validate(
            new string('T', SeoMetadataPolicy.MaxTitleLength + 1),
            "<strong>Book now</strong>");

        Assert.True(errors.ContainsKey("seoTitle"));
        Assert.True(errors.ContainsKey("seoDescription"));
    }

    [Fact]
    public void Seo_metadata_policy_throws_validation_exception_with_field_errors()
    {
        var exception = Assert.Throws<LocalizationValidationException>(() =>
            SeoMetadataPolicy.ThrowIfInvalid("Valid title", $"Line one{Environment.NewLine}Line two"));

        Assert.Equal("SEO metadata is invalid.", exception.Message);
        Assert.True(exception.Errors.ContainsKey("seoDescription"));
    }
}
