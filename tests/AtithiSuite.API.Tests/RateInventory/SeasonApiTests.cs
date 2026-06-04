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

public sealed class SeasonApiTests
{
    [Fact]
    public void SeasonEndpointsDeclarePermissionsAndHotelAccess()
    {
        AssertPermission(nameof(DemandCalendarController.ListSeasons), ProductionPermissions.SeasonView);
        AssertPermission(nameof(DemandCalendarController.CreateSeason), ProductionPermissions.SeasonCreate);
        AssertPermission(nameof(DemandCalendarController.UpdateSeason), ProductionPermissions.SeasonEdit);
        AssertPermission(nameof(DemandCalendarController.DeleteSeason), ProductionPermissions.SeasonEdit);
        AssertPermission(nameof(DemandCalendarController.ListSeasonDateRanges), ProductionPermissions.SeasonView);
        AssertPermission(nameof(DemandCalendarController.CreateSeasonDateRange), ProductionPermissions.SeasonEdit);
        AssertPermission(nameof(DemandCalendarController.UpdateSeasonDateRange), ProductionPermissions.SeasonEdit);
        AssertPermission(nameof(DemandCalendarController.DeleteSeasonDateRange), ProductionPermissions.SeasonEdit);
        AssertPermission(nameof(DemandCalendarController.ListSeasonRateRules), ProductionPermissions.SeasonRateRuleManage);
        AssertPermission(nameof(DemandCalendarController.CreateSeasonRateRule), ProductionPermissions.SeasonRateRuleManage);
        AssertPermission(nameof(DemandCalendarController.UpdateSeasonRateRule), ProductionPermissions.SeasonRateRuleManage);
        AssertPermission(nameof(DemandCalendarController.DeleteSeasonRateRule), ProductionPermissions.SeasonRateRuleManage);
        AssertPermission(nameof(DemandCalendarController.SubmitSeasonRateRuleForApproval), ProductionPermissions.SeasonRateRuleManage);
        AssertPermission(nameof(DemandCalendarController.ApproveSeasonRateRule), ProductionPermissions.RateRuleApprove);
        AssertPermission(nameof(DemandCalendarController.ApplySeasonRateRule), ProductionPermissions.RateRuleApply);

        Assert.NotNull(Method(nameof(DemandCalendarController.ListSeasons)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.CreateSeason)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.UpdateSeason)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.DeleteSeason)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.ListSeasonDateRanges)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.CreateSeasonDateRange)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.UpdateSeasonDateRange)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.DeleteSeasonDateRange)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.ListSeasonRateRules)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.CreateSeasonRateRule)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.UpdateSeasonRateRule)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.DeleteSeasonRateRule)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.SubmitSeasonRateRuleForApproval)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.ApproveSeasonRateRule)).GetCustomAttribute<RequireHotelAccessAttribute>());
        Assert.NotNull(Method(nameof(DemandCalendarController.ApplySeasonRateRule)).GetCustomAttribute<RequireHotelAccessAttribute>());
    }

    [Fact]
    public async Task CreateSeason_ReturnsBadRequestForValidationErrors()
    {
        var controller = ControllerWith(new StubDemandCalendarService
        {
            CreateSeasonHandler = () => throw DemandCalendarValidationException.For("seasonCode", "Season code is required.")
        });

        var result = await controller.CreateSeason(Guid.NewGuid(), new UpsertSeasonRequest(), CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var error = Assert.IsType<DemandCalendarErrorResponse>(badRequest.Value);
        Assert.Contains("seasonCode", error.Errors.Keys);
    }

    [Fact]
    public async Task ApplySeasonRateRule_ReturnsAppliedRowCount()
    {
        var ruleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var controller = ControllerWith(new StubDemandCalendarService
        {
            ApplySeasonRateRuleHandler = () => new ApplySeasonRateRuleResponse
            {
                AppliedRows = 4,
                Rule = new SeasonRateRuleDto
                {
                    SeasonRateRuleId = ruleId,
                    ApprovalStatus = "Applied",
                    Status = "Active"
                }
            }
        });

        var result = await controller.ApplySeasonRateRule(Guid.NewGuid(), ruleId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ApplySeasonRateRuleResponse>(ok.Value);
        Assert.Equal(4, body.AppliedRows);
        Assert.Equal("Applied", body.Rule.ApprovalStatus);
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
        public Func<SeasonDto>? CreateSeasonHandler { get; set; }
        public Func<ApplySeasonRateRuleResponse>? ApplySeasonRateRuleHandler { get; set; }

        public Task<PlannerOverlayResponse> GetPlannerOverlaysAsync(Guid hotelId, PlannerOverlayQuery query, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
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
        public Task<SeasonDto> CreateSeasonAsync(Guid hotelId, UpsertSeasonRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateSeasonHandler?.Invoke() ?? new SeasonDto());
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
        public Task<ApplySeasonRateRuleResponse?> ApplySeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult<ApplySeasonRateRuleResponse?>(ApplySeasonRateRuleHandler?.Invoke());
    }
}
