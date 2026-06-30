import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { TranslationService } from '../../core/services/translation.service';

@Component({
  selector: 'app-walk-in-booking-ribbon',
  standalone: true,
  templateUrl: './walk-in-booking-ribbon.component.html',
  styleUrls: ['./walk-in-booking-ribbon.component.css'],
})
export class WalkInBookingRibbonComponent {
  private readonly translations = inject(TranslationService);

  @Input() ribbonCollapsed = false;
  @Input() isLoading = false;
  @Input() readyForCheckIn = false;
  @Input() summaryPanelOpen = false;
  @Input() summaryLabel = '';

  @Output() exit = new EventEmitter<void>();
  @Output() saveReservation = new EventEmitter<void>();
  @Output() checkInNow = new EventEmitter<void>();
  @Output() summaryToggle = new EventEmitter<void>();
  @Output() ribbonToggle = new EventEmitter<void>();

  t(key: string, fallback: string): string {
    return this.translations.translateOrDefault(key, fallback);
  }
}
