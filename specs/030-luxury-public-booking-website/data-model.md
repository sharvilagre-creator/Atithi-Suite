# Data Model: Luxury Public Hotel Booking Website

## Hotel

Fields: `id`, `name`, `shortName`, `location`, `city`, `address`, `phone`, `email`, `established`, `heroImageUrl`, `logoText`, `tagline`, `description`, `locations`, `amenities`.

Relationships:
- Owns many `Amenity` records.
- Provides context for all `Room`, `Booking`, `GalleryImage`, and `Review` records.

Validation:
- `name`, `location`, `city`, `heroImageUrl`, and `locations` are required for public rendering.
- `locations` must include Mumbai and Shirdi.

## Amenity

Fields: `id`, `label`, `description`, `icon`.

Validation:
- `label` and `description` are required.

## Room

Fields: `roomTypeId`, `hotelId`, `slug`, `name`, `description`, `maxGuests`, `basePricePerNight`, `imageUrls`, `isActive`, `sizeSqFt`, `bedType`, `availableRooms`, `features`, `refundable`, `breakfastIncluded`, `longDescription`, `capacityLabel`, `policies`, `gallery`.

Relationships:
- Belongs to `Hotel`.
- Can be selected into a `BookingDraft`.

Validation:
- `basePricePerNight` must be positive.
- `maxGuests` must be at least 1.
- `imageUrls` must include at least one image.
- Required room names: Deluxe Room, Premier Room, Ocean View Suite, Presidential Suite.

## BookingSearchQuery

Fields: `destination`, `checkIn`, `checkOut`, `guests`, `rooms`, `promoCode`.

Validation:
- `destination`, `checkIn`, and `checkOut` are required.
- `checkOut` must be after `checkIn`.
- `guests` and `rooms` must be positive.

## Guest

Fields: `firstName`, `lastName`, `email`, `phone`, `specialRequests`.

Validation:
- `firstName`, `lastName`, `email`, and `phone` are required.
- `email` must be a valid email format.

## BookingAddOn

Fields: `id`, `title`, `description`, `price`.

Validation:
- `price` must be zero or positive.

## Booking

Fields: `bookingId`, `bookingReference`, `hotelName`, `roomId`, `roomName`, `roomImageUrl`, `checkIn`, `checkOut`, `nights`, `guests`, `rooms`, `guest`, `addOns`, `paymentMethod`, `baseAmount`, `discountAmount`, `taxAmount`, `serviceFee`, `totalAmount`, `status`, `createdAt`.

State transitions:
- Demo flow creates bookings directly as `Confirmed`.
- Unknown booking IDs resolve to a confirmation empty state.

Validation:
- `bookingId`, `bookingReference`, room, dates, guest, and payment method are required.
- `totalAmount` must equal base amount minus discount plus add-ons, tax, and service fee.

## GalleryImage

Fields: `id`, `category`, `title`, `alt`, `imageUrl`, `featured`.

Validation:
- `category` must be one of Rooms, Dining, Banquets, Gym, Wedding, Exterior.
- `title`, `alt`, and `imageUrl` are required.

## Review

Fields: `id`, `name`, `city`, `rating`, `title`, `comment`, `stayDate`.

Validation:
- `rating` must be 1 through 5.
