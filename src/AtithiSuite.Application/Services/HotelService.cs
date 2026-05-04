using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IHotelService
{
    Task<HotelDetailDto?> GetByIdAsync(Guid hotelId);
    Task<List<HotelSummaryDto>> GetByOwnerAsync(Guid ownerId);
    Task<Guid> CreateAsync(CreateHotelRequest request, Guid ownerId);
    Task<bool> UpdateAsync(Guid hotelId, UpdateHotelRequest request, Guid ownerId);
    Task<bool> DeactivateAsync(Guid hotelId, Guid ownerId);
    Task<bool> AdminDeactivateAsync(Guid hotelId);
}

public class HotelService : IHotelService
{
    private readonly IHotelRepository _hotelRepo;

    public HotelService(IHotelRepository hotelRepo)
    {
        _hotelRepo = hotelRepo;
    }

    public async Task<HotelDetailDto?> GetByIdAsync(Guid hotelId)
    {
        var hotel = await _hotelRepo.GetByIdAsync(hotelId);
        if (hotel is null) return null;
        return MapToDetail(hotel);
    }

    public async Task<List<HotelSummaryDto>> GetByOwnerAsync(Guid ownerId)
    {
        var hotels = await _hotelRepo.GetByOwnerAsync(ownerId);
        return hotels.Select(MapToSummary).ToList();
    }

