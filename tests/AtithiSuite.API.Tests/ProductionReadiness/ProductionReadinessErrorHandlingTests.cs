using AtithiSuite.API.Middleware;
using AtithiSuite.Application.DTOs.SystemAdministration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessErrorHandlingTests
{
    [Fact]
    public void Validation_filter_returns_standard_error_envelope()
    {
        var modelState = new ModelStateDictionary();
        modelState.AddModelError("roomTypeId", "Room type is required.");

        var response = ApiErrorResponseFactory.FromModelState(modelState, "trace-validation");

        Assert.False(response.Success);
        Assert.Equal("Validation failed.", response.Message);
        Assert.Equal("trace-validation", response.TraceId);
        Assert.Contains(response.Errors, error =>
            error.Code == ProductionErrorCodes.ValidationError &&
            error.Field == "roomTypeId");
    }

    [Theory]
    [MemberData(nameof(ExceptionMappings))]
    public void Exception_mappings_use_standard_error_codes(Exception exception, int expectedStatusCode, string expectedCode)
    {
        var descriptor = ApiErrorResponseFactory.FromException(exception, "trace-exception");

        Assert.Equal(expectedStatusCode, descriptor.StatusCode);
        Assert.Equal(expectedCode, descriptor.ErrorCode);
        Assert.False(descriptor.Response.Success);
        Assert.Equal("trace-exception", descriptor.Response.TraceId);
        Assert.Contains(descriptor.Response.Errors, error => error.Code == expectedCode);
    }

    [Theory]
    [InlineData(StatusCodes.Status401Unauthorized, ProductionErrorCodes.Unauthorized, "Unauthorized.")]
    [InlineData(StatusCodes.Status403Forbidden, ProductionErrorCodes.Forbidden, "Forbidden.")]
    [InlineData(StatusCodes.Status404NotFound, ProductionErrorCodes.NotFound, "Not found.")]
    [InlineData(StatusCodes.Status409Conflict, ProductionErrorCodes.ConcurrencyConflict, "Conflict.")]
    [InlineData(StatusCodes.Status422UnprocessableEntity, ProductionErrorCodes.ValidationError, "Validation failed.")]
    [InlineData(StatusCodes.Status429TooManyRequests, ProductionErrorCodes.RateLimited, "Too many requests.")]
    public void Bare_status_codes_are_wrapped_in_standard_envelope(int statusCode, string expectedCode, string expectedMessage)
    {
        var descriptor = StatusCodeEnvelopeMiddleware.FromStatusCode(statusCode, "trace-status");

        Assert.Equal(statusCode, descriptor.StatusCode);
        Assert.Equal(expectedCode, descriptor.ErrorCode);
        Assert.Equal(expectedMessage, descriptor.Response.Message);
        Assert.Equal("trace-status", descriptor.Response.TraceId);
        Assert.Contains(descriptor.Response.Errors, error => error.Code == expectedCode);
    }

    [Fact]
    public void Customer_public_and_mobile_paths_use_customer_error_envelope()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/customer/bookings";
        context.TraceIdentifier = "trace-customer";

        var response = CustomerApiEnvelopeFactory.FromStatusCode(context, StatusCodes.Status429TooManyRequests);

        Assert.True(CustomerApiEnvelopeFactory.Applies(context));
        Assert.False(response.Success);
        Assert.Equal(ProductionErrorCodes.RateLimited, response.MessageCode);
        Assert.Equal("trace-customer", response.TraceId);
    }

    public static IEnumerable<object[]> ExceptionMappings()
    {
        yield return
        [
            new StandardValidationException("Selected room type is required.", new Dictionary<string, string[]> { ["roomTypeId"] = ["Required."] }),
            StatusCodes.Status400BadRequest,
            ProductionErrorCodes.ValidationError
        ];
        yield return [new UnauthorizedAccessException("User cannot access this hotel."), StatusCodes.Status403Forbidden, ProductionErrorCodes.Forbidden];
        yield return [new KeyNotFoundException("Booking was not found."), StatusCodes.Status404NotFound, ProductionErrorCodes.NotFound];
        yield return [new InventoryConcurrencyException("Inventory rowversion changed."), StatusCodes.Status409Conflict, ProductionErrorCodes.ConcurrencyConflict];
        yield return [new InvalidOperationException("Duplicate booking number already exists."), StatusCodes.Status409Conflict, ProductionErrorCodes.DuplicateRecord];
        yield return [new InvalidOperationException("Selected room type is no longer available."), StatusCodes.Status409Conflict, ProductionErrorCodes.RoomNotAvailable];
        yield return [new InvalidOperationException("Payment gateway failed."), StatusCodes.Status400BadRequest, ProductionErrorCodes.PaymentFailed];
        yield return [new InvalidOperationException("Booking status does not allow cancellation."), StatusCodes.Status409Conflict, ProductionErrorCodes.BookingNotCancellable];
        yield return [new InvalidOperationException("Status cannot move from CheckedOut to InHouse."), StatusCodes.Status409Conflict, ProductionErrorCodes.InvalidStatusTransition];
        yield return [new InvalidOperationException("Rate is not configured."), StatusCodes.Status400BadRequest, ProductionErrorCodes.RateNotConfigured];
        yield return [new InvalidOperationException("Inventory is not configured."), StatusCodes.Status400BadRequest, ProductionErrorCodes.InventoryNotConfigured];
        yield return [new TimeoutException("Database timeout."), StatusCodes.Status500InternalServerError, ProductionErrorCodes.UnexpectedError];
    }

    private sealed class StandardValidationException : Exception
    {
        public StandardValidationException(string message, IDictionary<string, string[]> errors) : base(message) => Errors = errors;
        public IDictionary<string, string[]> Errors { get; }
    }

    private sealed class InventoryConcurrencyException : Exception
    {
        public InventoryConcurrencyException(string message) : base(message)
        {
        }
    }
}
