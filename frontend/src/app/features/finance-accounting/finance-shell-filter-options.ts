import type { UserHotel } from '../../core/models/auth.model';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';

export { ShellTopFilterDrawerService };
export type { ShellTopFilterConfig, ShellTopFilterOption, ShellTopFilterValues } from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';

export const FINANCE_FILTER_TITLE = 'Finance filters';

export function upsertFinanceShellFilters(
  shellFilters: ShellTopFilterDrawerService,
  unregister: (() => void) | null,
  config: ShellTopFilterConfig
): () => void {
  if (unregister) {
    shellFilters.update(config);
    return unregister;
  }

  return shellFilters.register(config);
}

export function financeHotelFilterOptions(hotels: readonly UserHotel[]): ShellTopFilterOption[] {
  return [
    { label: 'Select hotel', value: '' },
    ...hotels.map(hotel => ({ label: hotel.hotelName, value: hotel.hotelId })),
  ];
}

export function financeSelectOptions(allLabel: string, options: readonly string[]): ShellTopFilterOption[] {
  return [
    { label: allLabel, value: '' },
    ...options.map(option => ({ label: option, value: option })),
  ];
}

export function financeMappedOptions(allLabel: string, options: readonly (readonly [string, string])[]): ShellTopFilterOption[] {
  return [
    { label: allLabel, value: '' },
    ...options.map(([label, value]) => ({ label, value })),
  ];
}
