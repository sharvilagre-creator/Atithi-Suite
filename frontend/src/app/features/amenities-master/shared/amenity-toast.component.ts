import { Component, EventEmitter, Input, Output } from '@angular/core';

export type AmenityToastType = 'success' | 'error';

@Component({
  selector: 'app-amenity-toast',
  standalone: true,
  template: `
    <section class="amenity-toast" [class.error]="type === 'error'" role="status" aria-live="polite">
      <span>{{ message }}</span>
      <button class="amenity-toast-close" type="button" aria-label="Close message" (click)="close.emit()">Close</button>
    </section>
  `,
})
export class AmenityToastComponent {
  @Input({ required: true }) message = '';
  @Input() type: AmenityToastType = 'success';
  @Output() close = new EventEmitter<void>();
}
