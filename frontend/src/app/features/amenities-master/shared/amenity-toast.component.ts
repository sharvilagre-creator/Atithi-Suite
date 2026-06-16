import { Component, EventEmitter, Input, Output } from '@angular/core';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

export type AmenityToastType = 'success' | 'error';

@Component({
  selector: 'app-amenity-toast',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <section class="amenity-toast" [class.error]="type === 'error'" role="status" aria-live="polite">
      <span>{{ message }}</span>
      <button class="amenity-toast-close" type="button" [attr.aria-label]="'amenitiesMaster.closeMessage' | t" (click)="close.emit()">{{ 'common.close' | t }}</button>
    </section>
  `,
})
export class AmenityToastComponent {
  @Input({ required: true }) message = '';
  @Input() type: AmenityToastType = 'success';
  @Output() close = new EventEmitter<void>();
}
