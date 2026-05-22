using System.Text.Json;
using AtithiSuite.API.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AtithiSuite.API.Filters;

public class ValidationFilter : IActionFilter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var response = ApiErrorResponseFactory.FromModelState(context.ModelState, ApiErrorResponseFactory.CurrentTraceId(context.HttpContext));
            var json = JsonSerializer.Serialize(response, JsonOptions);

            context.Result = new ContentResult
            {
                Content = json,
                ContentType = "application/json",
                StatusCode = StatusCodes.Status422UnprocessableEntity
            };
        }
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
