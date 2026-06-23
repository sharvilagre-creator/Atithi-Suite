import { Injectable, computed, signal } from '@angular/core';

export interface HotelScopeOption {
  hotelId: string;
  hotelName: string;
  isPrimaryHotel?: boolean;
  canAccessHotel?: boolean;
}

@Injectable({ providedIn: 'root' })
export class HotelScopePreferenceService {
  private readonly selectedHotelIdsSignal = signal<string[]>([]);
  private readonly hotelOptionsSignal = signal<HotelScopeOption[]>([]);

  readonly selectedHotelIds = this.selectedHotelIdsSignal.asReadonly();
  readonly hotelOptions = this.hotelOptionsSignal.asReadonly();
  readonly allowedHotelIds = computed(() => {
    const selectedHotelIds = this.selectedHotelIdsSignal();
    if (selectedHotelIds.length > 0) {
      return selectedHotelIds;
    }

    return this.hotelOptionsSignal().map(option => option.hotelId);
  });

  setScope(defaultHotelIds: readonly string[] | null | undefined, hotelOptions: readonly HotelScopeOption[] = []) {
    const options = normalizeHotelOptions(hotelOptions);
    const optionIds = new Set(options.map(option => option.hotelId));
    const selectedHotelIds = normalizeHotelIds(defaultHotelIds).filter(hotelId => optionIds.size === 0 || optionIds.has(hotelId));

    this.hotelOptionsSignal.set(options);
    this.selectedHotelIdsSignal.set(selectedHotelIds);
  }

  clearScope() {
    this.hotelOptionsSignal.set([]);
    this.selectedHotelIdsSignal.set([]);
  }

  filterById<T>(items: readonly T[], readId: (item: T) => string | null | undefined): T[] {
    const allowedHotelIds = new Set(this.allowedHotelIds());
    if (!allowedHotelIds.size) {
      return [...items];
    }

    return items.filter(item => {
      const hotelId = readId(item)?.trim();
      return !!hotelId && allowedHotelIds.has(hotelId);
    });
  }

  isHotelAllowed(hotelId: string | null | undefined) {
    const allowedHotelIds = new Set(this.allowedHotelIds());
    const normalizedHotelId = hotelId?.trim();
    return !allowedHotelIds.size || (!!normalizedHotelId && allowedHotelIds.has(normalizedHotelId));
  }

  preferredHotelId(currentHotelId?: string | null) {
    const normalizedCurrent = currentHotelId?.trim();
    if (normalizedCurrent && this.isHotelAllowed(normalizedCurrent)) {
      return normalizedCurrent;
    }

    return this.selectedHotelIdsSignal()[0] ?? this.allowedHotelIds()[0] ?? normalizedCurrent ?? '';
  }
}

export function normalizeHotelIds(hotelIds: readonly string[] | null | undefined) {
  return Array.from(new Set((hotelIds ?? [])
    .map(hotelId => hotelId?.trim())
    .filter((hotelId): hotelId is string => !!hotelId)));
}

function normalizeHotelOptions(hotelOptions: readonly HotelScopeOption[]) {
  const seen = new Set<string>();
  const normalized: HotelScopeOption[] = [];

  for (const option of hotelOptions) {
    const hotelId = option.hotelId?.trim();
    if (!hotelId || seen.has(hotelId)) continue;
    seen.add(hotelId);
    normalized.push({
      hotelId,
      hotelName: option.hotelName?.trim() || hotelId,
      isPrimaryHotel: !!option.isPrimaryHotel,
      canAccessHotel: option.canAccessHotel !== false,
    });
  }

  return normalized;
}
