import { ChangeDetectionStrategy, Component, EventEmitter, Input, Output } from '@angular/core';

export type MetroProgressStepStatus = 'complete' | 'current' | 'upcoming' | 'blocked' | 'error';

export interface MetroProgressStep {
  id: string;
  label: string;
  shortLabel?: string;
  status?: MetroProgressStepStatus;
  disabled?: boolean;
  ariaLabel?: string;
}

@Component({
  selector: 'app-metro-step-progress',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nav class="metro-progress" [attr.aria-label]="ariaLabel">
      <ol class="metro-progress__route" [style.min-width]="routeMinWidth">
        @for (step of steps; track step.id) {
          <li
            class="metro-progress__station"
            [class.is-complete]="stepStatus(step, $index) === 'complete'"
            [class.is-current]="stepStatus(step, $index) === 'current'"
            [class.is-upcoming]="stepStatus(step, $index) === 'upcoming'"
            [class.is-blocked]="stepStatus(step, $index) === 'blocked'"
            [class.is-error]="stepStatus(step, $index) === 'error'"
            [class.is-disabled]="step.disabled"
          >
            <button
              type="button"
              class="metro-progress__button"
              [disabled]="step.disabled"
              [attr.aria-current]="stepStatus(step, $index) === 'current' ? 'step' : null"
              [attr.aria-label]="step.ariaLabel || step.label"
              (click)="selectStep($index, step)"
            >
              <span class="metro-progress__label">{{ step.shortLabel || step.label }}</span>
              <span class="metro-progress__marker" aria-hidden="true">
                <span>{{ $index + 1 }}</span>
              </span>
            </button>
          </li>
        }
      </ol>
    </nav>
  `,
  styles: [`
    :host {
      display: block;
      min-width: 0;
      color: #13273d;
      font: 12px Arial, Helvetica, sans-serif;
      letter-spacing: 0;
    }

    .metro-progress {
      overflow-x: auto;
      overflow-y: hidden;
      border: 1px solid #bec8d0;
      background:
        linear-gradient(180deg, #f8fbfd 0, #edf4f8 100%);
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.94), 0 1px 2px rgba(18, 38, 58, 0.08);
      scrollbar-width: thin;
      touch-action: pan-x;
    }

    .metro-progress__route {
      position: relative;
      display: grid;
      grid-auto-columns: minmax(150px, 1fr);
      grid-auto-flow: column;
      align-items: center;
      min-height: 118px;
      margin: 0;
      padding: 14px 24px 16px;
      list-style: none;
    }

    .metro-progress__station {
      position: relative;
      min-width: 0;
      height: 88px;
    }

    .metro-progress__station::after {
      position: absolute;
      top: 47px;
      left: 50%;
      z-index: 0;
      width: 100%;
      height: 12px;
      content: "";
      background: #efb34b;
      border-radius: 999px;
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.36), 0 1px 2px rgba(31, 47, 64, 0.18);
    }

    .metro-progress__station.is-complete::after {
      background: #6e879d;
    }

    .metro-progress__station.is-current::after {
      background: #efb34b;
    }

    .metro-progress__station.is-blocked::after {
      background: #c5d0db;
    }

    .metro-progress__station.is-error::after {
      background: #efb34b;
    }

    .metro-progress__station::before {
      position: absolute;
      top: 47px;
      right: -13px;
      z-index: 2;
      display: flex;
      width: 30px;
      height: 12px;
      align-items: center;
      justify-content: center;
      color: rgba(255, 255, 255, 0.94);
      content: ">>";
      font-size: 18px;
      font-weight: 900;
      line-height: 1;
      text-align: center;
      text-shadow: 0 1px 1px rgba(25, 45, 64, 0.16);
    }

    .metro-progress__station:last-child::before,
    .metro-progress__station:last-child::after {
      display: none;
    }

    .metro-progress__button {
      position: absolute;
      inset: 0;
      z-index: 1;
      display: block;
      width: 100%;
      min-height: 0;
      padding: 0;
      color: inherit;
      font: inherit;
      text-align: center;
      background: transparent;
      border: 0;
      cursor: pointer;
    }

    .metro-progress__button:focus-visible {
      outline: 2px solid #0b78a7;
      outline-offset: -2px;
    }

    .metro-progress__button:disabled {
      cursor: default;
    }

    .metro-progress__marker {
      position: absolute;
      top: 36px;
      left: 50%;
      display: inline-flex;
      width: 34px;
      height: 34px;
      align-items: center;
      justify-content: center;
      color: #fff;
      background: #11b875;
      border: 4px solid #69d6a7;
      border-radius: 50%;
      box-shadow: 0 1px 4px rgba(15, 34, 52, 0.28);
      transform: translateX(-50%);
    }

    .metro-progress__marker span {
      display: inline-flex;
      width: 16px;
      height: 16px;
      align-items: center;
      justify-content: center;
      overflow: hidden;
      font-size: 10px;
      font-weight: 900;
      line-height: 1;
    }

    .metro-progress__station.is-complete .metro-progress__marker {
      background: #7893a9;
      border-color: #b6c9d8;
    }

    .metro-progress__station.is-current .metro-progress__marker {
      top: 33px;
      width: 40px;
      height: 40px;
      color: #fff;
      background: #d45462;
      border-color: #e9a3ab;
      box-shadow: 0 0 0 3px rgba(212, 84, 98, 0.12), 0 1px 4px rgba(15, 34, 52, 0.32);
    }

    .metro-progress__station.is-blocked .metro-progress__marker {
      color: #607184;
      background: #d9e1e8;
      border-color: #edf3f7;
      box-shadow: 0 1px 2px rgba(15, 34, 52, 0.12);
    }

    .metro-progress__station.is-error .metro-progress__marker {
      top: 33px;
      width: 40px;
      height: 40px;
      color: #fff;
      background: #c94454;
      border-color: #f0a4ad;
      box-shadow: 0 0 0 3px rgba(201, 68, 84, 0.14), 0 1px 4px rgba(15, 34, 52, 0.32);
    }

    .metro-progress__label {
      position: absolute;
      left: 50%;
      width: min(152px, calc(100% - 12px));
      color: #263a50;
      font-size: 13px;
      font-weight: 900;
      line-height: 1.15;
      overflow-wrap: anywhere;
      text-align: center;
      transform: translateX(-50%);
    }

    .metro-progress__station:nth-child(odd) .metro-progress__label {
      top: 0;
    }

    .metro-progress__station:nth-child(even) .metro-progress__label {
      bottom: 0;
    }

    .metro-progress__station.is-complete .metro-progress__label {
      color: #536b80;
    }

    .metro-progress__station.is-current .metro-progress__label {
      color: #c94454;
      font-weight: 900;
    }

    .metro-progress__station.is-blocked .metro-progress__label {
      color: #8191a0;
    }

    .metro-progress__station.is-error .metro-progress__label {
      color: #b53646;
      font-weight: 900;
    }

    @media (max-width: 900px) {
      .metro-progress__route {
        grid-auto-columns: minmax(128px, 1fr);
        padding-right: 14px;
        padding-left: 14px;
      }

      .metro-progress__label {
        width: min(126px, calc(100% - 8px));
        font-size: 12px;
      }
    }

    @media (max-width: 640px) {
      .metro-progress {
        border-right: 0;
        border-left: 0;
      }

      .metro-progress__route {
        grid-auto-columns: 126px;
        min-height: 112px;
        padding: 13px 12px 14px;
        scroll-snap-type: x proximity;
      }

      .metro-progress__station {
        height: 84px;
        scroll-snap-align: center;
      }

      .metro-progress__station::after {
        top: 45px;
        height: 10px;
      }

      .metro-progress__station::before {
        top: 45px;
        right: -12px;
        width: 26px;
        height: 10px;
        font-size: 18px;
      }

      .metro-progress__marker {
        top: 36px;
        width: 29px;
        height: 29px;
      }

      .metro-progress__station.is-current .metro-progress__marker {
        top: 33px;
        width: 35px;
        height: 35px;
      }

      .metro-progress__station.is-error .metro-progress__marker {
        top: 33px;
        width: 35px;
        height: 35px;
      }
    }
  `],
})
export class MetroStepProgressComponent {
  @Input() steps: readonly MetroProgressStep[] = [];
  @Input() activeIndex = 0;
  @Input() ariaLabel = 'Progress';

  @Output() stepSelected = new EventEmitter<number>();

  get routeMinWidth(): string {
    return `${Math.max(this.steps.length * 150, 720)}px`;
  }

  stepStatus(step: MetroProgressStep, index: number): MetroProgressStepStatus {
    if (step.status) {
      return step.status;
    }
    if (index < this.activeIndex) {
      return 'complete';
    }
    if (index === this.activeIndex) {
      return 'current';
    }
    return 'upcoming';
  }

  selectStep(index: number, step: MetroProgressStep): void {
    if (step.disabled) {
      return;
    }
    this.stepSelected.emit(index);
  }
}
