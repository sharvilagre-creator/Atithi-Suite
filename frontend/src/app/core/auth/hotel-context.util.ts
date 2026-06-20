import type { AuthState, AuthUser, UserHotel } from '../models/auth.model';

type HotelContextUser = Pick<AuthState, 'hotels' | 'selectedHotelId' | 'selectedHotelName'> | Pick<AuthUser, 'hotels'> | null | undefined;

export function resolveCurrentHotel(user: HotelContextUser): UserHotel | null {
  const hotels = user?.hotels ?? [];
  if (!hotels.length) return null;

  const selectedHotelId = hasSelectedHotel(user) ? user.selectedHotelId : undefined;
  if (selectedHotelId) {
    const selectedHotel = hotels.find(hotel => hotel.hotelId === selectedHotelId);
    if (selectedHotel) return selectedHotel;
  }

  return hotels.find(hotel => hotel.isPrimaryHotel && hotel.canAccessHotel)
    ?? hotels.find(hotel => hotel.canAccessHotel)
    ?? hotels.find(hotel => hotel.isPrimaryHotel)
    ?? hotels[0]
    ?? null;
}

export function resolveCurrentHotelName(user: HotelContextUser) {
  if (hasSelectedHotel(user) && user.selectedHotelId) {
    const selectedHotel = user.hotels.find(hotel => hotel.hotelId === user.selectedHotelId);
    if (selectedHotel?.hotelName?.trim()) {
      return selectedHotel.hotelName.trim();
    }

    if (user.selectedHotelName?.trim()) {
      return user.selectedHotelName.trim();
    }
  }

  const currentHotel = resolveCurrentHotel(user);
  if (currentHotel?.hotelName?.trim()) {
    return currentHotel.hotelName.trim();
  }

  return hasSelectedHotel(user) ? user.selectedHotelName?.trim() ?? '' : '';
}

function hasSelectedHotel(user: HotelContextUser): user is Pick<AuthState, 'hotels' | 'selectedHotelId' | 'selectedHotelName'> {
  return Boolean(user && 'selectedHotelId' in user);
}
