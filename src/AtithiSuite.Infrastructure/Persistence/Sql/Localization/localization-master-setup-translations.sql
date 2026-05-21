IF OBJECT_ID(N'dbo.EntityTranslations', N'U') IS NULL
    THROW 51000, 'dbo.EntityTranslations must exist before seeding master setup translations.', 1;
GO

IF OBJECT_ID(N'dbo.MealPlanTranslations', N'U') IS NOT NULL
BEGIN
    MERGE dbo.MealPlanTranslations AS target
    USING
    (
        SELECT
            mp.Id AS MealPlanId,
            N'mr-IN' AS LanguageCode,
            CASE mp.MealPlanCode
                WHEN N'EP' THEN N'युरोपियन प्लॅन'
                WHEN N'CP' THEN N'कॉन्टिनेंटल प्लॅन'
                WHEN N'MAP' THEN N'मॉडिफाइड अमेरिकन प्लॅन'
            END AS MealPlanName,
            CASE mp.MealPlanCode
                WHEN N'EP' THEN N'फक्त खोली'
                WHEN N'CP' THEN N'नाश्त्यासह खोली'
                WHEN N'MAP' THEN N'नाश्ता आणि एका मुख्य जेवणासह खोली'
            END AS Description
        FROM dbo.MealPlans mp
        WHERE ISNULL(mp.IsDeleted, 0) = 0
          AND mp.MealPlanCode IN (N'EP', N'CP', N'MAP')
    ) AS source
    ON target.MealPlanId = source.MealPlanId
       AND target.LanguageCode = source.LanguageCode
    WHEN MATCHED THEN UPDATE SET
        MealPlanName = source.MealPlanName,
        Description = source.Description,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (MealPlanId, LanguageCode, MealPlanName, Description)
        VALUES (source.MealPlanId, source.LanguageCode, source.MealPlanName, source.Description);
END;
GO

IF OBJECT_ID(N'dbo.CancellationPolicyTranslations', N'U') IS NOT NULL
BEGIN
    MERGE dbo.CancellationPolicyTranslations AS target
    USING
    (
        SELECT
            cp.Id AS PolicyId,
            N'mr-IN' AS LanguageCode,
            CASE cp.PolicyCode
                WHEN N'STD_24H' THEN N'२४ तास रद्दीकरण धोरण'
                WHEN N'FLEX_6H' THEN N'६ तास लवचिक रद्दीकरण'
                WHEN N'NON_REF' THEN N'परतावा न होणारे'
            END AS PolicyName,
            CASE cp.PolicyCode
                WHEN N'STD_24H' THEN N'चेक-इनपूर्वी २४ तासांपर्यंत मोफत रद्दीकरण.'
                WHEN N'FLEX_6H' THEN N'चेक-इनपूर्वी ६ तासांपर्यंत मोफत रद्दीकरण.'
                WHEN N'NON_REF' THEN N'बुकिंगची रक्कम परतावा योग्य नाही.'
            END AS Description,
            NULL AS TermsText
        FROM dbo.CancellationPolicies cp
        WHERE cp.PolicyCode IN (N'STD_24H', N'FLEX_6H', N'NON_REF')
    ) AS source
    ON target.PolicyId = source.PolicyId
       AND target.LanguageCode = source.LanguageCode
    WHEN MATCHED THEN UPDATE SET
        PolicyName = source.PolicyName,
        Description = source.Description,
        TermsText = source.TermsText,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (PolicyId, LanguageCode, PolicyName, Description, TermsText)
        VALUES (source.PolicyId, source.LanguageCode, source.PolicyName, source.Description, source.TermsText);
END;
GO

