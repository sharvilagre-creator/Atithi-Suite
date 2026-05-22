import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import type { SourceChannelLookups, TravelAgent, UpsertTravelAgentRequest } from '../../core/models/source-channel.model';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { SourceChannelUnsavedChangesService } from './source-channel-unsaved-changes.service';

@Component({
  selector: 'app-travel-agent-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" type="search" [(ngModel)]="search" [placeholder]="t('master.searchCodeOrName', 'Search code or name')" (keyup.enter)="load()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('master.hotel', 'Hotel') }}</span>
          <select [(ngModel)]="hotelId" (ngModelChange)="changeHotel($event)">
            <option value="">{{ t('master.selectHotel', 'Select Hotel') }}</option>
            <option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('sourceChannels.agentType', 'Agent Type') }}</span>
          <select [(ngModel)]="agentType">
            <option value="">{{ t('sourceChannels.allAgentTypes', 'All Agent Types') }}</option>
            <option *ngFor="let type of lookups.agentTypes" [value]="type">{{ displayValue(type) }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ t('common.status', 'Status') }}</span>
          <select [(ngModel)]="status">
            <option value="">{{ t('master.allStatus', 'All Status') }}</option>
            <option value="Active">{{ displayValue('Active') }}</option>
            <option value="Inactive">{{ displayValue('Inactive') }}</option>
            <option value="Blocked">{{ displayValue('Blocked') }}</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()" [disabled]="!hotelId">{{ t('sourceChannels.addAgentOta', 'Add Agent / OTA') }}</button>
        </section>
      </header>

      @if (!hotelId) {
        <app-amenity-empty-state [title]="t('master.selectHotel', 'Select Hotel')" [message]="t('sourceChannels.selectHotelMessage', 'Choose a hotel to manage travel agents and OTAs.')" />
      } @else if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" [attr.aria-label]="t('common.loading', 'Loading')"></span></section>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('sourceChannels.unableToLoadAgents', 'Unable to load agents')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="t('sourceChannels.noAgentsFound', 'No travel agent or OTA records found')" [message]="t('sourceChannels.emptyAgents', 'Add a partner or adjust the filters.')" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid">
              <thead>
                <tr>
                  <th>{{ t('sourceChannels.agentCode', 'Agent Code') }}</th>
                  <th>{{ t('sourceChannels.agentName', 'Agent Name') }}</th>
                  <th>{{ t('sourceChannels.agentType', 'Agent Type') }}</th>
                  <th>{{ t('sourceChannels.contactPerson', 'Contact Person') }}</th>
                  <th>{{ t('sourceChannels.contactPhone', 'Contact Phone') }}</th>
                  <th>{{ t('sourceChannels.commissionType', 'Commission Type') }}</th>
                  <th>{{ t('sourceChannels.commissionValue', 'Commission Value') }}</th>
                  <th>{{ t('sourceChannels.paymentTerms', 'Payment Terms') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.agentCode }}</td>
                  <td>{{ row.agentName }}</td>
                  <td>{{ displayValue(row.agentType) }}</td>
                  <td>{{ row.contactPersonName || '-' }}</td>
                  <td>{{ row.contactPhone || '-' }}</td>
                  <td>{{ displayValue(row.commissionType) }}</td>
                  <td>{{ row.commissionValue ?? '-' }}</td>
                  <td>{{ row.paymentTermsDays ?? '-' }}</td>
                  <td>{{ displayValue(row.status) }}</td>
                  <td class="amenity-actions">
                    <button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button>
                    <button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="size" [pageSizeOptions]="[20, 50, 100]" (page)="changePage($event)" />
        </section>
      }

      @if (dialogOpen) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section class="amenity-modal guest-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
            <h3 class="amenity-modal-title">{{ editingRow ? t('sourceChannels.editAgentOta', 'Edit Travel Agent / OTA') : t('sourceChannels.addAgentOta', 'Add Agent / OTA') }}</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()" (input)="markDialogDirty()" (change)="markDialogDirty()">
              <section class="amenity-modal-body guest-form-grid">
                <label class="amenity-field"><span>{{ t('sourceChannels.agentCode', 'Agent Code') }} <b>*</b></span><input class="amenity-input" required name="agentCode" [(ngModel)]="draft.agentCode" /><small *ngIf="fieldError('agentCode')">{{ fieldError('agentCode') }}</small></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.agentName', 'Agent Name') }} <b>*</b></span><input class="amenity-input" required name="agentName" [(ngModel)]="draft.agentName" /><small *ngIf="fieldError('agentName')">{{ fieldError('agentName') }}</small></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.agentType', 'Agent Type') }} <b>*</b></span><select class="amenity-select" required name="agentType" [(ngModel)]="draft.agentType"><option *ngFor="let type of lookups.agentTypes" [value]="type">{{ displayValue(type) }}</option></select></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.contactPersonName', 'Contact Person Name') }}</span><input class="amenity-input" name="contactPersonName" [(ngModel)]="draft.contactPersonName" /></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.contactEmail', 'Contact Email') }}</span><input class="amenity-input" type="email" name="contactEmail" [(ngModel)]="draft.contactEmail" /><small *ngIf="fieldError('contactEmail')">{{ fieldError('contactEmail') }}</small></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.contactPhone', 'Contact Phone') }}</span><input class="amenity-input" name="contactPhone" [(ngModel)]="draft.contactPhone" /></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.commissionType', 'Commission Type') }}</span><select class="amenity-select" name="commissionType" [(ngModel)]="draft.commissionType"><option *ngFor="let type of lookups.commissionTypes" [value]="type">{{ displayValue(type) }}</option></select></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.commissionValue', 'Commission Value') }}</span><input class="amenity-input" type="number" min="0" step="0.01" name="commissionValue" [(ngModel)]="draft.commissionValue" /><small *ngIf="fieldError('commissionValue')">{{ fieldError('commissionValue') }}</small></label>
                <label class="amenity-field"><span>{{ t('guestCustomer.paymentTermsDays', 'Payment Terms Days') }}</span><input class="amenity-input" type="number" min="0" name="paymentTermsDays" [(ngModel)]="draft.paymentTermsDays" /><small *ngIf="fieldError('paymentTermsDays')">{{ fieldError('paymentTermsDays') }}</small></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.externalAgentCode', 'External Agent Code') }}</span><input class="amenity-input" name="externalAgentCode" [(ngModel)]="draft.externalAgentCode" /></label>
                <label class="amenity-field"><span>{{ t('common.status', 'Status') }} <b>*</b></span><select class="amenity-select" required name="status" [(ngModel)]="draft.status"><option value="Active">{{ displayValue('Active') }}</option><option value="Inactive">{{ displayValue('Inactive') }}</option><option value="Blocked">{{ displayValue('Blocked') }}</option></select></label>
                <label class="amenity-field span-2"><span>{{ t('master.remarks', 'Remarks') }}</span><textarea class="amenity-input" name="remarks" [(ngModel)]="draft.remarks"></textarea></label>
              </section>
              <p class="amenity-error" *ngIf="saveError">{{ saveError }}</p>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog(!!formRef.dirty)">{{ t('common.cancel', 'Cancel') }}</button>
                <button class="amenity-primary-button" type="submit">{{ t('common.save', 'Save') }}</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
})
export class TravelAgentPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(SourceChannelService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly unsavedChanges = inject(SourceChannelUnsavedChangesService);
  private readonly translations = inject(TranslationService);

  rows: TravelAgent[] = [];
  lookups: SourceChannelLookups = { sourceTypes: [], agentTypes: [], commissionTypes: [], statuses: ['Active', 'Inactive'], hotels: [] };
  hotelId = '';
  loading = false;
  error = '';
  saveError = '';
  fieldErrors: Record<string, string[]> = {};
  search = '';
  agentType = '';
  status = '';
  page = 1;
  size = 20;
  totalCount = 0;
  dialogOpen = false;
  dialogDirty = false;
  editingRow: TravelAgent | null = null;
  draft: UpsertTravelAgentRequest = this.emptyDraft();

  ngOnInit() {
    this.applyQueryState();
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.hotelId = this.hotelId || lookups.hotels[0]?.id || '';
        this.load();
      },
      error: () => (this.error = this.t('master.lookupLoadError', 'Unable to load lookup values.')),
    });
  }

  ngOnDestroy() {
    this.unsavedChanges.clear();
  }

  load() {
    this.syncQueryState();
    if (!this.hotelId) {
      this.rows = [];
      return;
    }
    this.loading = true;
    this.error = '';
    this.service.listTravelAgents(this.hotelId, { page: this.page, size: this.size, search: this.search, agentType: this.agentType, status: this.status }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
        this.page = result.page;
        this.size = result.pageSize || result.size;
        this.loading = false;
      },
      error: () => {
        this.error = this.t('sourceChannels.loadAgentsError', 'Unable to load travel agents and OTAs.');
        this.loading = false;
      },
    });
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.size = event.pageSize;
    this.load();
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.page = 1;
    this.load();
  }

  openDialog() {
    this.editingRow = null;
    this.draft = this.emptyDraft();
    this.dialogDirty = false;
    this.syncUnsavedState();
    this.fieldErrors = {};
    this.saveError = '';
    this.dialogOpen = true;
  }

  edit(row: TravelAgent) {
    this.editingRow = row;
    this.draft = { ...row };
    this.dialogDirty = false;
    this.syncUnsavedState();
    this.fieldErrors = {};
    this.saveError = '';
    this.dialogOpen = true;
  }

  closeDialog(checkDirty = false) {
    if (checkDirty && this.hasUnsavedChanges() && !confirm(this.t('common.discardUnsavedChanges', 'Discard unsaved changes?'))) return;
    this.dialogOpen = false;
    this.dialogDirty = false;
    this.syncUnsavedState();
  }

  save() {
    this.fieldErrors = {};
    this.saveError = '';
    const request = { ...this.draft };
    const onSaved = () => {
      this.dialogOpen = false;
      this.dialogDirty = false;
      this.syncUnsavedState();
      this.load();
    };
    if (this.editingRow) {
      this.service.updateTravelAgent(this.hotelId, this.editingRow.id, request).subscribe({
        next: onSaved,
        error: (error: HttpErrorResponse) => this.applyError(error),
      });
      return;
    }

    this.service.createTravelAgent(this.hotelId, request).subscribe({
      next: onSaved,
      error: (error: HttpErrorResponse) => this.applyError(error),
    });
  }

  remove(row: TravelAgent) {
    if (!confirm(this.t('sourceChannels.deleteAgentConfirm', 'Delete agent {code}?', { code: row.agentCode }))) return;
    this.service.deleteTravelAgent(this.hotelId, row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('sourceChannels.deleteAgentError', 'Unable to delete travel agent or OTA.')),
    });
  }

  fieldError(field: string) {
    return this.fieldErrors[field]?.[0] ?? '';
  }

  hasUnsavedChanges() {
    return this.dialogOpen && this.dialogDirty;
  }

  markDialogDirty() {
    this.dialogDirty = true;
    this.syncUnsavedState();
  }

  displayValue(value: string | null | undefined) {
    if (!value) return '-';
    return this.t(`master.value.${this.valueKey(value)}`, value);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private applyError(error: HttpErrorResponse) {
    this.saveError = error.error?.message ?? this.t('sourceChannels.saveAgentError', 'Unable to save travel agent or OTA.');
    this.fieldErrors = error.error?.errors ?? {};
    this.markDialogDirty();
  }

  private applyQueryState() {
    const params = this.route.snapshot.queryParamMap;
    this.hotelId = params.get('hotelId') ?? '';
    this.search = params.get('search') ?? '';
    this.agentType = params.get('agentType') ?? '';
    this.status = params.get('status') ?? '';
    this.page = this.toPositiveNumber(params.get('page'), 1);
    this.size = this.toPositiveNumber(params.get('size'), 20);
  }

  private syncQueryState() {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        hotelId: this.hotelId || null,
        search: this.search.trim() || null,
        agentType: this.agentType || null,
        status: this.status || null,
        page: this.page === 1 ? null : this.page,
        size: this.size === 20 ? null : this.size,
      },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  private syncUnsavedState() {
    this.unsavedChanges.setDirty(this.hasUnsavedChanges());
  }

  private toPositiveNumber(value: string | null, fallback: number) {
    const parsed = Number(value);
    return Number.isFinite(parsed) && parsed > 0 ? parsed : fallback;
  }

  private emptyDraft(): UpsertTravelAgentRequest {
    return {
      agentCode: '',
      agentName: '',
      agentType: 'TravelAgent',
      contactPersonName: '',
      contactEmail: '',
      contactPhone: '',
      commissionType: 'None',
      commissionValue: 0,
      paymentTermsDays: 0,
      externalAgentCode: '',
      status: 'Active',
      remarks: '',
    };
  }

  private valueKey(value: string) {
    return String(value)
      .replace(/([a-z0-9])([A-Z])/g, '$1-$2')
      .replace(/[\s_/]+/g, '-')
      .toLowerCase();
  }
}
