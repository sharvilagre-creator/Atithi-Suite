using System.Globalization;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services.Localization;

public interface ILocalizedMessageService
{
    LocalizedMessageDescriptor ResolveMessageCode(string? messageCode);
    LocalizedMessageDescriptor ResolveValidationMessage(string? fieldName, string? message);
}

public sealed record LocalizedMessageDescriptor(string MessageCode, string ResourceKey, string DefaultMessage);

public sealed class LocalizedMessageService : ILocalizedMessageService
{
    private readonly IMissingTranslationService? _missingTranslations;

    private static readonly LocalizedMessageDescriptor ValidationFailed = new(
        ProductionErrorCodes.ValidationError,
        "ValidationFailed",
        "Validation failed.");

    private static readonly LocalizedMessageDescriptor ValidationRequired = new(
        "VALIDATION_REQUIRED",
        "Required",
        "This field is required.");

    private static readonly LocalizedMessageDescriptor ValidationInvalidEmail = new(
        "VALIDATION_INVALID_EMAIL",
        "InvalidEmail",
        "Enter a valid email address.");

    private static readonly LocalizedMessageDescriptor ValidationPasswordTooShort = new(
        "VALIDATION_PASSWORD_TOO_SHORT",
        "PasswordTooShort",
        "Password must be at least 8 characters.");

    private static readonly LocalizedMessageDescriptor ValidationInvalidValue = new(
        "VALIDATION_INVALID_VALUE",
        "InvalidValue",
        "Invalid value.");

    private static readonly Dictionary<string, LocalizedMessageDescriptor> Messages = new(StringComparer.OrdinalIgnoreCase)
    {
        [ProductionErrorCodes.ValidationError] = ValidationFailed,
        [ProductionErrorCodes.Unauthorized] = new(ProductionErrorCodes.Unauthorized, "Unauthorized", "Unauthorized."),
        [ProductionErrorCodes.Forbidden] = new(ProductionErrorCodes.Forbidden, "Forbidden", "Forbidden."),
        [ProductionErrorCodes.NotFound] = new(ProductionErrorCodes.NotFound, "NotFound", "Not found."),
        [ProductionErrorCodes.ConcurrencyConflict] = new(ProductionErrorCodes.ConcurrencyConflict, "Conflict", "Conflict."),
        [ProductionErrorCodes.RateLimited] = new(ProductionErrorCodes.RateLimited, "RateLimited", "Too many requests."),
        [ProductionErrorCodes.UnexpectedError] = new(ProductionErrorCodes.UnexpectedError, "UnexpectedError", "An unexpected error occurred."),
        ["CUSTOMER_ACCOUNT_MISSING"] = new("CUSTOMER_ACCOUNT_MISSING", "CustomerAccountMissing", "Customer account identity is missing."),
        ["USER_LANGUAGE_UPDATED"] = new("USER_LANGUAGE_UPDATED", "UserLanguageUpdated", "Language preference updated."),
        ["CUSTOMER_LANGUAGE_UPDATED"] = new("CUSTOMER_LANGUAGE_UPDATED", "CustomerLanguageUpdated", "Language preference updated.")
    };

    public LocalizedMessageService(IMissingTranslationService? missingTranslations = null) =>
        _missingTranslations = missingTranslations;

    public LocalizedMessageDescriptor ResolveMessageCode(string? messageCode)
    {
        var normalized = NormalizeMessageCode(messageCode);
        if (Messages.TryGetValue(normalized, out var descriptor))
        {
            return descriptor;
        }

        LogMissingResourceKey("ApiMessage", normalized, "API");
        return new LocalizedMessageDescriptor(normalized, normalized, Humanize(normalized));
    }

    public LocalizedMessageDescriptor ResolveValidationMessage(string? fieldName, string? message)
    {
        var normalizedMessage = message?.Trim() ?? string.Empty;
        if (normalizedMessage.Length == 0)
        {
            return ValidationInvalidValue;
        }

        if (normalizedMessage.Contains("required", StringComparison.OrdinalIgnoreCase))
        {
            return ValidationRequired;
        }

        if (normalizedMessage.Contains("email", StringComparison.OrdinalIgnoreCase) &&
            (normalizedMessage.Contains("invalid", StringComparison.OrdinalIgnoreCase) ||
             normalizedMessage.Contains("format", StringComparison.OrdinalIgnoreCase) ||
             normalizedMessage.Contains("valid", StringComparison.OrdinalIgnoreCase)))
        {
            return ValidationInvalidEmail;
        }

        if (normalizedMessage.Contains("at least 8", StringComparison.OrdinalIgnoreCase) ||
            normalizedMessage.Contains("minimum length", StringComparison.OrdinalIgnoreCase))
        {
            return ValidationPasswordTooShort;
        }

        var fieldCode = NormalizeMessageCode(fieldName);
        if (fieldCode != "REQUEST")
        {
            LogMissingResourceKey("ValidationMessage", $"VALIDATION_{fieldCode}", "Validation");
        }

        return fieldCode == "REQUEST"
            ? ValidationInvalidValue
            : new LocalizedMessageDescriptor($"VALIDATION_{fieldCode}", "InvalidValue", normalizedMessage);
    }

    public static string NormalizeMessageCode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return ProductionErrorCodes.UnexpectedError;
        }

        var normalized = new List<char>(value.Length + 8);
        var previousWasSeparator = false;

        foreach (var character in value.Trim())
        {
            if (char.IsLetterOrDigit(character))
            {
                normalized.Add(char.ToUpperInvariant(character));
                previousWasSeparator = false;
                continue;
            }

            if (!previousWasSeparator && normalized.Count > 0)
            {
                normalized.Add('_');
                previousWasSeparator = true;
            }
        }

        while (normalized.Count > 0 && normalized[^1] == '_')
        {
            normalized.RemoveAt(normalized.Count - 1);
        }

        return normalized.Count == 0 ? ProductionErrorCodes.UnexpectedError : new string(normalized.ToArray());
    }

    private static string Humanize(string messageCode)
    {
        var words = messageCode
            .Split('_', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(word => word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word[1..].ToLowerInvariant());

        return string.Join(' ', words) + ".";
    }

    private void LogMissingResourceKey(string resourceType, string resourceKey, string moduleName)
    {
        if (_missingTranslations is null)
        {
            return;
        }

        _ = _missingTranslations.LogMissingAsync(new MissingTranslationLogCommand
        {
            LanguageCode = CultureInfo.CurrentUICulture.Name,
            ResourceType = resourceType,
            ResourceKey = resourceKey,
            ModuleName = moduleName
        });
    }
}
