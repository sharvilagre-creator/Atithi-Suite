import { ChangeDetectionStrategy, Component, ElementRef, HostListener, effect, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslationService } from '../../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterField,
  type ShellTopFilterValues,
} from './shell-top-filter-drawer.service';

@Component({
  selector: 'app-shell-top-filter-drawer',
  standalone: true,
  imports: [FormsModule],
  template: `
    @if (drawer.fields().length) {
      <section
        id="top-filter-drawer"
        class="top-filter-drawer"
        [class.top-filter-drawer--open]="open()"
        [class.top-filter-drawer--closed]="!open()"
      >
        <section class="top-filter-drawer__panel">
          <section id="top-filter-drawer-body" class="top-filter-drawer__body">
            <header class="top-filter-drawer__heading">
              <div class="top-filter-drawer__title">
                <strong>{{ filterTitle() }}</strong>
                <span>{{ summaryText() }}</span>
              </div>
              @if (hasActionButtons()) {
                <div class="top-filter-drawer__actions">
                  @if (hasApplyAction()) {
                    <button type="button" class="top-filter-drawer__action top-filter-drawer__action--apply" (click)="applyFilters()">
                      {{ t('shellFilter.apply', 'Apply') }}
                    </button>
                  }
                  @if (hasClearAction()) {
                    <button type="button" class="top-filter-drawer__action top-filter-drawer__action--clear" (click)="clearFilters()">
                      {{ t('shellFilter.clearAll', 'Clear All') }}
                    </button>
                  }
                </div>
              }
            </header>
            <section class="top-filter-drawer__fields">
              @for (field of drawer.fields(); track field.id) {
                <label class="top-filter-drawer__field" [class.top-filter-drawer__field--lg]="field.width === 'lg'" [class.top-filter-drawer__field--sm]="field.width === 'sm'" [attr.for]="'top-filter-drawer-' + field.id">
                  <span class="top-filter-drawer__label">{{ field.label }}</span>
                  @if ((field.type || 'select') === 'select') {
                    <select
                      class="top-filter-drawer__control"
                      [id]="'top-filter-drawer-' + field.id"
                      [name]="'top-filter-drawer-' + field.id"
                      [ngModel]="drawer.values()[field.id]"
                      [ngModelOptions]="{ standalone: true }"
                      [disabled]="!!field.disabled"
                      (ngModelChange)="setFilter(field.id, $event)"
                    >
                      @for (option of field.options || []; track option.value) {
                        <option [value]="option.value">{{ option.label }}</option>
                      }
                    </select>
                  } @else {
                    <input
                      class="top-filter-drawer__control"
                      [id]="'top-filter-drawer-' + field.id"
                      [name]="'top-filter-drawer-' + field.id"
                      [type]="inputType(field)"
                      [ngModel]="drawer.values()[field.id]"
                      [ngModelOptions]="{ standalone: true }"
                      [placeholder]="field.placeholder || ''"
                      [disabled]="!!field.disabled"
                      (ngModelChange)="setFilter(field.id, $event)"
                      (keyup.enter)="submitOnEnter()"
                    />
                  }
                </label>
              }
            </section>
          </section>
        </section>

        <button
          type="button"
          class="top-filter-drawer__tab"
          [class.top-filter-drawer__tab--active]="hasAppliedFilters()"
          aria-controls="top-filter-drawer-body"
          [attr.aria-expanded]="open()"
          [title]="tabText()"
          (click)="toggleDrawer()"
        >
          @if (showBadge()) {
            <span class="top-filter-drawer__badge">{{ drawer.appliedFilterCount() }}</span>
          }
          <span class="top-filter-drawer__tab-text">{{ tabText() }}</span>
        </button>
      </section>
    }
  `,
  styles: [
    `
      :host {
        display: block;
        font-family: Arial, Helvetica, sans-serif;
        letter-spacing: 0;
      }

      .top-filter-drawer {
        --top-filter-panel-height: 210px;
        position: fixed;
        top: var(--erp-topbar-main-height, var(--erp-topbar-height, 40px));
        right: 0;
        left: 0;
        z-index: 605;
        width: 100%;
        height: 0;
        min-height: 0;
        color: #000;
        pointer-events: none;
      }

      .top-filter-drawer--open {
        top: var(--erp-topbar-main-height, var(--erp-topbar-height, 40px));
      }

      .top-filter-drawer__panel {
        position: relative;
        z-index: 1;
        height: 0;
        overflow: hidden;
        background: #e8f8ff;
        box-shadow: none;
        transition: height 0.4s ease;
        pointer-events: auto;
      }

      .top-filter-drawer--open .top-filter-drawer__panel {
        height: var(--top-filter-panel-height);
        box-shadow: 0 3px 3px rgba(8, 8, 8, 0.25);
      }

      .top-filter-drawer__body {
        height: var(--top-filter-panel-height);
        padding: 12px 24px 16px;
        overflow-y: auto;
        background: #e8f8ff;
        border-bottom: 1px solid #a3a3a3;
      }

      .top-filter-drawer__heading {
        display: grid;
        grid-template-columns: minmax(0, 1fr) auto;
        align-items: center;
        gap: 12px;
        margin-bottom: 10px;
      }

      .top-filter-drawer__title {
        display: inline-flex;
        align-items: center;
        gap: 12px;
        min-width: 0;
      }

      .top-filter-drawer__heading strong {
        font-size: 14px;
      }

      .top-filter-drawer__heading span {
        color: #435466;
        font-size: 12px;
        font-weight: 700;
      }

      .top-filter-drawer__action {
        display: inline-flex;
        height: 34px;
        min-width: 96px;
        align-items: center;
        justify-content: center;
        padding: 0 14px;
        border: 0;
        border-radius: 3px;
        color: #fff;
        font: inherit;
        font-size: 14px;
        font-weight: 700;
        line-height: 1;
        white-space: nowrap;
        cursor: pointer;
      }

      .top-filter-drawer__actions {
        display: inline-flex;
        align-items: center;
        justify-content: flex-end;
        gap: 8px;
      }

      .top-filter-drawer__action:focus-visible {
        outline: 2px solid #fff;
        outline-offset: -2px;
      }

      .top-filter-drawer__action--apply {
        background: rgb(40, 124, 172);
      }

      .top-filter-drawer__action--clear {
        background: rgb(255, 31, 0);
      }

      .top-filter-drawer__fields {
        display: grid;
        grid-template-columns: repeat(6, minmax(150px, 1fr));
        gap: 12px 13px;
      }

      .top-filter-drawer__field {
        display: grid;
        min-width: 0;
        gap: 6px;
        font-size: 13px;
      }

      .top-filter-drawer__field--sm {
        grid-column: span 1;
      }

      .top-filter-drawer__field--lg {
        grid-column: span 1;
      }

      .top-filter-drawer__label {
        line-height: 1;
      }

      .top-filter-drawer__control {
        min-width: 0;
        width: 100%;
        height: 30px;
        padding: 3px 30px 3px 8px;
        border: 1px solid #c8d2d8;
        border-radius: 3px;
        background: #fff;
        color: #222;
        font: inherit;
      }

      .top-filter-drawer__control:focus {
        border-color: rgb(40, 124, 172);
        outline: 1px solid rgb(40, 124, 172);
      }

      .top-filter-drawer__tab {
        position: absolute;
        z-index: 2;
        top: calc(-1 * var(--erp-topbar-main-height, var(--erp-topbar-height, 40px)) + 4px);
        left: 50%;
        display: inline-flex;
        height: 38px;
        min-width: 120px;
        align-items: center;
        justify-content: center;
        gap: 7px;
        padding: 0 20px;
        color: #fff;
        font: inherit;
        font-size: 14px;
        font-weight: 700;
        background: #0c74b3;
        border: 5px solid #fff;
        border-radius: 5px;
        box-shadow: 0 0 0 1px rgba(0, 0, 0, 0.15);
        transform: translateX(-50%);
        cursor: pointer;
        pointer-events: auto;
        transition: background 0.18s ease, box-shadow 0.18s ease;
      }

      .top-filter-drawer__tab--active {
        background: #198754;
        box-shadow: 0 0 0 1px rgba(18, 107, 60, 0.28), 0 5px 12px rgba(25, 135, 84, 0.18);
      }

      .top-filter-drawer__tab:focus-visible {
        outline: 2px solid #111;
        outline-offset: 2px;
      }

      .top-filter-drawer--open .top-filter-drawer__tab {
        top: var(--top-filter-panel-height);
      }

      .top-filter-drawer__badge {
        display: inline-flex;
        width: 25px;
        height: 25px;
        align-items: center;
        justify-content: center;
        color: #198754;
        background: #fff;
        border-radius: 50%;
        font-weight: 700;
        line-height: 1;
      }

      .top-filter-drawer__tab-text {
        line-height: 1;
      }

      @media (min-width: 1200px) {
        .top-filter-drawer {
          --top-filter-panel-height: 210px;
        }
      }

      @media (min-width: 761px) and (max-width: 1199px) {
        .top-filter-drawer {
          --top-filter-panel-height: 230px;
        }

        .top-filter-drawer__body {
          padding: 14px 18px 16px;
        }
      }

      @media (max-width: 760px) {
        .top-filter-drawer {
          --top-filter-panel-height: min(320px, calc(100dvh - var(--erp-topbar-height, 40px) - 28px));
        }

        .top-filter-drawer__body {
          padding: 24px 16px;
        }

        .top-filter-drawer__heading {
          grid-template-columns: 1fr;
        }

        .top-filter-drawer__actions {
          justify-content: flex-start;
        }

        .top-filter-drawer__fields {
          grid-template-columns: 1fr;
        }

        .top-filter-drawer__field,
        .top-filter-drawer__field--lg,
        .top-filter-drawer__field--sm {
          grid-column: auto;
        }
      }

      @media (min-width: 761px) and (max-width: 1180px) {
        .top-filter-drawer__fields {
          grid-template-columns: repeat(3, minmax(150px, 1fr));
        }
      }

      @media (max-width: 460px) {
        .top-filter-drawer__tab {
          min-width: 104px;
          padding: 0 12px;
        }
      }

      @media (max-width: 360px) {
        .top-filter-drawer__tab {
          min-width: 98px;
          gap: 5px;
          padding: 0 10px;
        }

        .top-filter-drawer__badge {
          width: 23px;
          height: 23px;
        }
      }

      @media (max-height: 420px) {
        .top-filter-drawer {
          --top-filter-panel-height: min(210px, calc(100dvh - var(--erp-topbar-height, 40px)));
        }

        .top-filter-drawer--open .top-filter-drawer__panel {
          height: var(--top-filter-panel-height);
        }

        .top-filter-drawer__body {
          height: var(--top-filter-panel-height);
        }

        .top-filter-drawer--open .top-filter-drawer__tab {
          top: var(--top-filter-panel-height);
        }
      }

      @media (max-width: 760px) and (max-height: 420px) {
        .top-filter-drawer {
          --top-filter-panel-height: min(250px, calc(100dvh - var(--erp-topbar-height, 40px)));
        }

        .top-filter-drawer--open .top-filter-drawer__panel {
          height: var(--top-filter-panel-height);
        }

        .top-filter-drawer__body {
          height: var(--top-filter-panel-height);
        }

        .top-filter-drawer--open .top-filter-drawer__tab {
          top: var(--top-filter-panel-height);
        }
      }
    `,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellTopFilterDrawerComponent {
  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly translations = inject(TranslationService);
  readonly drawer = inject(ShellTopFilterDrawerService);
  readonly openChange = output<boolean>();
  readonly applied = output<ShellTopFilterValues>();
  readonly cleared = output<ShellTopFilterValues>();
  readonly open = signal(false);

  constructor() {
    effect(() => {
      if (!this.drawer.fields().length && this.open()) {
        this.setOpen(false);
      }
    });
  }

  @HostListener('document:click', ['$event'])
  applyAndCloseOnOutsideClick(event: MouseEvent): void {
    if (!this.open() || this.host.nativeElement.contains(event.target as Node | null)) {
      return;
    }

    this.applyAndClose();
  }

  toggleDrawer(): void {
    if (this.open()) {
      this.applyAndClose();
      return;
    }

    this.setOpen(true);
  }

  setFilter(fieldId: string, value: string): void {
    this.drawer.setFilter(fieldId, value);
  }

  applyFilters(): void {
    this.applied.emit(this.drawer.applyFilters());
  }

  clearFilters(): void {
    const nextValues = this.drawer.clearFilters();
    this.applied.emit(nextValues);
    this.cleared.emit(nextValues);
  }

  inputType(field: ShellTopFilterField): string {
    return field.type === 'date' ? 'date' : field.type === 'search' ? 'search' : 'text';
  }

  hasApplyAction(): boolean {
    return typeof this.drawer.config().apply === 'function';
  }

  hasClearAction(): boolean {
    return typeof this.drawer.config().clear === 'function';
  }

  hasActionButtons(): boolean {
    return this.hasApplyAction() || this.hasClearAction();
  }

  filterTitle(): string {
    return this.drawer.config().title || this.t('shellFilter.title', 'Filters');
  }

  summaryText(): string {
    return this.drawer.config().summaryText || this.defaultSummaryText();
  }

  defaultSummaryText(): string {
    const count = this.drawer.fields().length;
    return this.t(
      count === 1 ? 'shellFilter.summaryOne' : 'shellFilter.summaryMany',
      count === 1 ? '{count} field' : '{count} fields',
      { count }
    );
  }

  submitOnEnter(): void {
    if (this.hasApplyAction()) {
      this.applyFilters();
    }
  }

  showBadge(): boolean {
    return this.drawer.appliedFilterCount() > 0;
  }

  tabText(): string {
    return this.drawer.config().tabLabel || this.t('shellFilter.tab', 'Filter');
  }

  hasAppliedFilters(): boolean {
    return this.drawer.appliedFilterCount() > 0;
  }

  t(key: string, defaultValue: string, params?: Record<string, string | number>): string {
    return this.translations.translateOrDefault(key, defaultValue, params);
  }

  private setOpen(open: boolean): void {
    this.open.set(open);
    this.openChange.emit(open);
  }

  private applyAndClose(): void {
    this.applied.emit(this.drawer.applyFilters());
    this.setOpen(false);
  }
}
