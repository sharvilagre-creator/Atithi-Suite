import { ChangeDetectionStrategy, Component, EventEmitter, HostListener, Input, Output } from '@angular/core';

@Component({
  selector: 'app-common-drawer',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (open) {
      <button
        type="button"
        class="common-drawer-overlay"
        [class.common-drawer-overlay--top-layer]="layer === 'top'"
        [style.--drawer-top]="topOffset"
        [attr.aria-label]="closeLabel"
        (click)="close()"
      ></button>
    }

    <section
      class="common-drawer"
      [class.common-drawer--expanded]="open"
      [class.common-drawer--collapsed]="!open"
      [class.common-drawer--top-layer]="layer === 'top'"
      [style.--drawer-width]="width"
      [style.--drawer-top]="topOffset"
      [attr.aria-hidden]="!open"
      [attr.aria-label]="ariaLabel || title"
      [attr.inert]="open ? null : ''"
      role="dialog"
      aria-modal="true"
    >
      <span class="common-drawer__shadow" aria-hidden="true"></span>
      <section class="common-drawer__content">
        <header class="common-drawer__header">
          <div>
            <h2>{{ title }}</h2>
            @if (subtitle) {
              <span>{{ subtitle }}</span>
            }
          </div>
          <button type="button" class="common-drawer__close" [attr.aria-label]="closeLabel" (click)="close()">
            &times;
          </button>
        </header>

        <button type="button" class="common-drawer__back" [attr.aria-label]="closeLabel" (click)="close()"></button>

        <section class="common-drawer__toolbar">
          <ng-content select="[drawer-actions]"></ng-content>
          @if (showPrimaryAction) {
            <button type="button" class="common-drawer__primary" [disabled]="primaryActionDisabled" (click)="primaryAction.emit()">
              {{ primaryActionLabel }}
            </button>
          }
        </section>

        <section class="common-drawer__body">
          <ng-content></ng-content>
        </section>
      </section>
    </section>
  `,
  styles: [`
    :host {
      font: 12px Arial, Helvetica, sans-serif;
      letter-spacing: 0;
    }

    .common-drawer-overlay {
      position: fixed;
      top: var(--drawer-top, var(--erp-topbar-height, 40px));
      right: 0;
      bottom: 0;
      left: 0;
      z-index: 950;
      padding: 0;
      background: rgba(0, 0, 0, 0.18);
      border: 0;
      cursor: default;
      animation: common-drawer-overlay-in 180ms ease-out both;
    }

    .common-drawer-overlay--top-layer {
      z-index: 1050;
      background: rgba(0, 0, 0, 0.24);
    }

    .common-drawer {
      position: fixed;
      top: var(--drawer-top, var(--erp-topbar-height, 40px));
      right: 0;
      bottom: 0;
      z-index: 1000;
      width: var(--drawer-width, min(828px, calc(100vw - 66px)));
      max-width: calc(100vw - 44px);
      color: #111;
      transform: translateX(calc(100% + 48px));
      transition: transform 220ms cubic-bezier(0.2, 0.8, 0.2, 1);
      will-change: transform;
    }

    .common-drawer--top-layer {
      z-index: 1100;
    }

    .common-drawer--expanded {
      transform: translateX(0);
      animation: common-drawer-slide-in 240ms cubic-bezier(0.2, 0.8, 0.2, 1) both;
    }

    .common-drawer--collapsed {
      transform: translateX(calc(100% + 48px));
    }

    .common-drawer__shadow {
      position: absolute;
      top: 0;
      bottom: 0;
      left: -7px;
      width: 7px;
      background: rgba(0, 0, 0, 0.24);
    }

    .common-drawer__content {
      display: flex;
      height: 100%;
      flex-direction: column;
      background: #fff;
      border: 1px solid #999;
      box-shadow: -2px 0 6px rgba(0, 0, 0, 0.24);
    }

    .common-drawer__header {
      position: relative;
      display: flex;
      min-height: 50px;
      align-items: center;
      padding: 7px 52px 7px 12px;
      color: #111;
      background: #fff;
      border-bottom: 1px solid #c8c8c8;
    }

    .common-drawer__header div {
      display: grid;
      gap: 2px;
      min-width: 0;
    }

    .common-drawer__header h2 {
      margin: 0;
      overflow: hidden;
      color: #142033;
      font-size: 22px;
      font-weight: 400;
      line-height: 30px;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .common-drawer__header span {
      overflow: hidden;
      color: #5d6b7d;
      font-size: 12px;
      font-weight: 700;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .common-drawer__close,
    .common-drawer__back {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      padding: 0;
      color: #006496;
      font: inherit;
      background: transparent;
      border: 1px solid transparent;
      cursor: pointer;
    }

    .common-drawer__close {
      position: absolute;
      top: 4px;
      right: 0;
      width: 44px;
      height: 42px;
      border-left-color: #c8c8c8;
      font-size: 42px;
      line-height: 1;
    }

    .common-drawer__back {
      position: absolute;
      top: 52px;
      left: -43px;
      width: 36px;
      height: 92px;
      color: #fff;
      background: #064a66;
      border-color: #fff;
      border-radius: 4px;
      box-shadow: -1px 0 4px rgba(0, 0, 0, 0.32);
    }

    .common-drawer__back::before {
      width: 0;
      height: 0;
      content: "";
      border-top: 10px solid transparent;
      border-bottom: 10px solid transparent;
      border-left: 13px solid #fff;
    }

    .common-drawer__close:hover,
    .common-drawer__close:focus-visible {
      color: #000;
      background: #e6f2f9;
      border-color: #287cac;
      outline: 0;
    }

    .common-drawer__back:hover,
    .common-drawer__back:focus-visible {
      background: #075675;
      border-color: #fff;
      outline: 0;
    }

    .common-drawer__toolbar {
      display: flex;
      min-height: 54px;
      align-items: center;
      justify-content: flex-end;
      gap: 6px;
      padding: 8px;
      background: #fff;
      border-bottom: 1px solid #c8c8c8;
    }

    .common-drawer__primary,
    .common-drawer__toolbar ::ng-deep button {
      min-width: 52px;
      min-height: 38px;
      padding: 4px 14px;
      color: #0f5f88;
      font: inherit;
      font-weight: 700;
      background: #eef5f9;
      border: 1px solid #c8d8e0;
      border-radius: 3px;
      cursor: pointer;
    }

    .common-drawer__primary:hover:not(:disabled),
    .common-drawer__primary:focus-visible,
    .common-drawer__toolbar ::ng-deep button:hover:not(:disabled),
    .common-drawer__toolbar ::ng-deep button:focus-visible {
      color: #fff;
      background: #006da3;
      outline: 2px solid #9ed2ee;
      outline-offset: 1px;
    }

    .common-drawer__primary:disabled,
    .common-drawer__toolbar ::ng-deep button:disabled {
      color: #9abbd0;
      background: #f7fbfd;
      border-color: #d7e5ec;
      cursor: default;
    }

    .common-drawer__body {
      min-height: 0;
      flex: 1;
      overflow: auto;
      margin: 6px;
      padding: 12px;
      background: #f1f4f7;
      border: 1px solid #a9a9a9;
      border-radius: 3px;
    }

    @keyframes common-drawer-slide-in {
      from {
        transform: translateX(calc(100% + 48px));
      }

      to {
        transform: translateX(0);
      }
    }

    @keyframes common-drawer-overlay-in {
      from {
        opacity: 0;
      }

      to {
        opacity: 1;
      }
    }

    @media (prefers-reduced-motion: reduce) {
      .common-drawer,
      .common-drawer-overlay {
        transition: none;
        animation: none;
      }
    }

    @media (min-width: 1200px) {
      .common-drawer {
        width: min(var(--drawer-width, 828px), calc(100vw - 72px));
        max-width: calc(100vw - 72px);
      }
    }

    @media (min-width: 768px) and (max-width: 1199px) {
      .common-drawer {
        width: min(var(--drawer-width, 720px), calc(100vw - 56px));
        max-width: calc(100vw - 56px);
      }

      .common-drawer__body {
        margin: 5px;
        padding: 10px;
      }
    }

    @media (max-width: 767px) {
      .common-drawer {
        left: 0;
        width: 100vw;
        max-width: 100vw;
      }

      .common-drawer__back {
        display: none;
      }

      .common-drawer__header {
        min-height: 46px;
        padding: 7px 46px 7px 10px;
      }

      .common-drawer__header h2 {
        font-size: 18px;
        line-height: 24px;
      }

      .common-drawer__toolbar {
        min-height: auto;
        flex-wrap: wrap;
        align-items: stretch;
        justify-content: flex-start;
        padding: 7px;
      }

      .common-drawer__primary,
      .common-drawer__toolbar ::ng-deep button {
        flex: 1 1 140px;
        min-height: 36px;
      }

      .common-drawer__body {
        margin: 0;
        padding: 10px;
        border-right: 0;
        border-left: 0;
        border-radius: 0;
      }
    }

    @media (max-width: 420px) {
      .common-drawer__toolbar {
        display: grid;
        grid-template-columns: 1fr;
      }

      .common-drawer__primary,
      .common-drawer__toolbar ::ng-deep button {
        width: 100%;
      }
    }
  `],
})
export class CommonDrawerComponent {
  @Input() open = false;
  @Input() title = 'Drawer';
  @Input() subtitle = '';
  @Input() ariaLabel = '';
  @Input() closeLabel = 'Close';
  @Input() primaryActionLabel = 'Get';
  @Input() primaryActionDisabled = false;
  @Input() showPrimaryAction = true;
  @Input() width = 'min(828px, calc(100vw - 66px))';
  @Input() topOffset = 'var(--erp-topbar-height, 40px)';
  @Input() layer: 'default' | 'top' = 'default';

  @Output() closed = new EventEmitter<void>();
  @Output() primaryAction = new EventEmitter<void>();

  @HostListener('document:keydown.escape')
  handleEscape(): void {
    if (this.open) {
      this.close();
    }
  }

  close(): void {
    this.closed.emit();
  }
}
