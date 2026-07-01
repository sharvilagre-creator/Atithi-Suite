import { DestroyRef, effect } from '@angular/core';
import { ShellTabStripService } from './shell-tab-strip.service';

export interface ShellTabStripBindingOptions<T> {
  destroyRef: DestroyRef;
  shellTabStrip: ShellTabStripService;
  tabs: () => readonly T[];
  tabId: (tab: T) => string;
  tabLabel: (tab: T) => string;
  isActive: (tab: T) => boolean;
  select: (tab: T) => void;
  isDisabled?: (tab: T) => boolean | undefined;
}

export function bindShellTabStrip<T>(options: ShellTabStripBindingOptions<T>) {
  effect(() => {
    const tabs = options.tabs().map(tab => ({
      id: options.tabId(tab),
      label: options.tabLabel(tab),
      active: options.isActive(tab),
      disabled: options.isDisabled?.(tab),
      select: () => options.select(tab),
    }));

    options.shellTabStrip.setTabs(tabs);
  });

  options.destroyRef.onDestroy(() => options.shellTabStrip.clear());
}
