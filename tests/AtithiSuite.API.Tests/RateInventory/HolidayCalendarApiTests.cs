using System.Reflection;
using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.RateInventory;

public sealed class HolidayCalendarApiTests
{
    [Fact]
    public void HolidayCalendarEndpointsDeclarePermissionsAndHotelAccess()
    {
        AssertPermission(nameof(DemandCalendarController.ListHolidayCalendars), ProductionPermissions.HolidayCalendarView);
        AssertPermission(nameof(DemandCalendarController.CreateHolidayCalendar), ProductionPermissions.HolidayCalendarCreate);
        AssertPermission(nameof(DemandCalendarController.UpdateHolidayCalendar), ProductionPermissions.HolidayCalendarEdit);
        AssertPermission(nameof(DemandCalendarController.DeleteHolidayCalendar), ProductionPermissions.HolidayCalendarDelete);
        AssertPermission(nameof(DemandCalendarController.ImportHolidayCalendarItems), ProductionPermissions.HolidayCalendarImport);

        AssertPermission(nameof(DemandCalendarController.ListHotelHolidayCalendarMappings), ProductionPermissions.HolidayCalendarView);
        AssertPermission(nameof(DemandCalendarController.CreateHotelHolidayCalendarMapping), ProductionPermissions.HolidayCalendarEdit);
        AssertPermission(nameof(DemandCalendarController.UpdateHotelHolidayCalendarMapping), ProductionPermissions.HolidayCalendarEdit);
        AssertPermission(nameof(DemandCalendarController.DeleteHotelHolidayCalendarMapping), ProductionPermissions.HolidayCalendarDelete);

        Assert.NotNull(Method(nameof(DemandCalendarController.ListHotelHolidayCalendarMappings)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.CreateHotelHolidayCalendarMapping)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.UpdateHotelHolidayCalendarMapping)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.DeleteHotelHolidayCalendarMapping)).GetCustomAttribute<RequireHotelAccessAttribute>());
    }

    [Fact]
    public async Task CreateHolidayCalendar_ReturnsBadRequestForValidationErrors()
    {
        var controller = ControllerWith(new StubDemandCalendarService
        {
            CreateHolidayCalendarHandler = () => throw DemandCalendarValidationException.For("calendarCode", "Calendar code is required.")
        });

        var result = await controller.CreateHolidayCalendar(new UpsertHolidayCalendarRequest(), CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var error = Assert.IsType<DemandCalendarErrorResponse>(badRequest.Value);
        Assert.Contains("calendarCode", error.Errors.Keys);
    }

    [Fact]
    public async Task CreateHotelHolidayCalendarMapping_ReturnsCreatedResult()
    {
        var hotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var mappingId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var calendarId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var controller = ControllerWith(new StubDemandCalendarService
        {
            CreateMappingHandler = () => new HotelHolidayCalendarMappingDto
            {
                Id = mappingId,
                HotelId = hotelId,
                HolidayCalendarId = calendarId,
                ApplyToPlanner = true,
                Status = "Active"
            }
        });

        var result = await controller.CreateHotelHolidayCalendarMapping(hotelId, new UpsertHotelHolidayCalendarMappingRequest
        {
            HolidayCalendarId = calendarId
        }, CancellationToken.None);

        var created = Assert.IsType<CreatedResult>(result);
        Assert.Contains(mappingId.ToString(), created.Location);
    }

    private static DemandCalendarController ControllerWith(IDemandCalendarService service)
    {
        var controller = new DemandCalendarController(service);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, "44444444-4444-4444-4444-444444444444")
                ], "Test"))
            }
        };
        return controller;
    }

    private static void AssertPermission(string methodName, string permissionCode) =>
        Assert.Equal(permissionCode, PermissionCode(Method(methodName)));

    private static string PermissionCode(MethodInfo method)
    {
        var attribute = method.GetCustomAttribute<RequirePermissionAttribute>();
        Assert.NotNull(attribute);
        return attribute.Policy!.Replace(PermissionPolicyProvider.PolicyPrefix, string.Empty, StringComparison.Ordinal);
    }

    private static MethodInfo Method(string methodName) =>
        typeof(DemandCalendarController).GetMethod(methodName)
        ?? throw new InvalidOperationException($"Missing method {methodName}.");

    private sealed class StubDemandCalendarService : IDemandCalendarService
    {
        public Func<HolidayCalendarDto>? CreateHolidayCalendarHandler { get; set; }
        public Func<HotelHolidayCalendarMappingDto>? CreateMappingHandler { get; set; }

        public Task<PlannerOverlayResponse> GetPlannerOverlaysAsync(Guid hotelId, PlannerOverlayQuery query, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<HolidayCalendarDto>> ListHolidayCalendarsAsync(HolidayCalendarListQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<HolidayCalendarDto> CreateHolidayCalendarAsync(UpsertHolidayCalendarRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateHolidayCalendarHandler?.Invoke() ?? new HolidayCalendarDto());
        public Task<bool> UpdateHolidayCalendarAsync(Guid holidayCalendarId, UpsertHolidayCalendarRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<HolidayCalendarItemDto>> ListHolidayCalendarItemsAsync(Guid holidayCalendarId, HolidayCalendarItemListQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<HolidayCalendarItemDto> CreateHolidayCalendarItemAsync(Guid holidayCalendarId, UpsertHolidayCalendarItemRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateHolidayCalendarItemAsync(Guid holidayCalendarItemId, UpsertHolidayCalendarItemRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteHolidayCalendarItemAsync(Guid holidayCalendarItemId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<HotelHolidayCalendarMappingDto>> ListHotelHolidayCalendarMappingsAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<HotelHolidayCalendarMappingDto> CreateHotelHolidayCalendarMappingAsync(Guid hotelId, UpsertHotelHolidayCalendarMappingRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateMappingHandler?.Invoke() ?? new HotelHolidayCalendarMappingDto());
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
