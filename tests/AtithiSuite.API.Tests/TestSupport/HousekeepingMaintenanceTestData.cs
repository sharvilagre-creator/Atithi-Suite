using AtithiSuite.Application.DTOs.Housekeeping;

namespace AtithiSuite.API.Tests.TestSupport;

public static class HousekeepingMaintenanceTestData
{
    public static readonly Guid HotelId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid RoomId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000001101");
    public static readonly Guid RoomTypeId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000101");
    public static readonly Guid StaffUserId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    public static CreateHousekeepingTaskRequest CreateHousekeepingTask() => new()
    {
        HotelId = HotelId,
        RoomId = RoomId,
        TaskType = "ManualCleaning",
        Priority = "Normal",
        ScheduledDate = DateOnly.FromDateTime(DateTime.UtcNow),
        Remarks = "Test cleaning task",
        TaskStatus = "Pending"
    };

    public static AssignHousekeepingTaskRequest AssignTask() => new()
    {
        AssignedTo = StaffUserId,
        Remarks = "Assigned by test"
    };

    public static CreateMaintenanceRequest CreateMaintenanceRequest(bool createRoomBlock = false) => new()
    {
        HotelId = HotelId,
        RoomId = RoomId,
        IssueType = "AC",
        Priority = "High",
        Description = "AC not cooling properly",
        AssignedTo = createRoomBlock ? StaffUserId : null,
        ExpectedCompletionOnUtc = DateTime.UtcNow.AddHours(6),
        CreateRoomBlock = createRoomBlock,
        BlockType = createRoomBlock ? "OutOfOrder" : null,
        FromDate = createRoomBlock ? DateOnly.FromDateTime(DateTime.UtcNow) : null,
        ToDate = createRoomBlock ? DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1) : null
    };

    public static CreateRoomBlockRequest CreateRoomBlock() => new()
    {
        HotelId = HotelId,
        BlockType = "OutOfService",
        Reason = "Deep cleaning",
        FromDate = DateOnly.FromDateTime(DateTime.UtcNow),
        ToDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
        Description = "Test block"
    };

    public static RoomStatusBoardQuery RoomStatusBoardQuery() => new()
    {
        HousekeepingStatus = "Clean",
        MaintenanceStatus = "None",
        OperationalStatus = "Active",
        PageNumber = 1,
        PageSize = 50
    };

    public static RoomStatusHistoryQuery RoomStatusHistoryQuery() => new()
    {
        StatusCategory = "HousekeepingStatus",
        PageNumber = 1,
        PageSize = 50
    };
}
