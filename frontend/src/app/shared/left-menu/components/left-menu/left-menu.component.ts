import { isPlatformBrowser } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  HostListener,
  PLATFORM_ID,
  computed,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs/operators';
import { MenuTreeComponent } from '../menu-tree/menu-tree.component';
import type {
  LeftMenuItem,
  LeftMenuSelectionEvent,
  LeftMenuToggleEvent,
  LeftMenuViewport,
} from '../../models/menu-item.model';
import { LeftMenuEventsService } from '../../services/left-menu-events.service';
import { LeftMenuService } from '../../services/left-menu.service';
import {
  filterMenuItems,
  findActiveMenuPath,
  findMenuItemById,
  flattenMenuItems,
  hasChildMenuItems,
} from '../../utils/menu.utils';

const DEFAULT_MENU_CONFIG_URL = '/assets/config/left-menu.sample.json';
const DEFAULT_LOGO_SRC = '/assets/hotelerp/images/logo.png';

@Component({
  selector: 'app-left-menu',
  standalone: true,
  imports: [MenuTreeComponent],
  templateUrl: './left-menu.component.html',
  styleUrl: './left-menu.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LeftMenuComponent {
  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly platformId = inject(PLATFORM_ID);
  private readonly menuService = inject(LeftMenuService);
  private readonly events = inject(LeftMenuEventsService);
  private readonly isBrowser = isPlatformBrowser(this.platformId);
  private readonly configuredItems = signal<readonly LeftMenuItem[]>([]);
  private readonly routerUrl = signal(this.router.url);
  private readonly viewport = signal<LeftMenuViewport>('desktop');
  private readonly manualRovingItemId = signal<string | null>(null);
  private readonly hoverExpandedByPointer = signal(false);
  private readonly railRevealedByPointer = signal(false);
  private hoverOpenTimer = 0;

  readonly items = input<readonly LeftMenuItem[] | null>(null);
  readonly configUrl = input(DEFAULT_MENU_CONFIG_URL);
  readonly productName = input('Atithi suite');
  readonly logoSrc = input(DEFAULT_LOGO_SRC);
  readonly permissions = input<readonly string[]>([]);
  readonly featureFlags = input<readonly string[]>([]);
  readonly accordionIds = input<readonly string[]>([]);
  readonly actionsDisabled = input(false);
  readonly railHidden = input(false);

  readonly expanded = model(true);
  readonly open = model(false);
  readonly openIds = model<readonly string[]>([]);
  readonly closedIds = model<readonly string[]>([]);

  readonly itemSelected = output<LeftMenuSelectionEvent>();

  readonly isDrawerMode = computed(() => {
    const viewport = this.viewport();
    return viewport === 'mobile' || viewport === 'tablet';
  });
  readonly isVisuallyExpanded = computed(() => this.expanded() || this.hoverExpandedByPointer());
  readonly isCollapsedRail = computed(() => !this.isVisuallyExpanded() && !this.isDrawerMode());
  readonly isRailBodyHidden = computed(
    () => this.railHidden() && this.isCollapsedRail() && !this.railRevealedByPointer()
  );
  readonly isRailBodyRevealed = computed(
    () => this.railHidden() && this.isCollapsedRail() && this.railRevealedByPointer()
  );
  readonly sourceItems = computed(() => this.items() ?? this.configuredItems());
  readonly visibleItems = computed(() =>
    filterMenuItems(this.sourceItems(), {
      permissions: this.permissions(),
      featureFlags: this.featureFlags(),
      viewport: this.viewport(),
    })
  );
  readonly activePath = computed(() => findActiveMenuPath(this.visibleItems(), this.routerUrl()));
  readonly activeIds = computed(() => this.activePath().map(item => item.id));
  readonly effectiveOpenIds = computed(() => {
    const opened = new Set(this.openIds());
    const closed = new Set(this.closedIds());

    for (const item of this.activePath()) {
      if (hasChildMenuItems(item) && !closed.has(item.id)) {
        opened.add(item.id);
      }
    }

    return [...opened];
  });
  readonly treeOpenIds = computed(() => (this.isCollapsedRail() ? [] : this.effectiveOpenIds()));
  readonly focusableItems = computed(() => flattenMenuItems(this.visibleItems(), this.treeOpenIds()));
  readonly rovingItemId = computed(() => {
    const focusable = this.focusableItems();
    const focusableIds = new Set(focusable.map(item => item.id));
    const manualId = this.manualRovingItemId();

    if (manualId && focusableIds.has(manualId)) {
      return manualId;
    }

    const activeId = [...this.activeIds()].reverse().find(itemId => focusableIds.has(itemId));
    return activeId ?? focusable[0]?.id ?? null;
  });
  readonly navigationLabel = computed(() => `${this.productName()} navigation`);

  ngOnInit(): void {
    this.updateViewport();

    if (this.isBrowser) {
      window.addEventListener('resize', this.updateViewport, { passive: true });
      this.destroyRef.onDestroy(() => {
        window.removeEventListener('resize', this.updateViewport);
        this.clearHoverOpenTimer();
      });
    }

    if (this.items() === null) {
      this.menuService
        .loadMenu(this.configUrl())
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: items => this.configuredItems.set(items),
          error: () => this.configuredItems.set([]),
        });
    }

    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(event => this.routerUrl.set(event.urlAfterRedirects));
  }

  toggleMenu(): void {
    if (this.actionsDisabled()) {
      return;
    }

    if (this.isDrawerMode()) {
      this.setOpen(!this.open());
      return;
    }

    this.hoverExpandedByPointer.set(false);
    this.setExpanded(!this.expanded());
  }

  onMenuPointerEnter(event: PointerEvent): void {
    if (this.actionsDisabled() || event.pointerType === 'touch' || this.isDrawerMode() || this.expanded()) {
      return;
    }

    if (this.railHidden()) {
      this.clearHoverOpenTimer();
      this.railRevealedByPointer.set(false);
      this.hoverExpandedByPointer.set(true);
      return;
    }

    this.clearHoverOpenTimer();
    this.hoverOpenTimer = window.setTimeout(() => {
      this.hoverExpandedByPointer.set(true);
    }, 200);
  }

  onMenuPointerLeave(): void {
    this.clearHoverOpenTimer();
    this.hoverExpandedByPointer.set(false);
    this.railRevealedByPointer.set(false);
  }

  closeMenu(): void {
    this.clearHoverOpenTimer();
    this.hoverExpandedByPointer.set(false);
    this.railRevealedByPointer.set(false);

    if (this.isDrawerMode()) {
      this.setOpen(false);
      return;
    }

    this.setExpanded(false);
  }

  onTreeKeydown(event: KeyboardEvent): void {
    if (this.actionsDisabled()) {
      if (event.key !== 'Tab') {
        event.preventDefault();
      }

      return;
    }

    const target = event.target as HTMLElement | null;

    if (!target?.hasAttribute('data-left-menu-action')) {
      if (event.key === 'Escape' || event.key === 'Tab') {
        this.closeMenu();
      }

      return;
    }

    if (event.key === 'Tab') {
      this.closeMenu();
      return;
    }

    if (event.key === 'Escape') {
      event.preventDefault();
      this.closeMenu();
      this.focusMenuButton();
      return;
    }

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      this.moveFocus(1);
      return;
    }

    if (event.key === 'ArrowUp') {
      event.preventDefault();
      this.moveFocus(-1);
      return;
    }

    if (event.key === 'Home') {
      event.preventDefault();
      this.focusByIndex(0);
      return;
    }

    if (event.key === 'End') {
      event.preventDefault();
      this.focusByIndex(this.focusableItems().length - 1);
      return;
    }

    if (event.key === 'ArrowRight') {
      event.preventDefault();
      this.expandFocusedBranch();
      return;
    }

    if (event.key === 'ArrowLeft') {
      event.preventDefault();
      this.collapseFocusedBranch();
      return;
    }

    if (event.key === ' ') {
      event.preventDefault();
      target.click();
    }
  }

  handleItemToggled(event: LeftMenuToggleEvent): void {
    if (this.actionsDisabled()) {
      return;
    }

    if (this.isCollapsedRail()) {
      this.setExpanded(true);
    }

    this.toggleNode(event.item.id, event.expanded);
    this.events.emit({ type: 'item-toggled', event });
  }

  handleItemSelected(event: LeftMenuSelectionEvent): void {
    if (this.actionsDisabled()) {
      return;
    }

    this.manualRovingItemId.set(event.item.id);
    this.clearHoverOpenTimer();
    this.hoverExpandedByPointer.set(false);

    if (this.isDrawerMode()) {
      this.setOpen(false);
    } else {
      this.setExpanded(false);
    }

    this.itemSelected.emit(event);
    this.events.emit({ type: 'item-selected', event });
  }

  handleItemFocused(itemId: string): void {
    this.manualRovingItemId.set(itemId);
    this.events.emit({ type: 'focus-changed', itemId });
  }

  @HostListener('document:pointerdown', ['$event'])
  onDocumentPointerDown(event: PointerEvent): void {
    if (!this.isBrowser || this.host.nativeElement.contains(event.target as Node)) {
      return;
    }

    if (this.open() || this.expanded() || this.hoverExpandedByPointer()) {
      this.closeMenu();
    }
  }

  @HostListener('document:keydown', ['$event'])
  onDocumentKeydown(event: KeyboardEvent): void {
    if (event.defaultPrevented || !this.host.nativeElement.contains(event.target as Node)) {
      return;
    }

    if (event.key === 'Tab') {
      this.closeMenu();
      return;
    }

    if (event.key === 'Escape') {
      event.preventDefault();
      this.closeMenu();
      this.focusMenuButton();
    }
  }

  private readonly updateViewport = (): void => {
    if (!this.isBrowser) {
      return;
    }

    const width = window.innerWidth;
    const viewport: LeftMenuViewport =
      width < 768 ? 'mobile' : width < 1024 ? 'tablet' : width >= 1440 ? 'large' : 'desktop';

    this.viewport.set(viewport);
    this.menuService.setViewport(viewport);

    if (viewport === 'desktop' || viewport === 'large') {
      this.setOpen(false);
      return;
    }

    this.hoverExpandedByPointer.set(false);
    this.railRevealedByPointer.set(false);
  };

  private toggleNode(itemId: string, expanded: boolean): void {
    const opened = new Set(this.openIds());
    const closed = new Set(this.closedIds());
    const accordionIds = this.resolveAccordionIds();

    if (expanded) {
      opened.add(itemId);
      closed.delete(itemId);

      if (accordionIds.includes(itemId)) {
        for (const siblingId of accordionIds) {
          if (siblingId !== itemId) {
            opened.delete(siblingId);
            closed.add(siblingId);
          }
        }
      }
    } else {
      opened.delete(itemId);
      closed.add(itemId);
    }

    this.openIds.set([...opened]);
    this.closedIds.set([...closed]);
  }

  private resolveAccordionIds(): readonly string[] {
    const explicitIds = this.accordionIds();
    return explicitIds.length ? explicitIds : this.visibleItems().filter(hasChildMenuItems).map(item => item.id);
  }

  private moveFocus(delta: number): void {
    const items = this.focusableItems();
    if (!items.length) {
      return;
    }

    const currentIndex = Math.max(0, items.findIndex(item => item.id === this.rovingItemId()));
    const nextIndex = (currentIndex + delta + items.length) % items.length;
    this.focusByIndex(nextIndex);
  }

  private focusByIndex(index: number): void {
    const item = this.focusableItems()[index];

    if (!item) {
      return;
    }

    this.manualRovingItemId.set(item.id);
    this.focusItem(item.id);
  }

  private expandFocusedBranch(): void {
    const item = this.currentRovingItem();

    if (!item?.children?.length) {
      return;
    }

    if (!this.treeOpenIds().includes(item.id)) {
      this.toggleNode(item.id, true);
      return;
    }

    this.focusByIndex(this.focusableItems().findIndex(candidate => candidate.id === item.id) + 1);
  }

  private collapseFocusedBranch(): void {
    const item = this.currentRovingItem();

    if (!item) {
      return;
    }

    if (item.children?.length && this.treeOpenIds().includes(item.id)) {
      this.toggleNode(item.id, false);
      return;
    }

    const parent = this.findParentItem(item.id, this.visibleItems());
    if (parent) {
      this.manualRovingItemId.set(parent.id);
      this.focusItem(parent.id);
    }
  }

  private currentRovingItem(): LeftMenuItem | undefined {
    const itemId = this.rovingItemId();
    return itemId ? findMenuItemById(this.visibleItems(), itemId) : undefined;
  }

  private findParentItem(
    itemId: string,
    items: readonly LeftMenuItem[],
    parent?: LeftMenuItem
  ): LeftMenuItem | undefined {
    for (const item of items) {
      if (item.id === itemId) {
        return parent;
      }

      const childParent = item.children ? this.findParentItem(itemId, item.children, item) : undefined;

      if (childParent) {
        return childParent;
      }
    }

    return undefined;
  }

  private setOpen(open: boolean): void {
    this.open.set(open);
    this.events.emit({ type: 'opened', open });
  }

  private setExpanded(expanded: boolean): void {
    this.expanded.set(expanded);
    this.events.emit({ type: 'expanded', expanded });
  }

  private focusItem(itemId: string): void {
    if (!this.isBrowser) {
      return;
    }

    window.queueMicrotask(() => {
      const selector = `[data-left-menu-action="${this.escapeAttributeValue(itemId)}"]`;
      const action = this.host.nativeElement.querySelector(selector) as HTMLElement | null;
      action?.focus();
    });
  }

  private focusMenuButton(): void {
    if (!this.isBrowser) {
      return;
    }

    window.queueMicrotask(() => {
      const toggle = this.host.nativeElement.querySelector('.left-menu-toggle') as HTMLElement | null;
      toggle?.focus();
    });
  }

  private escapeAttributeValue(value: string): string {
    return value.replace(/\\/g, '\\\\').replace(/"/g, '\\"');
  }

  private clearHoverOpenTimer(): void {
    if (!this.hoverOpenTimer || !this.isBrowser) {
      return;
    }

    window.clearTimeout(this.hoverOpenTimer);
    this.hoverOpenTimer = 0;
  }
}
