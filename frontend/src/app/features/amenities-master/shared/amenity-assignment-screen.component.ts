import { Component, Input, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { EMPTY, Observable, Subject, expand, forkJoin, of, reduce, switchMap, takeUntil } from 'rxjs';
import { AmenityMasterService } from '../../../core/services/amenity-master.service';
import { TranslationService } from '../../../core/services/translation.service';
import type { AmenityAssignmentRow, AmenityLevel, AmenityRow, ListQuery, PagedList, TargetSelector } from '../../../core/models/amenity.model';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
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
  imports: [TranslatePipe, AmenityEmptyStateComponent, AmenityAssignmentEditorComponent, AmenityPagerComponent, AmenityToastComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar amenity-assignment-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" #searchBox [placeholder]="'amenitiesMaster.searchAssignments' | t" [attr.aria-label]="'amenitiesMaster.searchAssignments' | t" [value]="query().search" (keyup.enter)="applySearch(searchBox.value)" />
        </label>

        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="applySearch(searchBox.value)">{{ 'common.search' | t }}</button>
          <button class="amenity-primary-button" type="button" [disabled]="!selectedTargetId() || saving()" (click)="save()">{{ 'common.save' | t }}</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (!selectedTargetId()) {
        <app-amenity-empty-state [title]="config.emptyTitleKey | t" [message]="config.emptyMessageKey | t" />
      } @else if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'amenitiesMaster.loadingAssignments' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'amenitiesMaster.unableToLoadAssignments' | t" [message]="error()!" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <app-amenity-assignment-editor
              [rows]="visibleRows()"
              [amenities]="compatibleAmenities()"
              [allowAdd]="false"
              [lockAmenity]="true"
              [showActions]="false"
              (rowsChange)="mergeVisibleRows($event)"
            />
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
  styles: [`
    .amenity-assignment-toolbar {
      grid-template-columns: minmax(280px, 1fr) auto;
      align-items: end;
    }

    .amenity-assignment-toolbar .amenity-toolbar-field {
      max-width: 520px;
    }

    @media (max-width: 900px) {
      .amenity-assignment-toolbar {
        grid-template-columns: 1fr;
      }
    }
  `],
})
export class AmenityAssignmentScreenComponent implements OnInit, OnDestroy {
  @Input({ required: true }) mode!: AssignmentMode;

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly service = inject(AmenityMasterService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly destroy$ = new Subject<void>();
  private unregisterShellFilters: (() => void) | null = null;
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  readonly targets = signal<TargetSelector[]>([]);
  readonly compatibleAmenities = signal<AmenityRow[]>([]);
  readonly rows = signal<AmenityAssignmentRow[]>([]);
  readonly selectedTargetId = signal('');
  readonly query = signal<ListQuery>({ page: 1, size: 20, sort: 'displayOrder:asc', search: '' });
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);
  readonly filteredRows = computed(() => filterAssignmentRows(this.rows(), this.query().search));
  readonly totalCount = computed(() => this.filteredRows().length);
  readonly visibleRows = computed(() => {
    const query = this.query();
    const start = (query.page - 1) * query.size;
    return this.filteredRows().slice(start, start + query.size);
  });

  get config() {
    if (this.mode === 'hotel') {
      return {
        targetParam: 'hotelId',
        targetLabelKey: 'amenitiesMaster.target.hotel',
        amenityLevel: 'Hotel' as AmenityLevel,
        emptyTitleKey: 'amenitiesMaster.empty.selectHotel.title',
        emptyMessageKey: 'amenitiesMaster.empty.selectHotel.message',
      };
    }

    if (this.mode === 'roomType') {
      return {
        targetParam: 'roomTypeId',
        targetLabelKey: 'amenitiesMaster.target.roomType',
        amenityLevel: 'RoomType' as AmenityLevel,
        emptyTitleKey: 'amenitiesMaster.empty.selectRoomType.title',
        emptyMessageKey: 'amenitiesMaster.empty.selectRoomType.message',
      };
    }

    return {
      targetParam: 'roomId',
      targetLabelKey: 'amenitiesMaster.target.room',
      amenityLevel: 'RoomType' as AmenityLevel,
      emptyTitleKey: 'amenitiesMaster.empty.selectRoom.title',
      emptyMessageKey: 'amenitiesMaster.empty.selectRoom.message',
    };
  }

  ngOnInit() {
    this.route.queryParamMap
      .pipe(
        takeUntil(this.destroy$),
        switchMap(params => {
          const query = parseListQuery(params, { size: 20, sort: 'displayOrder:asc' });
          const targetId = params.get(this.config.targetParam) ?? '';
          this.query.set(query);
          this.selectedTargetId.set(targetId);
          this.registerShellFilters();
          this.loading.set(Boolean(targetId));
          this.error.set(null);

          return forkJoin({
            targets: this.loadTargets(),
            amenities: this.loadCompatibleAmenities(),
            assignments: targetId ? this.loadAllAssignments(targetId) : of([]),
          });
        })
      )
      .subscribe({
        next: result => {
          this.targets.set(result.targets);
          this.compatibleAmenities.set(result.amenities);
          this.rows.set(buildAssignmentRows(result.amenities, result.assignments));
          this.registerShellFilters();
          this.loading.set(false);
        },
        error: err => {
          this.error.set(apiErrorMessage(err, this.t('amenitiesMaster.assignmentsLoadFailed')));
          this.loading.set(false);
        },
      });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
    this.destroy$.next();
    this.destroy$.complete();
    if (this.toastTimer) clearTimeout(this.toastTimer);
  }

