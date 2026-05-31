using AtithiSuite.Application.DTOs.RoomSetup;

namespace AtithiSuite.Application.Services;

public static class RoomSetupValidation
{
    public static readonly string[] OccupancyStatuses = ["Vacant", "Occupied", "Reserved", "DueIn", "DueOut", "CheckedOut"];
    public static readonly string[] HousekeepingStatuses = ["Clean", "Dirty", "InCleaning", "Inspected", "Blocked"];
    public static readonly string[] MaintenanceStatuses = ["None", "UnderMaintenance", "OutOfService", "OutOfOrder"];
    public static readonly string[] OperationalStatuses = ["Active", "Inactive"];

    public static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();

    public static string NormalizeStatus(string? value) =>
        value?.Trim().Equals("Inactive", StringComparison.OrdinalIgnoreCase) == true
            ? "Inactive"
            : "Active";

    public static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal static RoomStatusValues NormalizeRoomStatuses(UpsertRoomMasterRequest request) => new(
        NormalizeRoomStatus(request.OccupancyStatus, OccupancyStatuses, "occupancyStatus"),
        NormalizeRoomStatus(request.HousekeepingStatus, HousekeepingStatuses, "housekeepingStatus"),
        NormalizeRoomStatus(request.MaintenanceStatus, MaintenanceStatuses, "maintenanceStatus"),
        NormalizeRoomStatus(request.OperationalStatus, OperationalStatuses, "operationalStatus"));

    public static string NormalizeRoomStatus(string? value, IReadOnlyCollection<string> allowed, string field)
    {
        var status = string.IsNullOrWhiteSpace(value) ? allowed.First() : value.Trim();
        var normalized = allowed.FirstOrDefault(x => x.Equals(status, StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw RoomSetupValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }

        return normalized;
    }

    public static string? NormalizeOptionalRoomStatus(string? value, IReadOnlyCollection<string> allowed, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var normalized = allowed.FirstOrDefault(x => x.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw RoomSetupValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }

        return normalized;
    }

    public static void ValidateRoomMasterScalars(UpsertRoomMasterRequest request)
    {
        ValidateRequired(request.RoomNumber, "Room number is required.");
        if (request.BuildingId <= 0)
        {
            throw RoomSetupValidationException.For("buildingId", "Building / Wing is required.");
        }

        if (request.FloorId <= 0)
        {
            throw RoomSetupValidationException.For("floorId", "Floor is required.");
        }

        if (request.RoomTypeId == Guid.Empty)
        {
            throw RoomSetupValidationException.For("roomTypeId", "Room type is required.");
        }

        if (request.MaxExtraBeds < 0)
        {
            throw RoomSetupValidationException.For("maxExtraBeds", "Max extra beds cannot be negative.");
        }

        if (request.AreaSqFt is <= 0)
        {
            throw RoomSetupValidationException.For("areaSqFt", "Area sq ft must be greater than zero.");
        }

        if (request.AreaSqMtr is <= 0)
        {
            throw RoomSetupValidationException.For("areaSqMtr", "Area sq mtr must be greater than zero.");
        }

        _ = NormalizeRoomStatuses(request);
    }

    public static void ValidateRequired(string? value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw RoomSetupValidationException.For("required", message);
        }
    }
}
