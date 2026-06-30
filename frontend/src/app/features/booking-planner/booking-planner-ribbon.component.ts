import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import type { BookingPlannerView } from '../../core/models/booking-planner.model';
import { TranslationService } from '../../core/services/translation.service';

type PlannerRibbonTab = 'front-office' | 'booking-planner';
type RackQuickActionType = 'walk-in' | 'reservation';

interface PlannerViewOption {
  key: BookingPlannerView;
  label: string;
}

interface PlannerOverlaySettings {
  includeHolidays: boolean;
  includeSeasons: boolean;
  includeEvents: boolean;
  includeWeekends: boolean;
  includeLongWeekends: boolean;
  includeRateRules: boolean;
}

interface OverlayToggle {
  key: keyof PlannerOverlaySettings;
  label: string;
}

@Component({
  selector: 'app-booking-planner-ribbon',
  standalone: true,
  templateUrl: './booking-planner-ribbon.component.html',
  styleUrls: ['./booking-planner-ribbon.component.css'],
})
export class BookingPlannerRibbonComponent {
  private readonly translationService = inject(TranslationService);

  @Input() plannerRibbonTab: PlannerRibbonTab = 'booking-planner';
  @Input() ribbonCollapsed = false;
  @Input() fromDateLabel = '';
  @Input() toDateLabel = '';
  @Input() viewOptions: PlannerViewOption[] = [];
  @Input() view: BookingPlannerView = 'week';
  @Input() fullView = false;
  @Input() plannerMiniSummaryVisible = true;
  @Input() overlayToggles: OverlayToggle[] = [];
  @Input() overlaySettings: PlannerOverlaySettings = {
    includeHolidays: true,
    includeSeasons: true,
    includeEvents: true,
    includeWeekends: true,
    includeLongWeekends: true,
    includeRateRules: false,
  };
  @Input() canViewOverlays = false;
  @Input() loading = false;
  @Input() hotelId = '';

  @Output() tabChange = new EventEmitter<PlannerRibbonTab>();
  @Output() exitRequested = new EventEmitter<void>();
  @Output() todayRequested = new EventEmitter<void>();
  @Output() periodMove = new EventEmitter<-1 | 1>();
  @Output() viewChange = new EventEmitter<BookingPlannerView>();
  @Output() fullViewToggle = new EventEmitter<void>();
  @Output() summaryToggle = new EventEmitter<void>();
  @Output() newAction = new EventEmitter<RackQuickActionType>();
  @Output() overlaySettingChange = new EventEmitter<{ key: keyof PlannerOverlaySettings; value: boolean }>();
  @Output() refreshRequested = new EventEmitter<void>();
  @Output() ribbonToggle = new EventEmitter<void>();

  t(key: string, fallback: string): string {
    return this.translationService.translateOrDefault(key, fallback);
  }

  currentViewLabel(): string {
    return this.viewOptions.find(option => option.key === this.view)?.label ?? this.view;
  }

  selectView(view: BookingPlannerView, event: Event): void {
    this.closeNativeMenu(event);
    this.viewChange.emit(view);
  }

  runNewAction(action: RackQuickActionType, event: Event): void {
    this.closeNativeMenu(event);
    this.newAction.emit(action);
  }

  setOverlaySetting(key: keyof PlannerOverlaySettings, value: boolean): void {
    this.overlaySettingChange.emit({ key, value });
  }

  private closeNativeMenu(event: Event): void {
    const target = event.currentTarget;
    if (!(target instanceof HTMLElement)) {
      return;
    }

    target.closest('details')?.removeAttribute('open');
  }
}
