using System.Text.Json;

namespace AtithiSuite.API.Middleware;

public class ExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
            await WriteErrorAsync(ctx, ex);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Resource not found");
            await WriteErrorAsync(ctx, ex);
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
            await WriteErrorAsync(ctx, ex);
        }
    }

    private Task WriteErrorAsync(HttpContext ctx, Exception exception)
    {
        if (ctx.Response.HasStarted)
        {
            return Task.CompletedTask;
        }

        var descriptor = ApiErrorResponseFactory.FromException(exception, ApiErrorResponseFactory.CurrentTraceId(ctx), _env.IsDevelopment());
        object response = CustomerApiEnvelopeFactory.Applies(ctx)
            ? CustomerApiEnvelopeFactory.FromApiError(ctx, descriptor.Response, descriptor.ErrorCode)
            : descriptor.Response;

        ctx.Response.StatusCode = descriptor.StatusCode;
        ctx.Response.ContentType = "application/json";

        return ctx.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
