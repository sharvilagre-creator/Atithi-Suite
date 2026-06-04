using System.Reflection;
using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.BookingPlanner;

public sealed class BookingPlannerWorkflowApiTests
{
    [Fact]
    public void Controller_ExposesControlledWorkflowRoutes()
    {
        Assert.Equal("/api/v1/booking-planner/move-preview", PostRouteFor(nameof(BookingPlannerController.MovePreview)));
        Assert.Equal("/api/v1/booking-planner/move", PostRouteFor(nameof(BookingPlannerController.Move)));
        Assert.Equal("/api/v1/booking-planner/resize-preview", PostRouteFor(nameof(BookingPlannerController.ResizePreview)));
        Assert.Equal("/api/v1/booking-planner/resize", PostRouteFor(nameof(BookingPlannerController.Resize)));
        Assert.Equal("/api/v1/bookings/{bookingId:guid}/quick-view", GetRouteFor(nameof(BookingPlannerController.QuickView)));
        Assert.Equal("/api/v1/bookings/{bookingId:guid}/modification-history", GetRouteFor(nameof(BookingPlannerController.ModificationHistory)));
        Assert.Equal("/api/v1/bookings/{bookingId:guid}/room-split-preview", PostRouteFor(nameof(BookingPlannerController.RoomSplitPreview)));
        Assert.Equal("/api/v1/bookings/{bookingId:guid}/room-split", PostRouteFor(nameof(BookingPlannerController.RoomSplit)));
        Assert.Equal("/api/v1/bookings/{bookingId:guid}/room-merge-preview", PostRouteFor(nameof(BookingPlannerController.RoomMergePreview)));
        Assert.Equal("/api/v1/bookings/{bookingId:guid}/room-merge", PostRouteFor(nameof(BookingPlannerController.RoomMerge)));
    }

    [Fact]
    public void Controller_ProtectsWorkflowRoutesWithPlannerPermissions()
    {
        var controllerAuthorize = typeof(BookingPlannerController).GetCustomAttribute<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>();
        Assert.NotNull(controllerAuthorize);
        Assert.Null(controllerAuthorize!.Roles);

        Assert.Contains(ProductionPermissions.PlannerDragMove, PermissionPoliciesFor(nameof(BookingPlannerController.MovePreview)));
        Assert.Contains(ProductionPermissions.PlannerDragMove, PermissionPoliciesFor(nameof(BookingPlannerController.Move)));
        Assert.Contains(ProductionPermissions.PlannerResizeBooking, PermissionPoliciesFor(nameof(BookingPlannerController.ResizePreview)));
        Assert.Contains(ProductionPermissions.PlannerResizeBooking, PermissionPoliciesFor(nameof(BookingPlannerController.Resize)));
        Assert.Contains(ProductionPermissions.PlannerView, PermissionPoliciesFor(nameof(BookingPlannerController.QuickView)));
        Assert.Contains(ProductionPermissions.PlannerView, PermissionPoliciesFor(nameof(BookingPlannerController.ModificationHistory)));
        Assert.Contains(ProductionPermissions.PlannerSplitRoom, PermissionPoliciesFor(nameof(BookingPlannerController.RoomSplitPreview)));
        Assert.Contains(ProductionPermissions.PlannerSplitRoom, PermissionPoliciesFor(nameof(BookingPlannerController.RoomSplit)));
        Assert.Contains(ProductionPermissions.PlannerMergeRoom, PermissionPoliciesFor(nameof(BookingPlannerController.RoomMergePreview)));
        Assert.Contains(ProductionPermissions.PlannerMergeRoom, PermissionPoliciesFor(nameof(BookingPlannerController.RoomMerge)));
    }

    [Fact]
    public void Controller_RequiresHotelScopeForAllWorkflowRoutes()
    {
        Assert.True(HasHotelAccessRequirement(nameof(BookingPlannerController.MovePreview)));
        Assert.True(HasHotelAccessRequirement(nameof(BookingPlannerController.Move)));
        Assert.True(HasHotelAccessRequirement(nameof(BookingPlannerController.ResizePreview)));
        Assert.True(HasHotelAccessRequirement(nameof(BookingPlannerController.Resize)));
        Assert.True(HasHotelAccessRequirement(nameof(BookingPlannerController.QuickView)));
        Assert.True(HasHotelAccessRequirement(nameof(BookingPlannerController.ModificationHistory)));
        Assert.True(HasHotelAccessRequirement(nameof(BookingPlannerController.RoomSplitPreview)));
        Assert.True(HasHotelAccessRequirement(nameof(BookingPlannerController.RoomSplit)));
        Assert.True(HasHotelAccessRequirement(nameof(BookingPlannerController.RoomMergePreview)));
        Assert.True(HasHotelAccessRequirement(nameof(BookingPlannerController.RoomMerge)));
    }

