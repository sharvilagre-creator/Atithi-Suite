using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Application.Services;

namespace AtithiSuite.Application.Validators.Housekeeping;

public static class LinenLaundryValidators
{
    private static readonly HashSet<string> ActiveStatuses = new(["Active", "Inactive"], StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> LocationTypes = new(LinenValues.LocationTypes, StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> ConditionStatuses = new(LinenValues.ConditionStatuses, StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> DocumentTypes = new(["dirty-collections", "laundry-outwards", "laundry-inwards", "issues", "damage-loss"], StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> IssueToTypes = new(["Room", "FloorPantry", "HousekeepingCart", "Department"], StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> DamageRecordTypes = new(["Damage", "Lost", "Discard", "UnderRepair", "WriteOff", "VendorRecovery"], StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> ResponsibleParties = new(["Guest", "Staff", "LaundryVendor", "Unknown", "HotelOperationalLoss"], StringComparer.OrdinalIgnoreCase);

    public static void ValidateHotel(Guid hotelId, Dictionary<string, string[]> errors)
    {
        if (hotelId == Guid.Empty)
        {
            errors["hotelId"] = ["Hotel is required."];
        }
    }

    public static void ValidateActor(Guid actorId, Dictionary<string, string[]> errors)
    {
        if (actorId == Guid.Empty)
        {
            errors["actorId"] = ["Authenticated user is required."];
        }
    }

    public static void ValidateCategory(SaveLinenCategoryRequest request, Dictionary<string, string[]> errors)
    {
        Required("categoryCode", request.CategoryCode, errors);
        Required("categoryName", request.CategoryName, errors);
        Allowed("status", request.Status, ActiveStatuses, errors);
    }

    public static void ValidateItem(SaveLinenItemRequest request, Dictionary<string, string[]> errors)
    {
        if (request.LinenItemCategoryId == Guid.Empty) errors["linenItemCategoryId"] = ["Category is required."];
        Required("itemCode", request.ItemCode, errors);
        Required("itemName", request.ItemName, errors);
        Required("unitOfMeasure", request.UnitOfMeasure, errors);
        if (request.StandardIssueQty < 0) errors["standardIssueQty"] = ["Standard issue quantity cannot be negative."];
        if (request.ReplacementCost < 0) errors["replacementCost"] = ["Replacement cost cannot be negative."];
        if (request.ExpectedLifeCycles < 0) errors["expectedLifeCycles"] = ["Expected life cycles cannot be negative."];
        Allowed("status", request.Status, ActiveStatuses, errors);
    }

    public static void ValidateLocation(SaveLinenLocationRequest request, Dictionary<string, string[]> errors)
    {
        Required("locationCode", request.LocationCode, errors);
        Required("locationName", request.LocationName, errors);
        Allowed("locationType", request.LocationType, LocationTypes, errors);
        Allowed("status", request.Status, ActiveStatuses, errors);
        if (request.LocationType.Equals("Room", StringComparison.OrdinalIgnoreCase) && request.RoomId is null)
        {
            errors["roomId"] = ["Room locations require a room."];
        }
    }

    public static void ValidateParLevel(SaveLinenParLevelRequest request, Dictionary<string, string[]> errors)
    {
        if (request.LinenLocationId == Guid.Empty) errors["linenLocationId"] = ["Location is required."];
        if (request.LinenItemId == Guid.Empty) errors["linenItemId"] = ["Item is required."];
        if (request.MinimumStockQty < 0) errors["minimumStockQty"] = ["Minimum stock cannot be negative."];
        if (request.MaximumStockQty.HasValue && request.MaximumStockQty < request.MinimumStockQty)
        {
            errors["maximumStockQty"] = ["Maximum stock must be greater than or equal to minimum stock."];
        }
        if (request.ReorderQty < 0) errors["reorderQty"] = ["Reorder quantity cannot be negative."];
        Allowed("status", request.Status, ActiveStatuses, errors);
    }

    public static void ValidateDocumentType(string documentType, Dictionary<string, string[]> errors)
    {
        if (!DocumentTypes.Contains(documentType))
        {
            errors["documentType"] = ["Unsupported linen document type."];
        }
    }

    public static void ValidateDocument(string documentType, SaveLinenDocumentRequest request, Dictionary<string, string[]> errors)
    {
        ValidateDocumentType(documentType, errors);
        if (request.Lines.Count == 0)
        {
            errors["lines"] = ["At least one linen line is required."];
        }

        for (var i = 0; i < request.Lines.Count; i++)
        {
            var line = request.Lines.ElementAt(i);
            if (line.LinenItemId == Guid.Empty) errors[$"lines[{i}].linenItemId"] = ["Item is required."];
            if (line.Quantity < 0 || line.DirtyQuantity < 0 || line.SentQuantity < 0 || line.ReceivedCleanQuantity < 0 || line.DamagedQuantity < 0 || line.LostQuantity < 0 || line.RejectedQuantity < 0)
            {
                errors[$"lines[{i}].quantity"] = ["Quantities cannot be negative."];
            }
            if (line.ReplacementCost < 0 || line.RecoveryAmount < 0)
            {
                errors[$"lines[{i}].amount"] = ["Replacement and recovery amounts cannot be negative."];
            }
        }

        switch (documentType)
        {
            case "dirty-collections":
                if (request.RoomId is null && request.SourceLocationId is null) errors["source"] = ["Room or source location is required."];
                if (request.DirtyDestinationLocationId is null) errors["dirtyDestinationLocationId"] = ["Dirty destination is required."];
                RequirePositiveLineQuantity(request, line => line.Quantity, "quantity", errors);
                break;
            case "laundry-outwards":
                if (request.LaundryProviderId is null) errors["laundryProviderId"] = ["Laundry provider is required."];
                if (request.FromLocationId is null) errors["fromLocationId"] = ["Dirty source location is required."];
                if (request.ToLocationId is null && request.CleanDestinationLocationId is null) errors["toLocationId"] = ["Laundry destination is required."];
                if (request.ExpectedReturnDate.HasValue && request.DocumentDateTimeUtc.HasValue && request.ExpectedReturnDate < DateOnly.FromDateTime(request.DocumentDateTimeUtc.Value))
                {
                    errors["expectedReturnDate"] = ["Expected return cannot be before sent date."];
                }
                RequirePositiveLineQuantity(request, line => line.SentQuantity ?? line.Quantity, "sentQuantity", errors);
                break;
            case "laundry-inwards":
                if (request.LaundryOutwardId is null) errors["laundryOutwardId"] = ["Laundry outward is required."];
                if (request.CleanDestinationLocationId is null) errors["cleanDestinationLocationId"] = ["Clean destination is required."];
                if (request.CleaningChargeAmount < 0) errors["cleaningChargeAmount"] = ["Cleaning charge cannot be negative."];
                for (var i = 0; i < request.Lines.Count; i++)
                {
                    var line = request.Lines.ElementAt(i);
                    if (line.SourceLineId is null) errors[$"lines[{i}].sourceLineId"] = ["Laundry outward line is required."];
                    var total = line.ReceivedCleanQuantity + line.DamagedQuantity + line.LostQuantity + line.RejectedQuantity;
                    if (total <= 0) errors[$"lines[{i}].receivedQuantity"] = ["At least one received, damaged, lost, or rejected quantity is required."];
                    if ((line.DamagedQuantity > 0 || line.LostQuantity > 0 || line.RejectedQuantity > 0) && string.IsNullOrWhiteSpace(line.Reason))
                    {
                        errors[$"lines[{i}].reason"] = ["Reason is required for damaged, lost, or rejected quantities."];
                    }
                }
                break;
            case "issues":
                if (request.FromLocationId is null) errors["fromLocationId"] = ["Clean source location is required."];
                if (request.ToLocationId is null) errors["toLocationId"] = ["Target location is required."];
                Allowed("issueToType", request.IssueToType, IssueToTypes, errors);
                RequirePositiveLineQuantity(request, line => line.Quantity, "quantity", errors);
                break;
            case "damage-loss":
                if (request.SourceLocationId is null) errors["sourceLocationId"] = ["Source location is required."];
                Allowed("recordType", request.RecordType, DamageRecordTypes, errors);
                Allowed("responsibleParty", request.ResponsibleParty, ResponsibleParties, errors);
                for (var i = 0; i < request.Lines.Count; i++)
                {
                    var line = request.Lines.ElementAt(i);
                    if (line.Quantity <= 0) errors[$"lines[{i}].quantity"] = ["Quantity must be greater than zero."];
                    if (string.IsNullOrWhiteSpace(line.Reason)) errors[$"lines[{i}].reason"] = ["Reason is required."];
                }
                break;
        }
    }

    public static void ThrowIfInvalid(string message, Dictionary<string, string[]> errors)
    {
        if (errors.Count > 0)
        {
            throw new HousekeepingValidationException(message, errors);
        }
    }

    private static void Required(string key, string? value, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[key] = [$"{key} is required."];
        }
    }

    private static void Allowed(string key, string? value, HashSet<string> allowed, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value) || !allowed.Contains(value))
        {
            errors[key] = [$"{key} is invalid."];
        }
    }

    private static void RequirePositiveLineQuantity(SaveLinenDocumentRequest request, Func<SaveLinenDocumentLineRequest, decimal> selector, string field, Dictionary<string, string[]> errors)
    {
        for (var i = 0; i < request.Lines.Count; i++)
        {
            if (selector(request.Lines.ElementAt(i)) <= 0)
            {
                errors[$"lines[{i}].{field}"] = [$"{field} must be greater than zero."];
            }
        }
    }
}
