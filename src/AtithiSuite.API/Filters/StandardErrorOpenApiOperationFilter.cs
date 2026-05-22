using AtithiSuite.Application.DTOs.SystemAdministration;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace AtithiSuite.API.Filters;

public sealed class StandardErrorOpenApiOperationFilter : IOperationFilter
{
    private static readonly IReadOnlyDictionary<string, string> StandardResponses = new Dictionary<string, string>
    {
        ["400"] = "Bad request. Standard error envelope.",
        ["401"] = "Unauthorized. Standard error envelope.",
        ["403"] = "Forbidden. Standard error envelope.",
        ["404"] = "Not found. Standard error envelope.",
        ["409"] = "Conflict. Standard error envelope.",
        ["422"] = "Validation failed. Standard error envelope.",
        ["500"] = "Server error. Standard error envelope."
    };

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var schema = context.SchemaGenerator.GenerateSchema(typeof(ApiErrorResponse), context.SchemaRepository);
        foreach (var (statusCode, description) in StandardResponses)
        {
            if (operation.Responses.ContainsKey(statusCode))
            {
                continue;
            }

            operation.Responses.Add(statusCode, new OpenApiResponse
            {
                Description = description,
                Content =
                {
                    ["application/json"] = new OpenApiMediaType { Schema = schema }
                }
            });
        }
    }
}

