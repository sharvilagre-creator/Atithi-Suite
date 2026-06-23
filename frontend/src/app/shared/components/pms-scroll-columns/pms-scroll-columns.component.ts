import { Component, ElementRef, Input, inject } from '@angular/core';

@Component({
  selector: 'app-pms-scroll-columns',
  standalone: true,
  template: `
    <section class="pms-column-strip" [attr.aria-label]="title + ' column controls'">
      <button type="button" class="pms-scroll-button" [attr.aria-label]="'Scroll ' + title + ' columns left'" (click)="scrollColumns('left')">
        <span class="pms-scroll-icon" aria-hidden="true">&laquo;</span>
        <span class="pms-scroll-text">Scroll Columns</span>
      </button>
      <div class="pms-column-strip-title">{{ title }}</div>
      <button type="button" class="pms-scroll-button" [attr.aria-label]="'Scroll ' + title + ' columns right'" (click)="scrollColumns('right')">
        <span class="pms-scroll-text">Scroll Columns</span>
        <span class="pms-scroll-icon" aria-hidden="true">&raquo;</span>
      </button>
    </section>
  `,
  styles: [`
    :host {
      display: block;
    }

    .pms-column-strip {
      display: flex;
      min-height: 38px;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      padding: 3px 5px;
      border-bottom: 1px solid #aeb4b8;
      background: #f7f7f7;
    }

    .pms-scroll-button {
      display: inline-flex;
      width: 124px;
      height: 32px;
      align-items: center;
      justify-content: center;
      gap: 5px;
      padding: 0 9px;
      border: 1px solid #8cc7eb;
      border-radius: 4px;
      background: #e8f5fc;
      color: #005f92;
      cursor: pointer;
      font: inherit;
      font-weight: 700;
      line-height: 1;
      white-space: nowrap;
    }

    .pms-scroll-button:hover,
    .pms-scroll-button:focus-visible {
      border-color: #4ba5d8;
      background: #d9f0fb;
      outline: 2px solid #bfe6f8;
      outline-offset: 1px;
    }

    .pms-scroll-icon {
      display: inline-flex;
      align-items: center;
      color: #0088c9;
      font-size: 25px;
      font-weight: 700;
      line-height: 1;
    }

    .pms-scroll-text {
      display: inline-flex;
      align-items: center;
      font-size: 11px;
      line-height: 1;
    }

    .pms-column-strip-title {
      flex: 1 1 auto;
      min-width: 0;
      color: #005a8f;
      font-size: 16px;
      font-weight: 500;
      text-align: center;
    }

    @media (max-width: 820px) {
      .pms-column-strip {
        flex-wrap: wrap;
        justify-content: center;
        padding-bottom: 6px;
      }

      .pms-column-strip-title {
        order: -1;
        width: 100%;
      }

      .pms-scroll-button {
        width: min(164px, calc(50% - 8px));
      }
    }
  `],
})
export class PmsScrollColumnsComponent {
  private readonly elementRef = inject<ElementRef<HTMLElement>>(ElementRef);

  @Input() title = 'List';

  scrollColumns(direction: 'left' | 'right') {
    const host = this.findScrollHost();
    if (!host) {
      return;
    }

    const distance = Math.max(320, Math.floor(host.clientWidth * 0.72));
    host.scrollBy({
      left: direction === 'left' ? -distance : distance,
      behavior: 'smooth',
    });
  }

  private findScrollHost() {
    const table = this.findTable();
    let element = table?.parentElement ?? null;

    while (element) {
      const overflowX = getComputedStyle(element).overflowX;
      if ((overflowX === 'auto' || overflowX === 'scroll' || overflowX === 'overlay') && element.scrollWidth > element.clientWidth + 4) {
        return element;
      }
      element = element.parentElement;
    }

    return null;
  }

  private findTable() {
    const host = this.elementRef.nativeElement;
    const scope = host.parentElement ?? host;
    const tables = Array.from(scope.querySelectorAll('table')) as HTMLTableElement[];
    return tables.find(table => Boolean(host.compareDocumentPosition(table) & Node.DOCUMENT_POSITION_FOLLOWING)) ?? null;
  }
}
