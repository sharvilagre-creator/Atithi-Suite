import { Injectable, signal } from '@angular/core';

export interface ShellTabStripItem {
  id: string;
  label: string;
  active: boolean;
  disabled?: boolean;
  select: () => void;
}

@Injectable({ providedIn: 'root' })
export class ShellTabStripService {
  readonly tabs = signal<readonly ShellTabStripItem[]>([]);

  setTabs(tabs: readonly ShellTabStripItem[]) {
    this.tabs.set(tabs);
  }

  clear() {
    this.tabs.set([]);
  }
}
