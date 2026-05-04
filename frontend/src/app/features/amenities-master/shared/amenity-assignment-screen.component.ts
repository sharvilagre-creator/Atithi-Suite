import { Component, Input, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, forkJoin, of, switchMap, takeUntil } from 'rxjs';
import { AmenityMasterService } from '../../../core/services/amenity-master.service';
import type { AmenityAssignmentRow, AmenityLevel, AmenityRow, ListQuery, TargetSelector } from '../../../core/models/amenity.model';
import { parseListQuery, toQueryParams } from '../amenity-list-query';
import { apiErrorMessage } from '../amenity-form-errors';
import { AmenityEmptyStateComponent } from './amenity-empty-state.component';
import { AmenityAssignmentEditorComponent, assignmentValidationMessage, toAssignmentRequest } from './amenity-assignment-editor.component';
import { AmenityPagerComponent, type AmenityPageEvent } from './amenity-pager.component';
import { AmenityToastComponent, type AmenityToastType } from './amenity-toast.component';

type AssignmentMode = 'hotel' | 'roomType' | 'room';

@Component({
  selector: 'app-amenity-assignment-screen',
  standalone: true,
  imports: [AmenityEmptyStateComponent, AmenityAssignmentEditorComponent, AmenityPagerComponent, AmenityToastComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar">
        <label class="amenity-toolbar-field">
          <span>{{ config.targetLabel }}</span>
          <select class="amenity-select" [value]="selectedTargetId()" (change)="changeTarget(selectValue($event))">
            <option value="">Select {{ config.targetLabel }}</option>
            @for (target of targets(); track target.id) {
              <option [value]="target.id">{{ target.parentLabel ? target.parentLabel + ' / ' : '' }}{{ target.label }}</option>
            }
          </select>
        </label>

        <label class="amenity-toolbar-field">
          <input class="amenity-input" #searchBox placeholder="Search assignments" [value]="query().search" (keyup.enter)="applySearch(searchBox.value)" />
        </label>

        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="applySearch(searchBox.value)">Search</button>
          <button class="amenity-primary-button" type="button" [disabled]="!selectedTargetId() || saving()" (click)="save()">Save</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (!selectedTargetId()) {
        <app-amenity-empty-state [title]="config.emptyTitle" [message]="config.emptyMessage" />
      } @else if (loading()) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading assignments"></span></section>
      } @else if (error()) {
        <app-amenity-empty-state title="Unable to load assignments" [message]="error()!" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <app-amenity-assignment-editor [rows]="rows()" [amenities]="compatibleAmenities()" (rowsChange)="rows.set($event)" />
          </section>
          <app-amenity-pager
            [length]="totalCount()"
            [pageIndex]="query().page - 1"
            [pageSize]="query().size"
            [pageSizeOptions]="[8, 20, 50, 100]"
            (page)="changePage($event)"
          />
        </section>
      }
    </section>
  `,
})
export class AmenityAssignmentScreenComponent implements OnInit, OnDestroy {
  @Input({ required: true }) mode!: AssignmentMode;

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly service = inject(AmenityMasterService);
  private readonly destroy$ = new Subject<void>();
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  readonly targets = signal<TargetSelector[]>([]);
  readonly compatibleAmenities = signal<AmenityRow[]>([]);
  readonly rows = signal<AmenityAssignmentRow[]>([]);
  readonly totalCount = signal(0);
  readonly selectedTargetId = signal('');
  readonly query = signal<ListQuery>({ page: 1, size: 8, sort: 'displayOrder:asc', search: '' });
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);

  get config() {
    if (this.mode === 'hotel') {
      return {
        targetParam: 'hotelId',
        targetLabel: 'Hotel',
        amenityLevel: 'Hotel' as AmenityLevel,
        emptyTitle: 'Select a hotel',
        emptyMessage: 'Choose a hotel to manage property-level amenity assignments.',
      };
    }

    if (this.mode === 'roomType') {
      return {
        targetParam: 'roomTypeId',
        targetLabel: 'Room Type',
        amenityLevel: 'RoomType' as AmenityLevel,
        emptyTitle: 'Select a room type',
        emptyMessage: 'Choose a room type to manage room-type amenity assignments.',
      };
    }

    return {
      targetParam: 'roomId',
      targetLabel: 'Room',
      amenityLevel: 'RoomType' as AmenityLevel,
      emptyTitle: 'Select a room',
      emptyMessage: 'Choose a room to manage room-specific amenity assignments.',
    };
  }

  ngOnInit() {
    this.route.queryParamMap
      .pipe(
        takeUntil(this.destroy$),
        switchMap(params => {
          const query = parseListQuery(params, { sort: 'displayOrder:asc' });
          const targetId = params.get(this.config.targetParam) ?? '';
          this.query.set(query);
          this.selectedTargetId.set(targetId);
          this.loading.set(Boolean(targetId));
          this.error.set(null);

          return forkJoin({
            targets: this.loadTargets(),
            amenities: this.service.listAmenities({ page: 1, size: 100, level: this.config.amenityLevel, sort: 'name:asc' }),
            assignments: targetId ? this.loadAssignments(targetId, query) : of({ items: [], totalCount: 0, page: query.page, size: query.size }),
          });
        })
      )
      .subscribe({
        next: result => {
          this.targets.set(result.targets);
          this.compatibleAmenities.set(result.amenities.items);
          this.rows.set(result.assignments.items);
          this.totalCount.set(result.assignments.totalCount);
          this.loading.set(false);
        },
        error: err => {
          this.error.set(apiErrorMessage(err, 'Assignments could not be loaded.'));
          this.loading.set(false);
        },
      });
  }

  ngOnDestroy() {
    this.destroy$.next();
    this.destroy$.complete();
    if (this.toastTimer) clearTimeout(this.toastTimer);
  }

  changeTarget(targetId: string) {
    this.navigate({ ...this.query(), page: 1 }, targetId);
  }

  selectValue(event: Event) {
    return (event.target as HTMLSelectElement).value;
  }

  applySearch(search: string) {
    this.navigate({ ...this.query(), page: 1, search }, this.selectedTargetId());
  }

  changePage(event: AmenityPageEvent) {
    this.navigate({ ...this.query(), page: event.pageIndex + 1, size: event.pageSize }, this.selectedTargetId());
  }

  save() {
    const targetId = this.selectedTargetId();
    if (!targetId) return;

    const validation = assignmentValidationMessage(this.rows());
    if (validation) {
      this.showToast(validation, 'error', 4200);
      return;
    }

    this.saving.set(true);
    this.saveAssignments(targetId, { amenities: toAssignmentRequest(this.rows()) }).subscribe({
      next: () => {
        this.saving.set(false);
        this.showToast('Amenity assignments saved.');
        this.navigate(this.query(), targetId);
      },
      error: err => {
        this.saving.set(false);
        this.showToast(apiErrorMessage(err, 'Assignments could not be saved.'), 'error', 5200);
      },
    });
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  private showToast(message: string, type: AmenityToastType = 'success', duration = 2400) {
    this.toast.set({ message, type });
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), duration);
  }

  private loadTargets() {
    if (this.mode === 'hotel') return this.service.getHotelTargets();
    if (this.mode === 'roomType') return this.service.getRoomTypeTargets();
    return this.service.getRoomTargets();
  }

  private loadAssignments(targetId: string, query: ListQuery) {
    if (this.mode === 'hotel') return this.service.listHotelAmenities(targetId, query);
    if (this.mode === 'roomType') return this.service.listRoomTypeAmenities(targetId, query);
    return this.service.listRoomAmenities(targetId, query);
  }

  private saveAssignments(targetId: string, request: { amenities: ReturnType<typeof toAssignmentRequest> }) {
    if (this.mode === 'hotel') return this.service.saveHotelAmenities(targetId, request);
    if (this.mode === 'roomType') return this.service.saveRoomTypeAmenities(targetId, request);
    return this.service.saveRoomAmenities(targetId, request);
  }

  private navigate(query: ListQuery, targetId: string) {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams(query, { [this.config.targetParam]: targetId || null }),
    });
  }
}
