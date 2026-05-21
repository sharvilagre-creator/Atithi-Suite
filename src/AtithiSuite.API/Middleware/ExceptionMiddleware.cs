using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
    {
        _next   = next;
        _logger = logger;
        _env    = env;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Unauthorized access attempt");
            await WriteProblemAsync(ctx, HttpStatusCode.Forbidden, "Forbidden", ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Resource not found");
            await WriteProblemAsync(ctx, HttpStatusCode.NotFound, "Not Found", ex.Message);
        }
        catch (OperationCanceledException ex) when (ctx.RequestAborted.IsCancellationRequested)
        {
            _logger.LogDebug(ex, "Request cancelled by client: {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
            if (!ctx.Response.HasStarted)
            {
                ctx.Response.StatusCode = 499;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            var detail = _env.IsDevelopment() ? ex.ToString() : "An unexpected error occurred.";
            await WriteProblemAsync(ctx, HttpStatusCode.InternalServerError, "Server Error", detail);
        }
    }

    private static Task WriteProblemAsync(HttpContext ctx, HttpStatusCode status, string title, string detail)
    {
        ctx.Response.StatusCode  = (int)status;
        ctx.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = (int)status,
            Title  = title,
            Detail = detail
        };

        return ctx.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