    [Fact]
    public void Controller_DeclaresOpenApiResponsesForWorkflowOperations()
    {
        AssertResponseMetadata(nameof(BookingPlannerController.MovePreview), typeof(BookingPlannerMovePreviewResponse), 200, 400, 401, 403);
        AssertResponseMetadata(nameof(BookingPlannerController.Move), typeof(BookingPlannerMoveResponse), 200, 400, 401, 403, 409);
        AssertResponseMetadata(nameof(BookingPlannerController.ResizePreview), typeof(BookingPlannerResizePreviewResponse), 200, 400, 401, 403);
        AssertResponseMetadata(nameof(BookingPlannerController.Resize), typeof(BookingPlannerResizeResponse), 200, 400, 401, 403, 409);
        AssertResponseMetadata(nameof(BookingPlannerController.QuickView), typeof(BookingPlannerQuickViewResponse), 200, 400, 401, 403, 404);
        AssertResponseMetadata(nameof(BookingPlannerController.ModificationHistory), typeof(IReadOnlyList<BookingPlannerModificationHistoryDto>), 200, 400, 401, 403);
        AssertResponseMetadata(nameof(BookingPlannerController.RoomSplitPreview), typeof(BookingPlannerRoomSplitPreviewResponse), 200, 400, 401, 403);
        AssertResponseMetadata(nameof(BookingPlannerController.RoomSplit), typeof(BookingPlannerRoomSplitResponse), 200, 400, 401, 403, 409);
        AssertResponseMetadata(nameof(BookingPlannerController.RoomMergePreview), typeof(BookingPlannerRoomMergePreviewResponse), 200, 400, 401, 403);
        AssertResponseMetadata(nameof(BookingPlannerController.RoomMerge), typeof(BookingPlannerRoomMergeResponse), 200, 400, 401, 403, 409);
    }

    [Fact]
    public async Task Controller_ReturnsValidationAndConflictErrorsForWorkflowEndpoints()
    {
        var validationController = ControllerWith(new StubBookingPlannerService
        {
            PreviewMoveHandler = () => throw BookingPlannerValidationException.For("bookingId", "Booking is required.")
        });

        var badRequest = Assert.IsType<BadRequestObjectResult>(await validationController.MovePreview(new BookingPlannerMovePreviewRequest(), CancellationToken.None));
        var error = Assert.IsType<BookingPlannerErrorResponse>(badRequest.Value);
        Assert.Contains("bookingId", error.Errors.Keys);

        var conflictController = ControllerWith(new StubBookingPlannerService
        {
            MoveHandler = () => throw new BookingPlannerConflictException("Room is already assigned for the selected dates.")
        });

        var conflict = Assert.IsType<ConflictObjectResult>(await conflictController.Move(new BookingPlannerMoveRequest(), CancellationToken.None));
        var conflictError = Assert.IsType<BookingPlannerErrorResponse>(conflict.Value);
        Assert.Contains("already assigned", conflictError.Message);
    }

    [Fact]
    public void PlannerBookingDto_ReturnsOperationalEventMetadata()
    {
        var properties = typeof(BookingPlannerBookingDto).GetProperties().Select(property => property.Name).ToHashSet();

        Assert.Contains(nameof(BookingPlannerBookingDto.BookingRoomLineId), properties);
        Assert.Contains(nameof(BookingPlannerBookingDto.RoomAssignmentId), properties);
        Assert.Contains(nameof(BookingPlannerBookingDto.AssignmentStatus), properties);
        Assert.Contains(nameof(BookingPlannerBookingDto.BookingRowVersion), properties);
        Assert.Contains(nameof(BookingPlannerBookingDto.CanDrag), properties);
        Assert.Contains(nameof(BookingPlannerBookingDto.CanResize), properties);
        Assert.Contains(nameof(BookingPlannerBookingDto.CanSplit), properties);
        Assert.Contains(nameof(BookingPlannerBookingDto.CanMerge), properties);

        Assert.Contains(nameof(BookingPlannerMovePreviewRequest.HotelId), typeof(BookingPlannerMovePreviewRequest).GetProperties().Select(property => property.Name));
        Assert.Contains(nameof(BookingPlannerResizePreviewRequest.HotelId), typeof(BookingPlannerResizePreviewRequest).GetProperties().Select(property => property.Name));
        Assert.Contains(nameof(BookingPlannerRoomSplitPreviewRequest.HotelId), typeof(BookingPlannerRoomSplitPreviewRequest).GetProperties().Select(property => property.Name));
        Assert.Contains(nameof(BookingPlannerRoomMergePreviewRequest.HotelId), typeof(BookingPlannerRoomMergePreviewRequest).GetProperties().Select(property => property.Name));
        Assert.Contains(nameof(BookingPlannerModificationHistoryDto.OldValueJson), typeof(BookingPlannerModificationHistoryDto).GetProperties().Select(property => property.Name));
        Assert.Contains(nameof(BookingPlannerModificationHistoryDto.ModifiedByName), typeof(BookingPlannerModificationHistoryDto).GetProperties().Select(property => property.Name));
    }

