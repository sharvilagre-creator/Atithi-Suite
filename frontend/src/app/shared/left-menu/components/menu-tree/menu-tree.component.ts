import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MenuItemComponent } from '../menu-item/menu-item.component';
import type { LeftMenuItem, LeftMenuSelectionEvent, LeftMenuToggleEvent } from '../../models/menu-item.model';
import { getMenuItemRel, hasChildMenuItems } from '../../utils/menu.utils';

@Component({
  selector: 'app-menu-tree',
  standalone: true,
  imports: [NgTemplateOutlet, RouterLink, MenuItemComponent],
  templateUrl: './menu-tree.component.html',
  styleUrl: './menu-tree.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MenuTreeComponent {
  readonly items = input.required<readonly LeftMenuItem[]>();
  readonly openIds = input<readonly string[]>([]);
  readonly activeIds = input<readonly string[]>([]);
  readonly rovingItemId = input<string | null>(null);
  readonly collapsed = input(false);

  readonly itemSelected = output<LeftMenuSelectionEvent>();
  readonly itemToggled = output<LeftMenuToggleEvent>();
  readonly itemFocused = output<string>();

  hasChildren(item: LeftMenuItem): boolean {
    return hasChildMenuItems(item);
  }

  isOpen(item: LeftMenuItem): boolean {
    return this.openIds().includes(item.id);
  }

  isActive(item: LeftMenuItem): boolean {
    return this.activeIds().includes(item.id);
  }

  isRoving(item: LeftMenuItem): boolean {
    return this.rovingItemId() === item.id;
  }

  tabIndex(item: LeftMenuItem): 0 | -1 {
    return this.isRoving(item) ? 0 : -1;
  }

  childGroupId(item: LeftMenuItem): string {
    return `left-menu-group-${item.id}`;
  }

  groupId(parentId: string): string {
    return `left-menu-group-${parentId}`;
  }

  itemRel(item: LeftMenuItem): string | null {
    return getMenuItemRel(item);
  }

  onToggle(event: MouseEvent, item: LeftMenuItem, source: 'mouse' | 'keyboard' = 'mouse'): void {
    event.preventDefault();
    event.stopPropagation();

    if (item.disabled) {
      return;
    }

    this.itemFocused.emit(item.id);
    this.itemToggled.emit({ item, expanded: !this.isOpen(item) });

    if (source === 'keyboard') {
      this.itemSelected.emit({ item, source });
    }
  }

  onSelect(event: MouseEvent, item: LeftMenuItem, source: 'mouse' | 'keyboard' = 'mouse'): void {
    if (item.disabled) {
      event.preventDefault();
      event.stopPropagation();
      return;
    }

    this.itemFocused.emit(item.id);
    this.itemSelected.emit({ item, source });
  }

  onFocus(item: LeftMenuItem): void {
    this.itemFocused.emit(item.id);
  }
}