IF OBJECT_ID(N'dbo.RatePlanTranslations', N'U') IS NOT NULL
BEGIN
    MERGE dbo.RatePlanTranslations AS target
    USING
    (
        SELECT
            rp.Id AS RatePlanId,
            N'mr-IN' AS LanguageCode,
            CASE rp.RatePlanCode
                WHEN N'PUBLIC-FLEX' THEN N'लवचिक वेब दर'
                WHEN N'FLEX' THEN N'लवचिक दर'
                WHEN N'BB' THEN N'नाश्त्यासह दर'
            END AS RatePlanName,
            CASE rp.RatePlanCode
                WHEN N'PUBLIC-FLEX' THEN N'पे-अॅट-होटेल सुविधेसह सार्वजनिक वेबसाइटसाठी लवचिक दर.'
                WHEN N'FLEX' THEN N'सर्वोत्तम उपलब्ध लवचिक दर.'
                WHEN N'BB' THEN N'नाश्ता समाविष्ट असलेला दर.'
            END AS Description,
            NULL AS TermsText
        FROM dbo.RatePlans rp
        WHERE ISNULL(rp.IsDeleted, 0) = 0
          AND rp.RatePlanCode IN (N'PUBLIC-FLEX', N'FLEX', N'BB')
    ) AS source
    ON target.RatePlanId = source.RatePlanId
       AND target.LanguageCode = source.LanguageCode
    WHEN MATCHED THEN UPDATE SET
        RatePlanName = source.RatePlanName,
        Description = source.Description,
        TermsText = source.TermsText,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (RatePlanId, LanguageCode, RatePlanName, Description, TermsText)
        VALUES (source.RatePlanId, source.LanguageCode, source.RatePlanName, source.Description, source.TermsText);
END;
GO

DECLARE @EntityTranslations TABLE
(
    EntityType NVARCHAR(100) NOT NULL,
    EntityId NVARCHAR(100) NOT NULL,
    FieldName NVARCHAR(100) NOT NULL,
    LanguageCode NVARCHAR(10) NOT NULL,
    TranslatedValue NVARCHAR(MAX) NOT NULL
);

