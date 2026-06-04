using System.Text.RegularExpressions;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface INotificationRenderingService
{
    NotificationTemplatePreviewResponse RenderPreview(NotificationTemplateRecord template, IReadOnlyDictionary<string, string?> variables);
    NotificationRenderedMessage RenderProduction(NotificationTemplateRecord template, IReadOnlyDictionary<string, string?> variables);
}

public sealed class NotificationRenderingService : INotificationRenderingService
{
    private static readonly Regex TokenPattern = new(@"\{\{(?<name>[A-Za-z0-9_]+)\}\}", RegexOptions.Compiled);

    public NotificationTemplatePreviewResponse RenderPreview(NotificationTemplateRecord template, IReadOnlyDictionary<string, string?> variables)
    {
        var missing = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        return new NotificationTemplatePreviewResponse
        {
            LanguageCode = NormalizeLanguageCode(template.LanguageCode),
            Subject = Render(template.SubjectTemplate, variables, missing, failOnMissing: false),
            Body = Render(template.BodyTemplate, variables, missing, failOnMissing: false) ?? string.Empty,
            MissingVariables = missing.ToList(),
            Warnings = missing.Select(variable => $"Missing sample value for {variable}.").ToList()
        };
    }

    public NotificationRenderedMessage RenderProduction(NotificationTemplateRecord template, IReadOnlyDictionary<string, string?> variables)
    {
        var missing = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var subject = Render(template.SubjectTemplate, variables, missing, failOnMissing: true);
        var body = Render(template.BodyTemplate, variables, missing, failOnMissing: true) ?? string.Empty;
        if (missing.Count > 0)
        {
            throw new NotificationRenderingException($"Missing notification variable(s): {string.Join(", ", missing)}.");
        }

        return new NotificationRenderedMessage(subject, body, NormalizeLanguageCode(template.LanguageCode));
    }

    private static string? Render(string? template, IReadOnlyDictionary<string, string?> variables, ISet<string> missing, bool failOnMissing)
    {
        if (template is null) return null;
        return TokenPattern.Replace(template, match =>
        {
            var name = match.Groups["name"].Value;
            var value = variables.TryGetValue(name, out var exact)
                ? exact
                : variables.FirstOrDefault(pair => pair.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

            if (!string.IsNullOrEmpty(value)) return value;
            missing.Add(name);
            return failOnMissing ? match.Value : string.Empty;
        });
    }

    private static string NormalizeLanguageCode(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "en-IN" : value.Trim();
}

public sealed record NotificationRenderedMessage(string? Subject, string Body, string LanguageCode);

public static class NotificationRenderingData
{
    public static Dictionary<string, string?> ForOtaModification(
        string externalReservationId,
        string? bookingNumber,
        string reviewStatus,
        string riskLevel,
        string? guestName,
        DateOnly? checkInDate,
        DateOnly? checkoutDate,
        decimal? financialImpactAmount,
        string? reviewLink)
    {
        return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["ExternalReservationId"] = externalReservationId,
            ["BookingNumber"] = bookingNumber,
            ["ReviewStatus"] = reviewStatus,
            ["RiskLevel"] = riskLevel,
            ["GuestName"] = guestName,
            ["CheckInDate"] = checkInDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            ["CheckoutDate"] = checkoutDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            ["FinancialImpactAmount"] = financialImpactAmount?.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            ["ReviewLink"] = reviewLink
        };
    }

    public static Dictionary<string, string?> ForOtaBookingImport(
        string externalReservationId,
        string? brandCode,
        string importStatus,
        string? guestName,
        DateOnly? checkInDate,
        DateOnly? checkoutDate,
        string? paymentStatus,
        string? invoiceStatus,
        string importLink,
        string? bookingLink)
    {
        return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["ExternalReservationId"] = externalReservationId,
            ["BrandCode"] = brandCode,
            ["ImportStatus"] = importStatus,
            ["GuestName"] = guestName,
            ["CheckInDate"] = checkInDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            ["CheckoutDate"] = checkoutDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            ["PaymentStatus"] = paymentStatus,
            ["InvoiceStatus"] = invoiceStatus,
            ["ImportLink"] = importLink,
            ["BookingLink"] = bookingLink
        };
    }
}

public sealed class NotificationRenderingException : Exception
{
    public NotificationRenderingException(string message) : base(message)
    {
    }
}