    [Fact]
    public void PermissionConstants_CoverPlannerWorkflowActions()
    {
        Assert.Equal("planner.drag-move", ProductionPermissions.PlannerDragMove);
        Assert.Equal("planner.resize-booking", ProductionPermissions.PlannerResizeBooking);
        Assert.Equal("planner.direct-create-booking", ProductionPermissions.PlannerDirectCreateBooking);
        Assert.Equal("planner.direct-block-room", ProductionPermissions.PlannerDirectBlockRoom);
        Assert.Equal("planner.direct-maintenance", ProductionPermissions.PlannerDirectMaintenance);
        Assert.Equal("planner.split-room", ProductionPermissions.PlannerSplitRoom);
        Assert.Equal("planner.merge-room", ProductionPermissions.PlannerMergeRoom);
        Assert.Equal("planner.override-conflict", ProductionPermissions.PlannerOverrideConflict);
        Assert.Equal("booking.modify-stay", ProductionPermissions.BookingModifyStay);
        Assert.Equal("room.assignment.change", ProductionPermissions.RoomAssignmentChange);
        Assert.Equal("room.move", ProductionPermissions.RoomMove);
        Assert.Equal("room.block.create", ProductionPermissions.RoomBlockCreate);
    }

    [Fact]
    public void IdentityAccessSeed_ExposesPlannerPermissionsInPermissionCatalog()
    {
        var sql = File.ReadAllText(FindSourceFile(
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "IdentityAccess",
            "identity-access-module.sql"));

        Assert.Contains("('planner.view','View planner','Planner'", sql);
        Assert.Contains("('planner.drag-move','Drag move booking','Planner'", sql);
        Assert.Contains("('planner.resize-booking','Resize booking','Planner'", sql);
        Assert.Contains("('planner.direct-create-booking','Create booking from planner','Planner'", sql);
        Assert.Contains("('planner.direct-block-room','Block room from planner','Planner'", sql);
        Assert.Contains("('planner.direct-maintenance','Create maintenance from planner','Planner'", sql);
        Assert.Contains("('planner.split-room','Split room stay','Planner'", sql);
        Assert.Contains("('planner.merge-room','Merge room segments','Planner'", sql);
        Assert.Contains("('planner.override-conflict','Override planner conflict','Planner'", sql);
        Assert.Contains("('booking.modify-room-type','Modify room type','Booking'", sql);
        Assert.Contains("('room.assignment.change','Change room assignment'", sql);
        Assert.Contains("('room.move','Move checked-in room'", sql);
        Assert.Contains("('FRONT_DESK','planner.drag-move')", sql);
        Assert.Contains("('GENERAL_MANAGER','planner.resize-booking')", sql);
        Assert.Contains("('GENERAL_MANAGER','planner.split-room')", sql);
        Assert.Contains("('GENERAL_MANAGER','planner.merge-room')", sql);
        Assert.Contains("('MAINTENANCE_SUPERVISOR','planner.direct-maintenance')", sql);
    }

    [Fact]
    public void SqlArtifacts_DefineReadMetadataAndTransactionalWorkflowProcedures()
    {
        var readSql = File.ReadAllText(FindSourceFile(
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "BookingPlanner",
            "booking-planner-stored-procedures.sql"));
        var mutationSql = File.ReadAllText(FindSourceFile(
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "BookingPlanner",
            "advanced-booking-planner-mutations.sql"));

        Assert.Contains("RoomAssignmentId", readSql);
        Assert.Contains("BookingRowVersion", readSql);
        Assert.Contains("CanDrag", readSql);
        Assert.Contains("CanResize", readSql);
        Assert.Contains("CanSplit", readSql);
        Assert.Contains("CanMerge", readSql);

        Assert.Contains("CREATE TABLE dbo.BookingPlannerActionLogs", mutationSql);
        Assert.Contains("ParentAssignmentId", mutationSql);
        Assert.Contains("SplitGroupId", mutationSql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_MovePreview", mutationSql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_Move", mutationSql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_ResizePreview", mutationSql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_Resize", mutationSql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_QuickView", mutationSql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_ModificationHistory", mutationSql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomSplitPreview", mutationSql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomMerge", mutationSql);
        Assert.Contains("BEGIN TRANSACTION", mutationSql);
        Assert.Contains("ROLLBACK TRANSACTION", mutationSql);
    }

