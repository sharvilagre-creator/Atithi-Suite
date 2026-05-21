using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace AtithiSuite.API.Filters;

public sealed class LocalizationOpenApiOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Parameters ??= [];
        if (!operation.Parameters.Any(parameter => parameter.Name.Equals("Accept-Language", StringComparison.OrdinalIgnoreCase)))
        {
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "Accept-Language",
                In = ParameterLocation.Header,
                Required = false,
                Description = "Preferred response language. Supported values: en-IN, mr-IN. Defaults and falls back to en-IN.",
                Schema = new OpenApiSchema
                {
                    Type = "string",
                    Enum =
                    [
                        new Microsoft.OpenApi.Any.OpenApiString("en-IN"),
                        new Microsoft.OpenApi.Any.OpenApiString("mr-IN")
                    ]
                }
            });
        }

        AddLocalizedErrorResponse(operation, "400", "Validation or business error. Response body includes stable messageCode/error code and localized message.");
        AddLocalizedErrorResponse(operation, "500", "Unexpected error. Response body includes stable messageCode and localized message when available.");
    }

    private static void AddLocalizedErrorResponse(OpenApiOperation operation, string statusCode, string description)
    {
        if (operation.Responses.ContainsKey(statusCode))
        {
            operation.Responses[statusCode].Description = description;
            return;
        }

        operation.Responses.Add(statusCode, new OpenApiResponse { Description = description });
    }
}
