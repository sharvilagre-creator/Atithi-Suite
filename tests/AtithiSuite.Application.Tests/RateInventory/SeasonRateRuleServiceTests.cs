using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.RateInventory;

public sealed class SeasonRateRuleServiceTests
{
    private static readonly Guid ActorId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid HotelId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task CreateSeasonRateRuleAsync_ValidatesAdjustmentAndStayRules()
    {
        var repository = new SeasonDemandCalendarRepository();
        var seasonId = repository.AddSeason(HotelId);
        var service = new DemandCalendarService(repository);

        var invalidAdjustment = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.CreateSeasonRateRuleAsync(HotelId, seasonId, new UpsertSeasonRateRuleRequest
            {
                AdjustmentType = "Unknown",
                AdjustmentValue = 10,
                Status = "Active"
            }, ActorId));

        Assert.Contains("adjustmentType", invalidAdjustment.Errors.Keys);

        var invalidStay = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.CreateSeasonRateRuleAsync(HotelId, seasonId, new UpsertSeasonRateRuleRequest
            {
                AdjustmentType = "PercentageIncrease",
                AdjustmentValue = 30,
                MinimumStay = 5,
                MaximumStay = 2,
                Status = "Active"
            }, ActorId));

        Assert.Contains("maximumStay", invalidStay.Errors.Keys);

        var created = await service.CreateSeasonRateRuleAsync(HotelId, seasonId, new UpsertSeasonRateRuleRequest
        {
            AdjustmentType = "percentageincrease",
            AdjustmentValue = 30,
            MinimumStay = 2,
            StopSell = false,
            Status = "active"
        }, ActorId);

        Assert.Equal("PercentageIncrease", created.AdjustmentType);
        Assert.Equal("Draft", created.ApprovalStatus);
        Assert.Equal(2, created.MinimumStay);
    }

    [Fact]
    public async Task ApprovalWorkflow_DoesNotMutateRoomRatesUntilApply()
    {
        var repository = new SeasonDemandCalendarRepository();
        var seasonId = repository.AddSeason(HotelId);
        var service = new DemandCalendarService(repository);
        var created = await service.CreateSeasonRateRuleAsync(HotelId, seasonId, new UpsertSeasonRateRuleRequest
        {
            AdjustmentType = "PercentageIncrease",
            AdjustmentValue = 25,
            MinimumStay = 2,
            StopSell = false,
            Status = "Active"
        }, ActorId);

        var applyBeforeApproval = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.ApplySeasonRateRuleAsync(HotelId, created.SeasonRateRuleId, ActorId));

        Assert.Contains("approvalStatus", applyBeforeApproval.Errors.Keys);

        var pending = await service.SubmitSeasonRateRuleForApprovalAsync(HotelId, created.SeasonRateRuleId, ActorId);
        Assert.NotNull(pending);
        Assert.Equal("PendingApproval", pending.ApprovalStatus);
        Assert.Equal(0, repository.RoomRateCalendarMutationCount);

        var approved = await service.ApproveSeasonRateRuleAsync(HotelId, created.SeasonRateRuleId, ActorId);
        Assert.NotNull(approved);
        Assert.Equal("Approved", approved.ApprovalStatus);
        Assert.Equal(0, repository.RoomRateCalendarMutationCount);

        var applied = await service.ApplySeasonRateRuleAsync(HotelId, created.SeasonRateRuleId, ActorId);
        Assert.NotNull(applied);
        Assert.Equal("Applied", applied.Rule.ApprovalStatus);
        Assert.Equal(repository.ApplyAffectedRows, applied.AppliedRows);
        Assert.Equal(repository.ApplyAffectedRows, repository.RoomRateCalendarMutationCount);
    }
}