    private static string? PostRouteFor(string methodName) =>
        typeof(BookingPlannerController)
            .GetMethod(methodName)
            ?.GetCustomAttribute<HttpPostAttribute>()
            ?.Template;

    private static string? GetRouteFor(string methodName) =>
        typeof(BookingPlannerController)
            .GetMethod(methodName)
            ?.GetCustomAttribute<HttpGetAttribute>()
            ?.Template;

    private static IReadOnlyList<string> PermissionPoliciesFor(string methodName) =>
        typeof(BookingPlannerController)
            .GetMethod(methodName)
            ?.GetCustomAttributes<RequirePermissionAttribute>()
            .Select(attribute => attribute.Policy?.Replace(PermissionPolicyProvider.PolicyPrefix, string.Empty, StringComparison.OrdinalIgnoreCase) ?? string.Empty)
            .ToList() ?? [];

    private static bool HasHotelAccessRequirement(string methodName) =>
        typeof(BookingPlannerController)
            .GetMethod(methodName)
            ?.GetCustomAttributes<RequireHotelAccessAttribute>()
            .Any() == true;

    private static void AssertResponseMetadata(string methodName, Type successType, params int[] statuses)
    {
        var attributes = typeof(BookingPlannerController)
            .GetMethod(methodName)
            ?.GetCustomAttributes<ProducesResponseTypeAttribute>()
            .ToList() ?? [];

        foreach (var status in statuses)
        {
            Assert.Contains(attributes, attribute => attribute.StatusCode == status);
        }

        Assert.Contains(attributes, attribute => attribute.StatusCode == StatusCodes.Status200OK && attribute.Type == successType);
        Assert.Contains(attributes, attribute => attribute.StatusCode == StatusCodes.Status400BadRequest && attribute.Type == typeof(BookingPlannerErrorResponse));
    }

    private static BookingPlannerController ControllerWith(IBookingPlannerService service) => new(service)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, "55555555-5555-5555-5555-555555555555")],
                    "test"))
            }
        }
    };

    private static string FindSourceFile(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine([directory.FullName, .. parts]);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not locate {Path.Combine(parts)} from the test output directory.");
    }

    private sealed class StubBookingPlannerService : IBookingPlannerService
    {
        public Func<BookingPlannerMovePreviewResponse>? PreviewMoveHandler { get; init; }
        public Func<BookingPlannerMoveResponse>? MoveHandler { get; init; }

        public Task<BookingPlannerResponse> GetPlannerAsync(Guid hotelId, BookingPlannerQuery query, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerDaySummaryResponse> GetDaySummaryAsync(Guid hotelId, BookingPlannerDaySummaryQuery query, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerMonthSummaryResponse> GetMonthSummaryAsync(Guid hotelId, BookingPlannerMonthSummaryQuery query, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerMovePreviewResponse> PreviewMoveAsync(BookingPlannerMovePreviewRequest request, Guid actorId, CancellationToken cancellationToken = default) => Task.FromResult(PreviewMoveHandler?.Invoke() ?? new BookingPlannerMovePreviewResponse());
        public Task<BookingPlannerMoveResponse> MoveAsync(BookingPlannerMoveRequest request, Guid actorId, CancellationToken cancellationToken = default) => Task.FromResult(MoveHandler?.Invoke() ?? new BookingPlannerMoveResponse());
        public Task<BookingPlannerResizePreviewResponse> PreviewResizeAsync(BookingPlannerResizePreviewRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerResizeResponse> ResizeAsync(BookingPlannerResizeRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerQuickViewResponse?> GetQuickViewAsync(Guid bookingId, Guid? hotelId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BookingPlannerModificationHistoryDto>> GetModificationHistoryAsync(Guid bookingId, Guid? hotelId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerRoomSplitPreviewResponse> PreviewSplitAsync(Guid bookingId, BookingPlannerRoomSplitPreviewRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerRoomSplitResponse> SplitAsync(Guid bookingId, BookingPlannerRoomSplitRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerRoomMergePreviewResponse> PreviewMergeAsync(Guid bookingId, BookingPlannerRoomMergePreviewRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerRoomMergeResponse> MergeAsync(Guid bookingId, BookingPlannerRoomMergeRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
