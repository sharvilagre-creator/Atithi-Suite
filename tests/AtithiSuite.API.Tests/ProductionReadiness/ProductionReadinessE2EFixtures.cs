namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed record ProductionReadinessE2EStep(string Name, string ExpectedState);

public sealed record ProductionReadinessE2EScenario(string Name, IReadOnlyList<ProductionReadinessE2EStep> Steps)
{
    public static ProductionReadinessE2EScenario DirectCustomerBooking() => new(
        "Direct customer booking",
        [
            new("Search availability", "Available room options returned"),
            new("Create booking", "Booking created in PendingPayment or Hold"),
            new("Pay online", "Payment captured idempotently"),
            new("Booking confirmed", "Inventory committed and booking status Confirmed"),
            new("Notification sent", "Confirmation notification queued or sent"),
            new("Admin sees booking", "Booking list includes confirmed booking"),
            new("Assign room", "Room assignment is active"),
            new("Check-in", "Booking status CheckedIn"),
            new("Post extra charge", "Guest folio charge posted"),
            new("Collect balance", "Payment status Paid"),
            new("Checkout", "Booking status CheckedOut"),
            new("Invoice generated", "Invoice issued with unique per-hotel number"),
            new("Room dirty", "Room housekeeping status Dirty"),
            new("Housekeeping cleans room", "Cleaning task completed"),
            new("Room available again", "Availability search includes room")
        ]);

    public static ProductionReadinessE2EScenario WalkInBooking() => new(
        "Walk-in booking",
        [
            new("Walk-in form", "Booking created for same-day arrival"),
            new("Assign room", "Physical room reserved"),
            new("Collect payment", "Receipt number generated"),
            new("Check-in immediately", "Booking status CheckedIn"),
            new("Post folio charge", "Folio balance updated"),
            new("Checkout", "Folio closed"),
            new("Invoice", "Invoice issued"),
            new("Housekeeping", "Room cleanup task created")
        ]);

    public static ProductionReadinessE2EScenario CancellationRefund() => new(
        "Cancellation and refund",
        [
            new("Create confirmed booking", "Inventory booked"),
            new("Collect advance", "Payment captured"),
            new("Cancel booking", "Booking status Cancelled"),
            new("Calculate cancellation charge", "Folio/payment summary updated"),
            new("Release inventory", "Room inventory released"),
            new("Refund due", "Refund queue visible to accountant"),
            new("Process refund", "Refund receipt generated"),
            new("Notification sent", "Cancellation notification queued")
        ]);

    public static ProductionReadinessE2EScenario NoShow() => new(
        "No-show",
        [
            new("Create confirmed booking", "Booking status Confirmed"),
            new("Guest does not arrive", "Operational date passes arrival"),
            new("Mark no-show", "Booking status NoShow"),
            new("Apply no-show charge", "Folio charge posted"),
            new("Release inventory", "Room inventory released"),
            new("Update payment status", "Payment summary reconciled"),
            new("Notification sent", "No-show notification queued")
        ]);

    public static ProductionReadinessE2EScenario MaintenanceBlock() => new(
        "Maintenance block",
        [
            new("Block room", "Maintenance block active"),
            new("Inventory reduced", "Blocked room count increased"),
            new("Availability search excludes room", "Unavailable room omitted"),
            new("Release block", "Maintenance block released"),
            new("Housekeeping task created", "Cleaning task pending"),
            new("Room cleaned", "Housekeeping task completed"),
            new("Room available", "Room returned to Available")
        ]);
}