    public async Task<Guid> CreateAsync(CreateHotelRequest req, Guid ownerId)
    {
        var hotelId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var propertyTypeId = string.IsNullOrWhiteSpace(req.PropertyTypeCode)
            ? await _hotelRepo.GetPropertyTypeIdByCodeAsync("HOTEL")
            : await _hotelRepo.GetPropertyTypeIdByCodeAsync(req.PropertyTypeCode);
        var timeZoneId = await _hotelRepo.GetTimeZoneIdByCodeAsync(req.TimeZoneCode);
        var hotel = new Hotel
        {
            HotelId      = hotelId,
            OwnerId      = ownerId,
            HotelCode    = string.IsNullOrWhiteSpace(req.HotelCode) ? $"HTL{DateTime.UtcNow:yyyyMMddHHmmss}" : req.HotelCode,
            Name         = req.Name,
            LegalName    = req.LegalName,
            PropertyTypeId = propertyTypeId,
            Description  = req.Description,
            StarRating   = req.StarRating.HasValue ? (byte?)req.StarRating.Value : null,
            EstablishedYear = req.EstablishedYear,
            DefaultCurrencyCode = req.DefaultCurrencyCode,
            TimeZoneId = timeZoneId,
            DefaultLanguageCode = req.DefaultLanguageCode,
            Status = "Active",
            CreatedBy = ownerId,
            IsActive     = true,
            Addresses =
            {
                new HotelAddress
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    AddressType = req.AddressType,
                    AddressLine1 = req.AddressLine1,
                    AddressLine2 = req.AddressLine2,
                    Landmark = req.Landmark,
                    City = req.City,
                    State = req.State,
                    Country = req.Country,
                    PostalCode = req.Pincode,
                    Latitude = req.Latitude,
                    Longitude = req.Longitude,
                    MapUrl = req.MapUrl,
                    IsPrimary = true,
                    Status = "Active",
                    CreatedBy = ownerId,
                    CreatedOnUtc = now
                }
            },
            OperationalSettings = new HotelOperationalSettings
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                DefaultCheckInTime = req.CheckInTime,
                DefaultCheckoutTime = req.CheckOutTime,
                EarlyCheckInAllowed = req.EarlyCheckInAllowed,
                LateCheckoutAllowed = req.LateCheckoutAllowed,
                MinimumBookingNights = req.MinimumBookingNights,
                MaximumBookingNights = req.MaximumBookingNights,
                AdvanceBookingDays = req.AdvanceBookingDays,
                SameDayBookingAllowed = req.SameDayBookingAllowed,
                AutoRoomAssignment = req.AutoRoomAssignment,
                OverbookingAllowed = req.OverbookingAllowed,
                HousekeepingRequiredBeforeCheckIn = req.HousekeepingRequiredBeforeCheckIn,
                DefaultRoomStatusOnCheckout = req.DefaultRoomStatusOnCheckout,
                CreatedBy = ownerId,
                CreatedOnUtc = now
            },
            BookingPolicySettings = new HotelBookingPolicySettings
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                IdProofRequired = req.IdProofRequired,
                IdProofRequiredAt = req.IdProofRequiredAt,
                MinimumGuestAge = req.MinimumGuestAge,
                ChildrenAllowed = req.ChildrenAllowed,
                ChildAgeLimit = req.ChildAgeLimit,
                PetsAllowed = req.PetsAllowed,
                SmokingAllowed = req.SmokingAllowed,
                UnmarriedCouplesAllowed = req.UnmarriedCouplesAllowed,
                LocalIdAllowed = req.LocalIdAllowed,
                TermsAndConditions = req.TermsAndConditions,
                PrivacyPolicyText = req.PrivacyPolicyText,
                CreatedBy = ownerId,
                CreatedOnUtc = now
            },
            BillingSettings = new HotelBillingSettings
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                TaxApplicable = req.TaxApplicable,
                DefaultAdvancePercentage = req.DefaultAdvancePercentage,
                AllowPayAtHotel = req.AllowPayAtHotel,
                AllowOnlinePayment = req.AllowOnlinePayment,
                AllowPartialPayment = req.AllowPartialPayment,
                CreatedBy = ownerId,
                CreatedOnUtc = now
            },
            NotificationSettings = new HotelNotificationSettings
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                SendBookingConfirmationEmail = req.SendBookingConfirmationEmail,
                SendBookingConfirmationSms = req.SendBookingConfirmationSms,
                SendBookingConfirmationWhatsApp = req.SendBookingConfirmationWhatsApp,
                SenderEmailName = req.SenderEmailName,
                ReplyToEmail = req.ReplyToEmail,
                SmsSenderId = req.SmsSenderId,
                WhatsAppBusinessNumber = req.WhatsAppBusinessNumber,
                CreatedBy = ownerId,
                CreatedOnUtc = now
            }
        };

        hotel.Contacts = BuildContacts(req, hotelId, ownerId, now);
        hotel.TaxRegistrations = BuildTaxRegistrations(req, hotelId, ownerId, now);
        hotel.MediaAssets = BuildMediaAssets(req, hotelId, ownerId, now);
        hotel.NumberSequences = BuildNumberSequences(hotelId, ownerId, now);

        hotel.HotelAmenities = req.AmenityIds
            .Select((id, index) => new HotelAmenity
            {
                Id = Guid.NewGuid(),
                HotelId = hotel.HotelId,
                AmenityId = id,
                IsAvailable = true,
                IsFree = true,
                DisplayOrder = index + 1,
                Status = "Active",
                CreatedBy = ownerId,
                CreatedOnUtc = now
            })
            .ToList();

        return await _hotelRepo.CreateAsync(hotel);
    }

    public async Task<bool> UpdateAsync(Guid hotelId, UpdateHotelRequest req, Guid ownerId)
    {
        var hotel = await _hotelRepo.GetByIdAsync(hotelId);
        if (hotel is null || hotel.OwnerId != ownerId) return false;

        if (req.Name is not null) hotel.Name = req.Name;
        if (req.Description is not null) hotel.Description = req.Description;
        if (req.StarRating.HasValue) hotel.StarRating = (byte)req.StarRating.Value;
        if (hotel.OperationalSettings is not null)
        {
            if (req.CheckInTime.HasValue) hotel.OperationalSettings.DefaultCheckInTime = req.CheckInTime.Value;
            if (req.CheckOutTime.HasValue) hotel.OperationalSettings.DefaultCheckoutTime = req.CheckOutTime.Value;
        }

        var primaryAddress = hotel.PrimaryAddress;
        if (primaryAddress is not null)
        {
            if (req.AddressLine1 is not null) primaryAddress.AddressLine1 = req.AddressLine1;
            if (req.City is not null) primaryAddress.City = req.City;
            if (req.State is not null) primaryAddress.State = req.State;
            if (req.Country is not null) primaryAddress.Country = req.Country;
            if (req.Pincode is not null) primaryAddress.PostalCode = req.Pincode;
        }

        await _hotelRepo.UpdateAsync(hotel);
        return true;
    }

    public async Task<bool> DeactivateAsync(Guid hotelId, Guid ownerId)
    {
        var hotel = await _hotelRepo.GetByIdAsync(hotelId);
        if (hotel is null || hotel.OwnerId != ownerId) return false;
        return await _hotelRepo.DeactivateAsync(hotelId);
    }

    public async Task<bool> AdminDeactivateAsync(Guid hotelId)
        => await _hotelRepo.DeactivateAsync(hotelId);

    private static HotelDetailDto MapToDetail(Hotel h) => new()
    {
        HotelId      = h.HotelId,
        Name         = h.Name,
        Description  = h.Description,
        StarRating   = h.StarRating,
        CheckInTime  = h.CheckInTime,
        CheckOutTime = h.CheckOutTime,
        IsActive     = h.IsActive,
        AddressLine1 = h.PrimaryAddress?.AddressLine1,
        AddressLine2 = h.PrimaryAddress?.AddressLine2,
        City         = h.PrimaryAddress?.City,
        State        = h.PrimaryAddress?.State,
        Country      = h.PrimaryAddress?.Country,
        Pincode      = h.PrimaryAddress?.PostalCode,
        Latitude     = h.PrimaryAddress?.Latitude,
        Longitude    = h.PrimaryAddress?.Longitude,
        Amenities    = h.HotelAmenities.Select(ha => ha.Amenity?.Name ?? string.Empty).ToList(),
        RoomTypes    = h.RoomTypes.Select(rt => new RoomTypeDto
        {
            RoomTypeId  = rt.RoomTypeId,
            Name        = rt.Name,
            MaxAdults   = rt.MaxAdults,
            MaxChildren = rt.MaxChildren,
            BasePrice   = rt.BasePrice,
            IsActive    = rt.IsActive,
            RoomCount   = rt.Rooms.Count
        }).ToList()
    };

    private static HotelSummaryDto MapToSummary(Hotel h) => new()
    {
        HotelId    = h.HotelId,
        Name       = h.Name,
        City       = h.PrimaryAddress?.City,
        StarRating = h.StarRating,
        IsActive   = h.IsActive,
        MinPrice   = h.RoomTypes.Any() ? h.RoomTypes.Min(rt => rt.BasePrice) : 0
    };

    private static List<HotelContact> BuildContacts(CreateHotelRequest req, Guid hotelId, Guid ownerId, DateTime now)
    {
        var contacts = new List<(string Type, string? Value, bool Primary)>
        {
            ("PrimaryPhone", req.PrimaryPhone, true),
            ("AlternatePhone", req.AlternatePhone, false),
            ("WhatsApp", req.WhatsAppNumber, false),
            ("PrimaryEmail", req.PrimaryEmail, true),
            ("ReservationEmail", req.ReservationEmail, false),
            ("SupportEmail", req.SupportEmail, false),
            ("Website", req.WebsiteUrl, false),
            ("ManagerMobile", req.ManagerMobile, false)
        };

        return contacts
            .Where(c => !string.IsNullOrWhiteSpace(c.Value))
            .Select((c, index) => new HotelContact
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                ContactType = c.Type,
                ContactValue = c.Value!,
                IsPrimary = c.Primary,
                DisplayOrder = index + 1,
                Status = "Active",
                CreatedBy = ownerId,
                CreatedOnUtc = now
            })
            .ToList();
    }

    private static List<HotelTaxRegistration> BuildTaxRegistrations(CreateHotelRequest req, Guid hotelId, Guid ownerId, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(req.TaxRegistrationNumber)) return new List<HotelTaxRegistration>();

        return new List<HotelTaxRegistration>
        {
            new()
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                TaxRegistrationType = string.IsNullOrWhiteSpace(req.TaxRegistrationType) ? "GST" : req.TaxRegistrationType,
                TaxRegistrationNumber = req.TaxRegistrationNumber,
                BusinessIdType = req.BusinessIdType,
                BusinessIdNumber = req.BusinessIdNumber,
                LegalBillingName = req.LegalBillingName,
                PlaceOfSupply = req.PlaceOfSupply,
                StateCode = req.StateCode,
                EffectiveFrom = DateOnly.FromDateTime(now),
                IsDefault = true,
                Status = "Active",
                CreatedBy = ownerId,
                CreatedOnUtc = now
            }
        };
    }

    private static List<HotelMediaAsset> BuildMediaAssets(CreateHotelRequest req, Guid hotelId, Guid ownerId, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(req.LogoFileUrl)) return new List<HotelMediaAsset>();

        return new List<HotelMediaAsset>
        {
            new()
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                AssetType = "HotelLogo",
                FileName = req.LogoFileName,
                FileUrl = req.LogoFileUrl,
                AltText = $"{req.Name} logo",
                IsPrimary = true,
                Status = "Active",
                CreatedBy = ownerId,
                CreatedOnUtc = now
            }
        };
    }

    private static List<HotelNumberSequence> BuildNumberSequences(Guid hotelId, Guid ownerId, DateTime now)
        => new()
        {
            new HotelNumberSequence
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                SequenceType = "Booking",
                Prefix = "BK",
                StartingNumber = 1,
                CurrentNumber = 100,
                NumberLength = 6,
                ResetFrequency = "Yearly",
                FormatPreview = $"BK-{now:yyyy}-000100",
                CreatedBy = ownerId,
                CreatedOnUtc = now
            },
            new HotelNumberSequence
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                SequenceType = "Invoice",
                Prefix = "INV",
                StartingNumber = 1,
                CurrentNumber = 100,
                NumberLength = 6,
                ResetFrequency = "Yearly",
                FormatPreview = $"INV-{now:yyyy}-000100",
                CreatedBy = ownerId,
                CreatedOnUtc = now
            },
            new HotelNumberSequence
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                SequenceType = "Receipt",
                Prefix = "RCT",
                StartingNumber = 1,
                CurrentNumber = 100,
                NumberLength = 6,
                ResetFrequency = "Yearly",
                FormatPreview = $"RCT-{now:yyyy}-000100",
                CreatedBy = ownerId,
                CreatedOnUtc = now
            }
        };
}
