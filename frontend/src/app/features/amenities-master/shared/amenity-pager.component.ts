import { Component, EventEmitter, Input, Output } from '@angular/core';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

export interface AmenityPageEvent {
  pageIndex: number;
  pageSize: number;
}

@Component({
  selector: 'app-amenity-pager',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <footer class="amenity-pager" [attr.aria-label]="'common.tablePagination' | t">
      <label class="amenity-page-size">
        <span>{{ 'common.itemsPerPage' | t }}</span>
        <select [value]="pageSize" (change)="changePageSize($event)">
          @for (option of pageSizeOptions; track option) {
            <option [value]="option">{{ option }}</option>
          }
        </select>
      </label>

      <span class="amenity-page-range">{{ startItem }} - {{ endItem }} {{ 'common.of' | t }} {{ length }}</span>

      <section class="amenity-page-actions" [attr.aria-label]="'common.pageNavigation' | t">
        <button class="amenity-page-button" type="button" [disabled]="!canPrevious" (click)="goPrevious()">{{ 'common.previous' | t }}</button>
        <button class="amenity-page-button" type="button" [disabled]="!canNext" (click)="goNext()">{{ 'common.next' | t }}</button>
      </section>
    </footer>
  `,
})
export class AmenityPagerComponent {
  @Input() length = 0;
  @Input() pageIndex = 0;
  @Input() pageSize = 8;
  @Input() pageSizeOptions: number[] = [8, 20, 50, 100];
  @Output() page = new EventEmitter<AmenityPageEvent>();

  get startItem() {
    return this.length === 0 ? 0 : this.pageIndex * this.pageSize + 1;
  }

  get endItem() {
    return Math.min(this.length, (this.pageIndex + 1) * this.pageSize);
  }

  get canPrevious() {
    return this.pageIndex > 0;
  }

  get canNext() {
    return this.endItem < this.length;
  }

  goPrevious() {
    if (!this.canPrevious) return;
    this.page.emit({ pageIndex: this.pageIndex - 1, pageSize: this.pageSize });
  }

  goNext() {
    if (!this.canNext) return;
    this.page.emit({ pageIndex: this.pageIndex + 1, pageSize: this.pageSize });
  }

  changePageSize(event: Event) {
    const nextPageSize = Number((event.target as HTMLSelectElement).value) || 8;
    const firstVisibleItemIndex = this.pageIndex * this.pageSize;
    const nextPageIndex = Math.floor(firstVisibleItemIndex / nextPageSize);
    this.page.emit({ pageIndex: nextPageIndex, pageSize: nextPageSize });
  }
}
