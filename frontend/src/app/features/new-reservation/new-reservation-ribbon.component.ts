import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { TranslationService } from '../../core/services/translation.service';

@Component({
  selector: 'app-new-reservation-ribbon',
  standalone: true,
  templateUrl: './new-reservation-ribbon.component.html',
  styleUrls: ['./new-reservation-ribbon.component.css'],
})
export class NewReservationRibbonComponent {
  private readonly translations = inject(TranslationService);

  @Input() createdReservation = false;
  @Input() ribbonCollapsed = false;
  @Input() isLoading = false;

  @Output() startNew = new EventEmitter<void>();
  @Output() openBookings = new EventEmitter<void>();
  @Output() exit = new EventEmitter<void>();
  @Output() saveDraft = new EventEmitter<void>();
  @Output() ribbonToggle = new EventEmitter<void>();

  t(key: string, fallback: string): string {
    return this.translations.translateOrDefault(key, fallback);
  }
}