  changeTarget(targetId: string) {
    this.navigate({ ...this.query(), page: 1 }, targetId);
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

    const payloadRows = this.rows().filter(row => row.isAvailable);
    const validation = assignmentValidationMessage(payloadRows);
    if (validation) {
      this.showToast(this.t(validation), 'error', 4200);
      return;
    }

    this.saving.set(true);
    this.saveAssignments(targetId, { amenities: toAssignmentRequest(payloadRows) }).subscribe({
      next: () => {
        this.saving.set(false);
        this.showToast(this.t('amenitiesMaster.assignmentsSaved'));
        this.navigate({ ...this.query(), page: 1 }, targetId);
      },
      error: err => {
        this.saving.set(false);
        this.showToast(apiErrorMessage(err, this.t('amenitiesMaster.assignmentsSaveFailed')), 'error', 5200);
      },
    });
  }

  targetLabel() {
    return this.t(this.config.targetLabelKey);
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

  private registerShellFilters(): void {
    const config = this.assignmentShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private assignmentShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: `amenities-master-${this.mode}-assignments`,
      title: this.td('amenitiesMaster.filtersTitle', 'Amenity filters'),
      fields: [
        {
          id: 'targetId',
          label: this.targetLabel(),
          type: 'select',
          options: this.targetOptions(),
          width: 'lg',
        },
      ],
      values: { targetId: this.selectedTargetId() },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private targetOptions(): ShellTopFilterOption[] {
    const targetLabel = this.targetLabel();
    return [
      { label: this.t('amenitiesMaster.selectTarget', { target: targetLabel }), value: '' },
      ...this.targets().map(target => ({
        label: `${target.parentLabel ? `${target.parentLabel} / ` : ''}${target.label}`,
        value: target.id,
      })),
    ];
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.changeTarget(values['targetId'] || '');
  }

  private t(key: string, params?: Record<string, string | number>) {
    return this.translations.translate(key, params);
  }

  private td(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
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

  private loadCompatibleAmenities() {
    return loadAllPages(page =>
      this.service.listAmenities({
        page,
        size: 100,
        level: this.config.amenityLevel,
        status: 'Active',
        sort: 'name:asc',
      })
    );
  }

  private loadAllAssignments(targetId: string) {
    return loadAllPages(page =>
      this.loadAssignments(targetId, {
        page,
        size: 100,
        sort: 'displayOrder:asc',
        search: '',
      })
    );
  }

  mergeVisibleRows(updatedRows: AmenityAssignmentRow[]) {
    const updated = new Map(updatedRows.map(row => [row.amenityId, row]));
    this.rows.update(rows => rows.map(row => updated.get(row.amenityId) ?? row));
  }
}

function loadAllPages<T>(loader: (page: number) => Observable<PagedList<T>>) {
  return loader(1).pipe(
    expand(page => {
      const size = page.size || page.pageSize || 100;
      const nextPage = page.page + 1;
      return page.page * size < page.totalCount ? loader(nextPage) : EMPTY;
    }),
    reduce((items, page) => [...items, ...page.items], [] as T[])
  );
}

export function buildAssignmentRows(
  amenities: readonly AmenityRow[],
  assignments: readonly AmenityAssignmentRow[]
): AmenityAssignmentRow[] {
  const assignedByAmenityId = new Map(assignments.map(row => [row.amenityId, row]));

  return amenities
    .map((amenity, index) => {
      const assignment = assignedByAmenityId.get(amenity.amenityId);
      const isFree = assignment?.isFree ?? !amenity.isChargeable;

      return {
        id: assignment?.id,
        amenityId: amenity.amenityId,
        amenityCode: amenity.amenityCode,
        name: amenity.name,
        amenityName: amenity.name,
        amenityCategoryId: amenity.amenityCategoryId,
        amenityCategoryName: amenity.amenityCategoryName,
        amenityLevel: amenity.amenityLevel,
        icon: amenity.icon,
        isAvailable: assignment?.isAvailable ?? false,
        isFree,
        chargeAmount: isFree ? null : assignment?.chargeAmount ?? amenity.defaultChargeAmount ?? null,
        description: assignment?.description ?? '',
        displayOrder: assignment?.displayOrder ?? amenity.displayOrder ?? index + 1,
        status: assignment?.status ?? 'Active',
      };
    })
    .sort(
      (left, right) =>
        (left.displayOrder ?? 0) - (right.displayOrder ?? 0) ||
        (left.name ?? left.amenityName ?? '').localeCompare(right.name ?? right.amenityName ?? '')
    );
}

export function filterAssignmentRows(rows: readonly AmenityAssignmentRow[], search = ''): AmenityAssignmentRow[] {
  const normalized = search.trim().toLowerCase();
  if (!normalized) return [...rows];

  return rows.filter(row =>
    [
      row.amenityCode,
      row.name,
      row.amenityName,
      row.amenityCategoryName,
      row.description,
      row.status,
    ].some(value => value?.toLowerCase().includes(normalized))
  );
}