INSERT INTO @EntityTranslations (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
SELECT N'MealPlans', CONVERT(NVARCHAR(100), MealPlanId), N'MealPlanName', LanguageCode, MealPlanName
FROM dbo.MealPlanTranslations
WHERE LanguageCode = N'mr-IN'
UNION ALL
SELECT N'MealPlans', CONVERT(NVARCHAR(100), MealPlanId), N'Description', LanguageCode, Description
FROM dbo.MealPlanTranslations
WHERE LanguageCode = N'mr-IN' AND Description IS NOT NULL
UNION ALL
SELECT N'CancellationPolicies', CONVERT(NVARCHAR(100), PolicyId), N'PolicyName', LanguageCode, PolicyName
FROM dbo.CancellationPolicyTranslations
WHERE LanguageCode = N'mr-IN'
UNION ALL
SELECT N'CancellationPolicies', CONVERT(NVARCHAR(100), PolicyId), N'Description', LanguageCode, Description
FROM dbo.CancellationPolicyTranslations
WHERE LanguageCode = N'mr-IN' AND Description IS NOT NULL
UNION ALL
SELECT N'RatePlans', CONVERT(NVARCHAR(100), RatePlanId), N'RatePlanName', LanguageCode, RatePlanName
FROM dbo.RatePlanTranslations
WHERE LanguageCode = N'mr-IN'
UNION ALL
SELECT N'RatePlans', CONVERT(NVARCHAR(100), RatePlanId), N'Description', LanguageCode, Description
FROM dbo.RatePlanTranslations
WHERE LanguageCode = N'mr-IN' AND Description IS NOT NULL
UNION ALL
SELECT N'RoomTypes', CONVERT(NVARCHAR(100), RoomTypeId), N'RoomTypeName', LanguageCode, RoomTypeName
FROM dbo.RoomTypeTranslations
WHERE LanguageCode = N'mr-IN'
UNION ALL
SELECT N'RoomTypes', CONVERT(NVARCHAR(100), RoomTypeId), N'Description', LanguageCode, Description
FROM dbo.RoomTypeTranslations
WHERE LanguageCode = N'mr-IN' AND Description IS NOT NULL
UNION ALL
SELECT N'CustomerTypes', CONVERT(NVARCHAR(100), Id), N'CustomerTypeName', N'mr-IN',
       CASE CustomerTypeCode
           WHEN N'RETAIL' THEN N'किरकोळ ग्राहक'
           WHEN N'CORPORATE' THEN N'कॉर्पोरेट ग्राहक'
           WHEN N'AGENT' THEN N'एजंट ग्राहक'
       END
FROM dbo.CustomerTypes
WHERE ISNULL(IsDeleted, 0) = 0 AND CustomerTypeCode IN (N'RETAIL', N'CORPORATE', N'AGENT')
UNION ALL
SELECT N'CustomerTypes', CONVERT(NVARCHAR(100), Id), N'Description', N'mr-IN',
       CASE CustomerTypeCode
           WHEN N'RETAIL' THEN N'थेट बुकिंग करणारा वैयक्तिक पाहुणा'
           WHEN N'CORPORATE' THEN N'कंपनी खात्यातील पाहुणा'
           WHEN N'AGENT' THEN N'ट्रॅव्हल एजंटमार्फत आलेला पाहुणा'
       END
FROM dbo.CustomerTypes
WHERE ISNULL(IsDeleted, 0) = 0 AND CustomerTypeCode IN (N'RETAIL', N'CORPORATE', N'AGENT')
UNION ALL
SELECT N'GuestTypes', CONVERT(NVARCHAR(100), Id), N'GuestTypeName', N'mr-IN',
       CASE GuestTypeCode
           WHEN N'ADULT' THEN N'प्रौढ'
           WHEN N'CHILD' THEN N'मूल'
           WHEN N'INFANT' THEN N'शिशु'
       END
FROM dbo.GuestTypes
WHERE ISNULL(IsDeleted, 0) = 0 AND GuestTypeCode IN (N'ADULT', N'CHILD', N'INFANT')
UNION ALL
SELECT N'GuestTypes', CONVERT(NVARCHAR(100), Id), N'Description', N'mr-IN',
       CASE GuestTypeCode
           WHEN N'ADULT' THEN N'प्रौढ पाहुणा'
           WHEN N'CHILD' THEN N'बाल पाहुणा'
           WHEN N'INFANT' THEN N'लहान बाळ'
       END
FROM dbo.GuestTypes
WHERE ISNULL(IsDeleted, 0) = 0 AND GuestTypeCode IN (N'ADULT', N'CHILD', N'INFANT')
UNION ALL
SELECT N'GuestCategories', CONVERT(NVARCHAR(100), Id), N'GuestCategoryName', N'mr-IN',
       CASE GuestCategoryCode
           WHEN N'PRIMARY' THEN N'प्राथमिक पाहुणा'
           WHEN N'ACCOMPANYING' THEN N'सोबतचा पाहुणा'
           WHEN N'VISITOR' THEN N'भेट देणारा'
       END
FROM dbo.GuestCategories
WHERE ISNULL(IsDeleted, 0) = 0 AND GuestCategoryCode IN (N'PRIMARY', N'ACCOMPANYING', N'VISITOR')
UNION ALL
SELECT N'GuestCategories', CONVERT(NVARCHAR(100), Id), N'Description', N'mr-IN',
       CASE GuestCategoryCode
           WHEN N'PRIMARY' THEN N'आरक्षणासाठी मुख्य पाहुणा'
           WHEN N'ACCOMPANYING' THEN N'त्याच आरक्षणातील अतिरिक्त पाहुणा'
           WHEN N'VISITOR' THEN N'निवास न करणारा भेट देणारा'
       END
FROM dbo.GuestCategories
WHERE ISNULL(IsDeleted, 0) = 0 AND GuestCategoryCode IN (N'PRIMARY', N'ACCOMPANYING', N'VISITOR')
UNION ALL
SELECT N'DocumentTypes', CONVERT(NVARCHAR(100), Id), N'DocumentTypeName', N'mr-IN',
       CASE DocumentTypeCode
           WHEN N'PASSPORT' THEN N'पासपोर्ट'
           WHEN N'AADHAAR' THEN N'आधार कार्ड'
           WHEN N'DRIVING_LICENSE' THEN N'ड्रायव्हिंग लायसन्स'
           WHEN N'PAN' THEN N'PAN कार्ड'
       END
FROM dbo.DocumentTypes
WHERE ISNULL(IsDeleted, 0) = 0 AND DocumentTypeCode IN (N'PASSPORT', N'AADHAAR', N'DRIVING_LICENSE', N'PAN')
UNION ALL
SELECT N'BookingSources', CONVERT(NVARCHAR(100), Id), N'BookingSourceName', N'mr-IN',
       CASE BookingSourceCode
           WHEN N'DIRECT_WEB' THEN N'थेट वेबसाइट'
           WHEN N'FRONT_DESK' THEN N'फ्रंट डेस्क'
           WHEN N'OTA_BOOKING' THEN N'Booking.com'
           WHEN N'CORPORATE' THEN N'कॉर्पोरेट'
           WHEN N'AGENT' THEN N'ट्रॅव्हल एजंट'
           WHEN N'WEBSITE' THEN N'वेबसाइट'
           WHEN N'PHONE' THEN N'फोन बुकिंग'
           WHEN N'WALK_IN' THEN N'वॉक-इन'
           WHEN N'OTA' THEN N'OTA'
           WHEN N'TRAVEL_AGENT' THEN N'ट्रॅव्हल एजंट'
       END
FROM dbo.BookingSources
WHERE ISNULL(IsDeleted, 0) = 0
  AND BookingSourceCode IN (N'DIRECT_WEB', N'FRONT_DESK', N'OTA_BOOKING', N'CORPORATE', N'AGENT', N'WEBSITE', N'PHONE', N'WALK_IN', N'OTA', N'TRAVEL_AGENT')
UNION ALL
SELECT N'PaymentMethods', CONVERT(NVARCHAR(100), Id), N'PaymentMethodName', N'mr-IN',
       CASE PaymentMethodCode
           WHEN N'CASH' THEN N'रोख'
           WHEN N'CARD' THEN N'क्रेडिट/डेबिट कार्ड'
           WHEN N'UPI' THEN N'UPI'
           WHEN N'NETBANKING' THEN N'नेट बँकिंग'
           WHEN N'WALLET' THEN N'डिजिटल वॉलेट'
       END
FROM dbo.PaymentMethods
WHERE ISNULL(IsDeleted, 0) = 0
  AND PaymentMethodCode IN (N'CASH', N'CARD', N'UPI', N'NETBANKING', N'WALLET')
UNION ALL
SELECT N'TaxProfiles', CONVERT(NVARCHAR(100), Id), N'TaxProfileName', N'mr-IN', TaxProfileName
FROM dbo.TaxProfiles
WHERE TaxProfileCode IN (N'GST_12', N'GST_18', N'GST_EXEMPT')
UNION ALL
SELECT N'PromoCodes', CONVERT(NVARCHAR(100), Id), N'PromoName', N'mr-IN',
       CASE PromoCode
           WHEN N'STAYMORE' THEN N'जास्त रहा, जास्त बचत करा'
           WHEN N'WEEKEND750' THEN N'वीकेंड सेव्हर'
       END
FROM dbo.PromoCodes
WHERE ISNULL(IsDeleted, 0) = 0 AND PromoCode IN (N'STAYMORE', N'WEEKEND750')
UNION ALL
SELECT N'PromoCodes', CONVERT(NVARCHAR(100), Id), N'Description', N'mr-IN',
       CASE PromoCode
           WHEN N'STAYMORE' THEN N'जास्त दिवसांच्या मुक्कामासाठी टक्केवारी सवलत'
           WHEN N'WEEKEND750' THEN N'वीकेंडसाठी निश्चित सवलत'
       END
FROM dbo.PromoCodes
WHERE ISNULL(IsDeleted, 0) = 0 AND PromoCode IN (N'STAYMORE', N'WEEKEND750');

MERGE dbo.EntityTranslations AS target
USING
(
    SELECT EntityType, EntityId, FieldName, LanguageCode, TranslatedValue
    FROM @EntityTranslations
    WHERE TranslatedValue IS NOT NULL
) AS source
ON target.EntityType = source.EntityType
   AND target.EntityId = source.EntityId
   AND target.FieldName = source.FieldName
   AND target.LanguageCode = source.LanguageCode
WHEN MATCHED THEN UPDATE SET
    TranslatedValue = source.TranslatedValue,
    ModifiedOnUtc = SYSUTCDATETIME()
WHEN NOT MATCHED BY TARGET THEN
    INSERT (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
    VALUES (source.EntityType, source.EntityId, source.FieldName, source.LanguageCode, source.TranslatedValue);
GO
