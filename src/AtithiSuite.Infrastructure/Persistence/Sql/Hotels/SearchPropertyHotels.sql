SELECT
    h.HotelId,
    h.HotelCode,
    h.HotelName,
    pt.PropertyTypeName AS PropertyType,
    h.StarRating,
    a.City,
    phone.ContactValue AS PrimaryPhone,
    email.ContactValue AS PrimaryEmail,
    h.DefaultCurrencyCode,
    h.Status,
    h.IsDefaultHotel,
    h.CreatedOnUtc
FROM dbo.Hotels h
LEFT JOIN dbo.PropertyTypes pt ON pt.Id = h.PropertyTypeId
OUTER APPLY (
    SELECT TOP 1 City
    FROM dbo.HotelAddresses
    WHERE HotelId = h.HotelId AND IsDeleted = 0
    ORDER BY IsPrimary DESC, CreatedOnUtc ASC
) a
OUTER APPLY (
    SELECT TOP 1 ContactValue
    FROM dbo.HotelContacts
    WHERE HotelId = h.HotelId AND ContactType = 'PrimaryPhone' AND IsDeleted = 0
    ORDER BY IsPrimary DESC, DisplayOrder ASC
) phone
OUTER APPLY (
    SELECT TOP 1 ContactValue
    FROM dbo.HotelContacts
    WHERE HotelId = h.HotelId AND ContactType = 'PrimaryEmail' AND IsDeleted = 0
    ORDER BY IsPrimary DESC, DisplayOrder ASC
) email
WHERE h.IsDeleted = 0;
