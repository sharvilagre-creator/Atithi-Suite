SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.MealPlans', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.MealPlans', N'DisplayOrder') IS NOT NULL
        UPDATE dbo.MealPlans SET DisplayOrder = 0 WHERE DisplayOrder IS NULL;

    IF COL_LENGTH(N'dbo.MealPlans', N'Status') IS NOT NULL
        UPDATE dbo.MealPlans SET Status = N'Active' WHERE Status IS NULL;

    IF COL_LENGTH(N'dbo.MealPlans', N'CreatedOnUtc') IS NOT NULL
        UPDATE dbo.MealPlans SET CreatedOnUtc = SYSUTCDATETIME() WHERE CreatedOnUtc IS NULL;

    IF COL_LENGTH(N'dbo.MealPlans', N'IsDeleted') IS NOT NULL
        UPDATE dbo.MealPlans SET IsDeleted = 0 WHERE IsDeleted IS NULL;
END;

IF OBJECT_ID(N'dbo.TaxProfiles', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.TaxProfiles', N'TaxPercentage') IS NOT NULL
        UPDATE dbo.TaxProfiles SET TaxPercentage = 0 WHERE TaxPercentage IS NULL;

    IF COL_LENGTH(N'dbo.TaxProfiles', N'TaxType') IS NOT NULL
        UPDATE dbo.TaxProfiles SET TaxType = N'GST' WHERE TaxType IS NULL;

    IF COL_LENGTH(N'dbo.TaxProfiles', N'EffectiveFrom') IS NOT NULL
        UPDATE dbo.TaxProfiles SET EffectiveFrom = CONVERT(DATE, SYSUTCDATETIME()) WHERE EffectiveFrom IS NULL;

    IF COL_LENGTH(N'dbo.TaxProfiles', N'ApplicableOn') IS NOT NULL
        UPDATE dbo.TaxProfiles SET ApplicableOn = N'RoomAmount' WHERE ApplicableOn IS NULL;

    IF COL_LENGTH(N'dbo.TaxProfiles', N'DisplayOrder') IS NOT NULL
        UPDATE dbo.TaxProfiles SET DisplayOrder = 0 WHERE DisplayOrder IS NULL;

    IF COL_LENGTH(N'dbo.TaxProfiles', N'Status') IS NOT NULL
        UPDATE dbo.TaxProfiles SET Status = N'Active' WHERE Status IS NULL;
END;

IF OBJECT_ID(N'dbo.CancellationPolicies', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.CancellationPolicies', N'PolicyType') IS NOT NULL
        UPDATE dbo.CancellationPolicies SET PolicyType = N'Both' WHERE PolicyType IS NULL;

    IF COL_LENGTH(N'dbo.CancellationPolicies', N'FreeCancellationBeforeHours') IS NOT NULL
        UPDATE dbo.CancellationPolicies SET FreeCancellationBeforeHours = 0 WHERE FreeCancellationBeforeHours IS NULL;

    IF COL_LENGTH(N'dbo.CancellationPolicies', N'CancellationChargeType') IS NOT NULL
        UPDATE dbo.CancellationPolicies SET CancellationChargeType = N'None' WHERE CancellationChargeType IS NULL;

    IF COL_LENGTH(N'dbo.CancellationPolicies', N'CancellationChargeValue') IS NOT NULL
        UPDATE dbo.CancellationPolicies SET CancellationChargeValue = 0 WHERE CancellationChargeValue IS NULL;

    IF COL_LENGTH(N'dbo.CancellationPolicies', N'NoShowChargeType') IS NOT NULL
        UPDATE dbo.CancellationPolicies SET NoShowChargeType = N'None' WHERE NoShowChargeType IS NULL;

    IF COL_LENGTH(N'dbo.CancellationPolicies', N'NoShowChargeValue') IS NOT NULL
        UPDATE dbo.CancellationPolicies SET NoShowChargeValue = 0 WHERE NoShowChargeValue IS NULL;

    IF COL_LENGTH(N'dbo.CancellationPolicies', N'RefundAllowed') IS NOT NULL
        UPDATE dbo.CancellationPolicies SET RefundAllowed = 1 WHERE RefundAllowed IS NULL;

    IF COL_LENGTH(N'dbo.CancellationPolicies', N'DisplayOrder') IS NOT NULL
        UPDATE dbo.CancellationPolicies SET DisplayOrder = 0 WHERE DisplayOrder IS NULL;

    IF COL_LENGTH(N'dbo.CancellationPolicies', N'Status') IS NOT NULL
        UPDATE dbo.CancellationPolicies SET Status = N'Active' WHERE Status IS NULL;
END;

IF OBJECT_ID(N'dbo.RatePlans', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.RatePlans', N'IsRefundable') IS NOT NULL
        UPDATE dbo.RatePlans SET IsRefundable = 1 WHERE IsRefundable IS NULL;

    IF COL_LENGTH(N'dbo.RatePlans', N'PayAtHotelAllowed') IS NOT NULL
        UPDATE dbo.RatePlans SET PayAtHotelAllowed = 1 WHERE PayAtHotelAllowed IS NULL;

    IF COL_LENGTH(N'dbo.RatePlans', N'OnlinePaymentRequired') IS NOT NULL
        UPDATE dbo.RatePlans SET OnlinePaymentRequired = 0 WHERE OnlinePaymentRequired IS NULL;

    IF COL_LENGTH(N'dbo.RatePlans', N'DisplayOrder') IS NOT NULL
        UPDATE dbo.RatePlans SET DisplayOrder = 0 WHERE DisplayOrder IS NULL;

    IF COL_LENGTH(N'dbo.RatePlans', N'Status') IS NOT NULL
        UPDATE dbo.RatePlans SET Status = N'Active' WHERE Status IS NULL;

    IF COL_LENGTH(N'dbo.RatePlans', N'CreatedOnUtc') IS NOT NULL
        UPDATE dbo.RatePlans SET CreatedOnUtc = SYSUTCDATETIME() WHERE CreatedOnUtc IS NULL;

    IF COL_LENGTH(N'dbo.RatePlans', N'IsDeleted') IS NOT NULL
        UPDATE dbo.RatePlans SET IsDeleted = 0 WHERE IsDeleted IS NULL;
END;

IF OBJECT_ID(N'dbo.RoomRateCalendars', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.RoomRateCalendars', N'BaseRate') IS NOT NULL
        UPDATE dbo.RoomRateCalendars SET BaseRate = 0 WHERE BaseRate IS NULL;

    IF COL_LENGTH(N'dbo.RoomRateCalendars', N'ExtraAdultRate') IS NOT NULL
        UPDATE dbo.RoomRateCalendars SET ExtraAdultRate = 0 WHERE ExtraAdultRate IS NULL;

    IF COL_LENGTH(N'dbo.RoomRateCalendars', N'ExtraChildRate') IS NOT NULL
        UPDATE dbo.RoomRateCalendars SET ExtraChildRate = 0 WHERE ExtraChildRate IS NULL;

    IF COL_LENGTH(N'dbo.RoomRateCalendars', N'ExtraBedRate') IS NOT NULL
        UPDATE dbo.RoomRateCalendars SET ExtraBedRate = 0 WHERE ExtraBedRate IS NULL;

    IF COL_LENGTH(N'dbo.RoomRateCalendars', N'StopSell') IS NOT NULL
        UPDATE dbo.RoomRateCalendars SET StopSell = 0 WHERE StopSell IS NULL;

    IF COL_LENGTH(N'dbo.RoomRateCalendars', N'Status') IS NOT NULL
        UPDATE dbo.RoomRateCalendars SET Status = N'Active' WHERE Status IS NULL;

    IF COL_LENGTH(N'dbo.RoomRateCalendars', N'CreatedOnUtc') IS NOT NULL
        UPDATE dbo.RoomRateCalendars SET CreatedOnUtc = SYSUTCDATETIME() WHERE CreatedOnUtc IS NULL;
END;

IF OBJECT_ID(N'dbo.RoomInventories', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.RoomInventories', N'TotalRooms') IS NOT NULL
        UPDATE dbo.RoomInventories SET TotalRooms = 0 WHERE TotalRooms IS NULL;

    IF COL_LENGTH(N'dbo.RoomInventories', N'BookedRooms') IS NOT NULL
        UPDATE dbo.RoomInventories SET BookedRooms = 0 WHERE BookedRooms IS NULL;

    IF COL_LENGTH(N'dbo.RoomInventories', N'BlockedRooms') IS NOT NULL
        UPDATE dbo.RoomInventories SET BlockedRooms = 0 WHERE BlockedRooms IS NULL;

    IF COL_LENGTH(N'dbo.RoomInventories', N'StopSell') IS NOT NULL
        UPDATE dbo.RoomInventories SET StopSell = 0 WHERE StopSell IS NULL;

    IF COL_LENGTH(N'dbo.RoomInventories', N'Status') IS NOT NULL
        UPDATE dbo.RoomInventories SET Status = N'Active' WHERE Status IS NULL;

    IF COL_LENGTH(N'dbo.RoomInventories', N'CreatedOnUtc') IS NOT NULL
        UPDATE dbo.RoomInventories SET CreatedOnUtc = SYSUTCDATETIME() WHERE CreatedOnUtc IS NULL;
END;
