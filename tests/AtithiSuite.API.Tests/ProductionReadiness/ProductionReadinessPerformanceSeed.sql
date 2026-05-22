/* Production readiness performance smoke seed.
   This script is intentionally parameterized as a harness: run against an isolated QA/UAT database,
   then replace the lightweight SELECT stubs with environment-approved bulk insert procedures. */

DECLARE @TargetHotels INT = 10;
DECLARE @TargetRooms INT = 1000;
DECLARE @TargetBookings INT = 100000;
DECLARE @TargetPayments INT = 200000;
DECLARE @TargetInvoices INT = 100000;
DECLARE @TargetFolioCharges INT = 500000;
DECLARE @TargetNotifications INT = 1000000;

SELECT @TargetHotels AS TargetHotels,
       @TargetRooms AS TargetRooms,
       @TargetBookings AS TargetBookings,
       @TargetPayments AS TargetPayments,
       @TargetInvoices AS TargetInvoices,
       @TargetFolioCharges AS TargetFolioCharges,
       @TargetNotifications AS TargetNotifications;

/* Required p95 smoke surfaces:
   Booking List, Booking Planner / Calendar, Reports, Dashboard, Availability Search,
   Customer Search, Guest Search, Payment History, Invoice List, Notification Logs. */

/* Required supporting indexes:
   IX_Bookings_Hotel_CheckInDate
   IX_Bookings_Hotel_CheckoutDate
   IX_Bookings_Hotel_BookingStatus
   IX_RoomInventories_Hotel_RoomType_Date
   IX_BookingPayments_Hotel_PaidOnUtc
   IX_Invoices_Hotel_InvoiceDateUtc
   IX_FolioCharges_Hotel_ChargeDateUtc
   IX_NotificationQueue_Status_ScheduledOnUtc
 */
