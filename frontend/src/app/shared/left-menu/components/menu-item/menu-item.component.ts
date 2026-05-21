import { ChangeDetectionStrategy, Component, HostBinding, computed, input } from '@angular/core';
import type { LeftMenuItem } from '../../models/menu-item.model';

@Component({
  selector: 'a[appMenuItem],button[appMenuItem],span[appMenuItem]',
  standalone: true,
  templateUrl: './menu-item.component.html',
  styleUrl: './menu-item.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MenuItemComponent {
  readonly item = input.required<LeftMenuItem>();
  readonly level = input(1);
  readonly active = input(false);
  readonly open = input(false);
  readonly hasChildren = input(false);
  readonly collapsed = input(false);
  readonly roving = input(false);

  readonly shouldHideText = computed(() => this.collapsed() && this.level() === 1);

  @HostBinding('class')
  get hostClasses(): string {
    const iconClass = this.item().iconClass?.trim();
    const classes = [
      'left-menu-link',
      iconClass,
      `level-${this.level()}`,
      this.active() ? 'active is-active' : '',
      this.open() ? 'is-open' : '',
      this.hasChildren() ? 'has-child-items submenu-label' : '',
      this.item().disabled ? 'is-disabled' : '',
      this.shouldHideText() ? 'is-compact' : '',
      this.roving() ? 'is-roving' : '',
    ];

    return classes.filter(Boolean).join(' ');
  }

  @HostBinding('attr.data-menu-id')
  get menuId(): string {
    return this.item().id;
  }

  @HostBinding('attr.data-access-scope')
  get accessScope(): string | null {
    return this.hasChildren() ? null : this.item().accessScope ?? null;
  }

  @HostBinding('attr.data-left-menu-action')
  get actionId(): string {
    return this.item().id;
  }

  @HostBinding('attr.aria-current')
  get ariaCurrent(): 'page' | null {
    return this.active() && !this.hasChildren() ? 'page' : null;
  }

  @HostBinding('attr.aria-disabled')
  get ariaDisabled(): 'true' | null {
    return this.item().disabled ? 'true' : null;
  }

  @HostBinding('attr.title')
  get title(): string | null {
    return this.item().description ?? (this.shouldHideText() ? this.item().label : null);
  }

  @HostBinding('style.--left-menu-level')
  get levelStyle(): number {
    return this.level();
  }

  @HostBinding('style.--left-menu-dynamic-icon')
  get dynamicIcon(): string | null {
    return this.dynamicIconUrl('icon');
  }

  @HostBinding('style.--left-menu-dynamic-icon-hover')
  get dynamicHoverIcon(): string | null {
    return this.dynamicIconUrl('hover-icon');
  }

  private dynamicIconUrl(kind: 'icon' | 'hover-icon'): string | null {
    const iconClass = this.item().iconClass?.trim();

    if (!iconClass?.startsWith('submenu-') || !/^[a-z0-9-]+$/.test(iconClass)) {
      return null;
    }

    return `url("/assets/hotelerp/images/${iconClass}-${kind}.svg")`;
  }
}
