using System.Reflection;
using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.BookingPlanner;

public sealed class PlannerOverlayApiTests
{
    [Fact]
    public void DemandCalendarController_ExposesPlannerOverlayRoute()
    {
        var route = typeof(DemandCalendarController)
            .GetMethod(nameof(DemandCalendarController.GetPlannerOverlays))
            ?.GetCustomAttribute<HttpGetAttribute>()
            ?.Template;

        Assert.Equal("/api/v1/hotels/{hotelId:guid}/planner-overlays", route);
    }

    [Fact]
    public void DemandCalendarController_ProtectsPlannerOverlayRoute()
    {
        var method = typeof(DemandCalendarController).GetMethod(nameof(DemandCalendarController.GetPlannerOverlays))!;
        var policies = method.GetCustomAttributes<AuthorizeAttribute>().Select(attribute => attribute.Policy).ToList();

        Assert.Contains(PermissionPolicyProvider.PolicyPrefix + ProductionPermissions.PlannerOverlayView, policies);
        Assert.Contains(HotelAccessRequirement.PolicyName, policies);
    }

    [Fact]
    public void DemandCalendarController_DeclaresOpenApiResponses()
    {
        var method = typeof(DemandCalendarController).GetMethod(nameof(DemandCalendarController.GetPlannerOverlays))!;
        var responses = method.GetCustomAttributes<ProducesResponseTypeAttribute>().ToList();

        Assert.Contains(responses, response => response.StatusCode == 200 && response.Type == typeof(PlannerOverlayResponse));
        Assert.Contains(responses, response => response.StatusCode == 400 && response.Type == typeof(DemandCalendarErrorResponse));
        Assert.Contains(responses, response => response.StatusCode == 401);
        Assert.Contains(responses, response => response.StatusCode == 403);
    }

    [Fact]
    public async Task DemandCalendarController_ReturnsValidationErrors()
    {
        var controller = ControllerWith(new StubDemandCalendarService
        {
            Handler = () => throw DemandCalendarValidationException.For("fromDate", "From date is required.")
        });

        var result = await controller.GetPlannerOverlays(Guid.NewGuid(), new PlannerOverlayQuery(), CancellationToken.None);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var error = Assert.IsType<DemandCalendarErrorResponse>(badRequest.Value);

        Assert.Contains("fromDate", error.Errors.Keys);
    }

    private static DemandCalendarController ControllerWith(IDemandCalendarService service)
    {
        var controller = new DemandCalendarController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())
                    ], "Test"))
                }
            }
        };

        return controller;
    }

    private sealed class StubDemandCalendarService : IDemandCalendarService
    {
        public Func<PlannerOverlayResponse>? Handler { get; set; }

        public Task<PlannerOverlayResponse> GetPlannerOverlaysAsync(Guid hotelId, PlannerOverlayQuery query, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Handler?.Invoke() ?? new PlannerOverlayResponse
            {
                HotelId = hotelId,
                FromDate = query.FromDate ?? new DateOnly(2026, 8, 1),
                ToDate = query.ToDate ?? new DateOnly(2026, 8, 31)
            });

        public Task<IReadOnlyList<HolidayCalendarDto>> ListHolidayCalendarsAsync(HolidayCalendarListQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<HolidayCalendarDto> CreateHolidayCalendarAsync(UpsertHolidayCalendarRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateHolidayCalendarAsync(Guid holidayCalendarId, UpsertHolidayCalendarRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<HolidayCalendarItemDto>> ListHolidayCalendarItemsAsync(Guid holidayCalendarId, HolidayCalendarItemListQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<HolidayCalendarItemDto> CreateHolidayCalendarItemAsync(Guid holidayCalendarId, UpsertHolidayCalendarItemRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateHolidayCalendarItemAsync(Guid holidayCalendarItemId, UpsertHolidayCalendarItemRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteHolidayCalendarItemAsync(Guid holidayCalendarItemId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<HotelHolidayCalendarMappingDto>> ListHotelHolidayCalendarMappingsAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<HotelHolidayCalendarMappingDto> CreateHotelHolidayCalendarMappingAsync(Guid hotelId, UpsertHotelHolidayCalendarMappingRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateHotelHolidayCalendarMappingAsync(Guid hotelId, Guid mappingId, UpsertHotelHolidayCalendarMappingRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteHotelHolidayCalendarMappingAsync(Guid hotelId, Guid mappingId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<HolidayImportBatchDto> ImportHolidayCalendarItemsAsync(Guid holidayCalendarId, HolidayImportRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<SeasonDto>> ListSeasonsAsync(Guid hotelId, SeasonListQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonDto> CreateSeasonAsync(Guid hotelId, UpsertSeasonRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateSeasonAsync(Guid hotelId, Guid seasonId, UpsertSeasonRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteSeasonAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<SeasonDateRangeDto>> ListSeasonDateRangesAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonDateRangeDto> CreateSeasonDateRangeAsync(Guid hotelId, Guid seasonId, UpsertSeasonDateRangeRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateSeasonDateRangeAsync(Guid hotelId, Guid seasonDateRangeId, UpsertSeasonDateRangeRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteSeasonDateRangeAsync(Guid hotelId, Guid seasonDateRangeId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<SeasonRateRuleDto>> ListSeasonRateRulesAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonRateRuleDto> CreateSeasonRateRuleAsync(Guid hotelId, Guid seasonId, UpsertSeasonRateRuleRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, UpsertSeasonRateRuleRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonRateRuleDto?> SubmitSeasonRateRuleForApprovalAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonRateRuleDto?> ApproveSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ApplySeasonRateRuleResponse?> ApplySeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
