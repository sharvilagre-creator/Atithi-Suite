import type { AuthState, UserHotel } from '../../core/models/auth.model';

export function financeHotelOptions(user: AuthState | null | undefined): UserHotel[] {
  return [...(user?.hotels ?? [])]
    .filter(hotel => hotel.canAccessHotel)
    .sort((left, right) => Number(right.isPrimaryHotel) - Number(left.isPrimaryHotel) || left.hotelName.localeCompare(right.hotelName));
}

export function selectFinanceHotelId(user: AuthState | null | undefined, currentHotelId = ''): string {
  const hotels = financeHotelOptions(user);
  if (currentHotelId && (!hotels.length || hotels.some(hotel => hotel.hotelId === currentHotelId))) return currentHotelId;

  return user?.selectedHotelId && hotels.some(hotel => hotel.hotelId === user.selectedHotelId)
    ? user.selectedHotelId
    : hotels[0]?.hotelId ?? '';
}

export function financeHotelRequiredMessage(hotels: readonly UserHotel[], subject = 'finance data'): string {
  return hotels.length ? `Select a hotel to load ${subject}.` : 'No accessible hotels found for your user.';
}
