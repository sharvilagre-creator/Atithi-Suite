using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace AtithiSuite.API.Filters;

public sealed class ProductionReadinessOpenApiOperationFilter : IOperationFilter
{
    private const string AdminApis = "Admin APIs";
    private const string CustomerApis = "Customer APIs";
    private const string PublicApis = "Public APIs";
    private const string MobileApis = "Mobile APIs";
    private const string PaymentWebhooks = "Payment Webhooks";
    private const string NotificationWebhooks = "Notification Webhooks";
    private const string ReportsApis = "Reports APIs";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var path = "/" + context.ApiDescription.RelativePath?.TrimStart('/');
        var tag = ResolveAudienceTag(path);
        operation.Tags = [new OpenApiTag { Name = tag }];

        operation.Extensions["x-api-audience"] = new OpenApiString(tag);
        operation.Extensions["x-standard-error-envelope"] = new OpenApiBoolean(true);
        operation.Extensions["x-rate-limit-policy"] = new OpenApiString(ResolveRateLimit(path, context));
        operation.Extensions["x-authorization"] = new OpenApiString(ResolveAuthorization(context));

        if (tag is CustomerApis or MobileApis || path.Contains("/customer/", StringComparison.OrdinalIgnoreCase))
        {
            operation.Extensions["x-mobile-compatible"] = new OpenApiBoolean(true);
            operation.Extensions["x-mobile-note"] = new OpenApiString("Stable JSON contract for customer/mobile clients; standard error envelope on failure.");
        }

        if (path.Contains("/api/v1/mobile/", StringComparison.OrdinalIgnoreCase))
        {
            AddHeader(operation, "X-App-Version", "Mobile app version used for compatibility checks.", required: false);
            AddHeader(operation, "X-Device-Id", "Client-generated device identifier for mobile/device-scoped requests.", required: false);
            AddHeader(operation, "X-Platform", "Client platform. Supported values: Android, iOS, Web.", required: false, "Android", "iOS", "Web");
        }
    }

    private static void AddHeader(OpenApiOperation operation, string name, string description, bool required, params string[] enumValues)
    {
        operation.Parameters ??= [];
        if (operation.Parameters.Any(parameter => parameter.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = name,
            In = ParameterLocation.Header,
            Required = required,
            Description = description,
            Schema = new OpenApiSchema
            {
                Type = "string",
                Enum = enumValues.Select(value => new OpenApiString(value)).Cast<IOpenApiAny>().ToList()
            }
        });
    }

    private static string ResolveAudienceTag(string path)
    {
        if (path.Contains("/webhooks/payments", StringComparison.OrdinalIgnoreCase)) return PaymentWebhooks;
        if (path.Contains("/webhooks/notifications", StringComparison.OrdinalIgnoreCase)) return NotificationWebhooks;
        if (path.Contains("/reports", StringComparison.OrdinalIgnoreCase) || path.Contains("/dashboard", StringComparison.OrdinalIgnoreCase)) return ReportsApis;
        if (path.Contains("/public/", StringComparison.OrdinalIgnoreCase)) return PublicApis;
        if (path.Contains("/customer/", StringComparison.OrdinalIgnoreCase)) return CustomerApis;
        if (path.Contains("/system/", StringComparison.OrdinalIgnoreCase) || path.Contains("/security/", StringComparison.OrdinalIgnoreCase)) return AdminApis;
        return path.Contains("/auth", StringComparison.OrdinalIgnoreCase) ? MobileApis : AdminApis;
    }

    private static string ResolveRateLimit(string path, OperationFilterContext context)
    {
        var rateLimit = context.MethodInfo.GetCustomAttributes<EnableRateLimitingAttribute>(inherit: true).FirstOrDefault()
            ?? context.MethodInfo.DeclaringType?.GetCustomAttributes<EnableRateLimitingAttribute>(inherit: true).FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(rateLimit?.PolicyName))
        {
            return rateLimit.PolicyName;
        }

        if (path.Contains("/webhooks/", StringComparison.OrdinalIgnoreCase)) return "WebhookPolicy";
        if (path.Contains("/public/", StringComparison.OrdinalIgnoreCase)) return "PublicApiPolicy";
        if (path.Contains("/customer/", StringComparison.OrdinalIgnoreCase)) return "CustomerApiPolicy";
        if (path.Contains("/upload", StringComparison.OrdinalIgnoreCase) || path.Contains("/id-proof", StringComparison.OrdinalIgnoreCase)) return "UploadPolicy";
        return path.Contains("/search", StringComparison.OrdinalIgnoreCase) ? "SearchPolicy" : "Configured per endpoint";
    }

    private static string ResolveAuthorization(OperationFilterContext context)
    {
        if (context.MethodInfo.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any() ||
            context.MethodInfo.DeclaringType?.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any() == true)
        {
            return "Anonymous";
        }

        if (context.ApiDescription.ActionDescriptor is ControllerActionDescriptor descriptor)
        {
            var policies = descriptor.MethodInfo.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
                .Concat(descriptor.ControllerTypeInfo.GetCustomAttributes<AuthorizeAttribute>(inherit: true))
                .Select(attribute => attribute.Policy ?? attribute.Roles)
                .Where(value => !string.IsNullOrWhiteSpace(value));

            var summary = string.Join("; ", policies);
            return string.IsNullOrWhiteSpace(summary) ? "Authenticated" : summary;
        }

        return "Authenticated";
    }
}
