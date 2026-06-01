namespace AtithiSuite.API.Auth;

public static class ProductionPermissions
{
    public const string BookingView = "booking.view";
    public const string BookingCreate = "booking.create";
    public const string BookingEdit = "booking.edit";
    public const string BookingModifyStay = "booking.modify-stay";
    public const string BookingModifyRoomType = "booking.modify-room-type";
    public const string BookingCancel = "booking.cancel";
    public const string BookingNoShow = "booking.no-show";
    public const string PlannerView = "planner.view";
    public const string PlannerDragMove = "planner.drag-move";
    public const string PlannerResizeBooking = "planner.resize-booking";
    public const string PlannerDirectCreateBooking = "planner.direct-create-booking";
    public const string PlannerDirectBlockRoom = "planner.direct-block-room";
    public const string PlannerDirectMaintenance = "planner.direct-maintenance";
    public const string PlannerSplitRoom = "planner.split-room";
    public const string PlannerMergeRoom = "planner.merge-room";
    public const string PlannerOverrideConflict = "planner.override-conflict";
    public const string PlannerOverlayView = "planner.overlay.view";
    public const string PlannerOverlayManage = "planner.overlay.manage";
    public const string HolidayCalendarView = "holiday-calendar.view";
    public const string HolidayCalendarCreate = "holiday-calendar.create";
    public const string HolidayCalendarEdit = "holiday-calendar.edit";
    public const string HolidayCalendarImport = "holiday-calendar.import";
    public const string HolidayCalendarDelete = "holiday-calendar.delete";
    public const string SeasonView = "season.view";
    public const string SeasonCreate = "season.create";
    public const string SeasonEdit = "season.edit";
    public const string SeasonRateRuleManage = "season.rate-rule.manage";
    public const string RateRuleApply = "rate-rule.apply";
    public const string RateRuleApprove = "rate-rule.approve";
    public const string RoomAssignmentChange = "room.assignment.change";
    public const string RoomMove = "room.move";
    public const string RoomBlockCreate = "room.block.create";
    public const string PaymentCollect = "payment.collect";
    public const string PaymentRefund = "payment.refund";
    public const string PaymentGatewaySettingsView = "payment-gateway.settings.view";
    public const string PaymentGatewaySettingsManage = "payment-gateway.settings.manage";
    public const string PaymentGatewaySessionView = "payment-gateway.session.view";
    public const string PaymentGatewaySessionReconcile = "payment-gateway.session.reconcile";
    public const string PaymentGatewayEventView = "payment-gateway.event.view";
    public const string PaymentGatewayEventRetry = "payment-gateway.event.retry";
    public const string PaymentGatewayRefundCreate = "payment-gateway.refund.create";
    public const string PaymentGatewayRefundView = "payment-gateway.refund.view";
    public const string OtaConnectionView = "ota.connection.view";
    public const string OtaConnectionManage = "ota.connection.manage";
    public const string OtaMappingView = "ota.mapping.view";
    public const string OtaMappingManage = "ota.mapping.manage";
    public const string OtaSyncView = "ota.sync.view";
    public const string OtaSyncManage = "ota.sync.manage";
    public const string OtaImportView = "ota.import.view";
    public const string OtaImportManage = "ota.import.manage";
    public const string OtaErrorView = "ota.error.view";
    public const string OtaErrorManage = "ota.error.manage";
    public const string OtaRawPayloadView = "ota.raw-payload.view";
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
    public const string CustomerOtp = "CustomerOtpPolicy";
    public const string PublicAvailability = "PublicAvailabilityPolicy";
    public const string BookingCreate = "BookingCreatePolicy";
    public const string PaymentSession = "PaymentSessionPolicy";
    public const string DocumentUpload = "DocumentUploadPolicy";
    public const string BookingLookup = "BookingLookupPolicy";
    public const string MobileApi = "MobileApiPolicy";
    public const string SuspiciousTraffic = "SuspiciousTrafficPolicy";
}
