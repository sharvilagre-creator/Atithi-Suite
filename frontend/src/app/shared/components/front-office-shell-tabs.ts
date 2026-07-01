import type { ShellTabStripItem } from './shell-tab-strip.service';

export type FrontOfficeShellTabId =
  | 'bookings'
  | 'planner'
  | 'arrivals'
  | 'in-house'
  | 'departures'
  | 'room-assignment'
  | 'walk-in';

export interface FrontOfficeShellTabOptions {
  activeTab: FrontOfficeShellTabId;
  labels: Record<FrontOfficeShellTabId, string>;
  select: Record<FrontOfficeShellTabId, () => void>;
  disabled?: Partial<Record<FrontOfficeShellTabId, boolean>>;
}

const FRONT_OFFICE_TAB_ORDER: FrontOfficeShellTabId[] = [
  'bookings',
  'planner',
  'arrivals',
  'in-house',
  'departures',
  'room-assignment',
  'walk-in',
];

export function buildFrontOfficeShellTabs(options: FrontOfficeShellTabOptions): ShellTabStripItem[] {
  return FRONT_OFFICE_TAB_ORDER.map(id => ({
    id: `front-office-${id}`,
    label: options.labels[id],
    active: options.activeTab === id,
    disabled: options.disabled?.[id],
    select: options.select[id],
  }));
}
