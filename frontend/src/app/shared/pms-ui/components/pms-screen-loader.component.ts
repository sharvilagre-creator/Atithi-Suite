import { Component, Input } from '@angular/core';

export type PmsScreenLoaderMode = 'overlay' | 'inline';

@Component({
  selector: 'app-pms-screen-loader',
  standalone: true,
  template: `
    <section
      class="pms-screen-loader"
      [class.pms-screen-loader--inline]="mode === 'inline'"
      role="status"
      aria-live="polite"
      aria-busy="true"
      [attr.aria-label]="ariaLabel || message"
    >
      <div class="pms-screen-loader-panel">
        <div class="pms-screen-loader-mark" aria-hidden="true">
          <span></span>
          <span></span>
          <span></span>
        </div>
        <strong>{{ message }}</strong>
        @if (subtext) {
          <small>{{ subtext }}</small>
        }
      </div>
    </section>
  `,
  styles: [`
    :host {
      display: contents;
    }

    .pms-screen-loader {
      position: absolute;
      inset: 0;
      z-index: 900;
      display: grid;
      place-items: center;
      padding: 24px;
      background: rgba(244, 244, 244, 0.76);
      backdrop-filter: blur(3px);
    }

    .pms-screen-loader--inline {
      position: relative;
      inset: auto;
      z-index: 1;
      min-height: 220px;
      background: #f4f4f4;
      backdrop-filter: none;
    }

    .pms-screen-loader-panel {
      box-sizing: border-box;
      display: grid;
      width: min(360px, 100%);
      justify-items: center;
      gap: 10px;
      border: 1px solid #b8c0c5;
      border-top: 4px solid #007ac3;
      border-radius: 6px;
      background: #fff;
      box-shadow: 0 18px 42px rgba(15, 31, 51, 0.24);
      padding: 26px 24px 22px;
      color: #111;
      text-align: center;
    }

    .pms-screen-loader-mark {
      display: inline-flex;
      align-items: end;
      justify-content: center;
      gap: 5px;
      width: 54px;
      height: 38px;
      margin-bottom: 2px;
    }

    .pms-screen-loader-mark span {
      display: block;
      width: 10px;
      border: 1px solid #005a8f;
      border-radius: 2px 2px 0 0;
      background: linear-gradient(180deg, #dff2fa 0%, #007ac3 100%);
      animation: pms-screen-loader-rise 840ms ease-in-out infinite;
    }

    .pms-screen-loader-mark span:nth-child(1) {
      height: 20px;
    }

    .pms-screen-loader-mark span:nth-child(2) {
      height: 31px;
      animation-delay: 120ms;
    }

    .pms-screen-loader-mark span:nth-child(3) {
      height: 24px;
      animation-delay: 240ms;
    }

    .pms-screen-loader-panel strong {
      color: #005a8f;
      font-size: 15px;
      font-weight: 850;
    }

    .pms-screen-loader-panel small {
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 800;
    }

    @keyframes pms-screen-loader-rise {
      0%, 100% {
        transform: scaleY(0.72);
        opacity: 0.64;
      }

      48% {
        transform: scaleY(1);
        opacity: 1;
      }
    }
  `],
})
export class PmsScreenLoaderComponent {
  @Input() message = 'Please wait ... screen is loading';
  @Input() subtext = 'Preparing your screen and data.';
  @Input() ariaLabel = '';
  @Input() mode: PmsScreenLoaderMode = 'overlay';
}
