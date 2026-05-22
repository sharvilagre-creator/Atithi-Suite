namespace AtithiSuite.API.Auth;

public static class ProductionPermissions
{
    public const string BookingView = "booking.view";
    public const string BookingCreate = "booking.create";
    public const string BookingEdit = "booking.edit";
    public const string BookingCancel = "booking.cancel";
    public const string BookingNoShow = "booking.no-show";
    public const string PaymentCollect = "payment.collect";
    public const string PaymentRefund = "payment.refund";
    public const string CheckInPerform = "checkin.perform";
    public const string CheckoutPerform = "checkout.perform";
    public const string FolioPostCharge = "folio.post-charge";
    public const string FolioVoidCharge = "folio.void-charge";
    public const string HousekeepingTaskUpdate = "housekeeping.task.update";
    public const string MaintenanceRequestUpdate = "maintenance.request.update";
    public const string ReportView = "report.view";
    public const string NotificationManage = "notification.manage";
    public const string CustomerApiAccess = "customer.api.access";
    public const string AdminManage = "admin.manage";
}

public static class ProductionRatePolicies
{
    public const string Login = "LoginPolicy";
    public const string Search = "SearchPolicy";
    public const string Booking = "BookingPolicy";
    public const string PublicApi = "PublicApiPolicy";
    public const string CustomerApi = "CustomerApiPolicy";
    public const string Upload = "UploadPolicy";
    public const string Webhook = "WebhookPolicy";
}

