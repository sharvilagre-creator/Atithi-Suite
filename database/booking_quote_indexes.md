# Booking Quote Index Notes

The quote engine reads calendar, rate plan, promo, tax, billing, and policy data without mutating inventory. Production databases should keep these lookup paths indexed:

```sql
CREATE INDEX IX_RoomRateCalendar_Quote
ON RoomRateCalendar (HotelId, RoomTypeId, RatePlanId, RateDate)
INCLUDE (BaseRate, ExtraAdultRate, ExtraChildRate, ExtraBedRate, StopSell, Status, TaxProfileId, MinimumStayNights, MaximumStayNights);

CREATE INDEX IX_PromoCodes_Hotel_Code
ON PromoCodes (HotelId, Code)
INCLUDE (DiscountType, DiscountValue, MinimumBookingAmount, MaximumDiscountAmount, ValidFrom, ValidTo, UsageLimit, UsedCount, Status, IsDeleted);

CREATE INDEX IX_HotelBillingSettings_Hotel
ON HotelBillingSettings (HotelId)
INCLUDE (AdvancePaymentRequired, DefaultAdvancePercentage, Status);
```

Keep checkout-exclusive date predicates for rate calendars: `RateDate >= @CheckInDate AND RateDate < @CheckoutDate`.
