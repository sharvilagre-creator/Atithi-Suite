import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import type { SourceChannelLookups, TravelAgent, UpsertTravelAgentRequest } from '../../core/models/source-channel.model';
import { SourceChannelService } from '../../core/services/source-channel.service';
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
          <input class="amenity-input" type="search" [(ngModel)]="search" placeholder="Search code or name" (keyup.enter)="load()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>Hotel</span>
          <select [(ngModel)]="hotelId" (ngModelChange)="changeHotel($event)">
            <option value="">Select Hotel</option>
            <option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Agent Type</span>
          <select [(ngModel)]="agentType">
            <option value="">All Agent Types</option>
            <option *ngFor="let type of lookups.agentTypes" [value]="type">{{ type }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Status</span>
          <select [(ngModel)]="status">
            <option value="">All Status</option>
            <option value="Active">Active</option>
            <option value="Inactive">Inactive</option>
            <option value="Blocked">Blocked</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">Search</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()" [disabled]="!hotelId">Add Agent / OTA</button>
        </section>
      </header>

      @if (!hotelId) {
        <app-amenity-empty-state title="Select a hotel" message="Choose a hotel to manage travel agents and OTAs." />
      } @else if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load agents" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state title="No travel agent or OTA records found" message="Add a partner or adjust the filters." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid">
              <thead>
                <tr>
                  <th>Agent Code</th>
                  <th>Agent Name</th>
                  <th>Agent Type</th>
                  <th>Contact Person</th>
                  <th>Contact Phone</th>
                  <th>Commission Type</th>
                  <th>Commission Value</th>
                  <th>Payment Terms</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.agentCode }}</td>
                  <td>{{ row.agentName }}</td>
                  <td>{{ row.agentType }}</td>
                  <td>{{ row.contactPersonName || '-' }}</td>
                  <td>{{ row.contactPhone || '-' }}</td>
                  <td>{{ row.commissionType || '-' }}</td>
                  <td>{{ row.commissionValue ?? '-' }}</td>
                  <td>{{ row.paymentTermsDays ?? '-' }}</td>
                  <td>{{ row.status }}</td>
                  <td class="amenity-actions">
                    <button class="amenity-row-action" type="button" (click)="edit(row)">Edit</button>
                    <button class="amenity-row-action warn" type="button" (click)="remove(row)">Delete</button>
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
            <h3 class="amenity-modal-title">{{ editingRow ? 'Edit' : 'Add' }} Travel Agent / OTA</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()" (input)="markDialogDirty()" (change)="markDialogDirty()">
              <section class="amenity-modal-body guest-form-grid">
                <label class="amenity-field"><span>Agent Code <b>*</b></span><input class="amenity-input" required name="agentCode" [(ngModel)]="draft.agentCode" /><small *ngIf="fieldError('agentCode')">{{ fieldError('agentCode') }}</small></label>
                <label class="amenity-field"><span>Agent Name <b>*</b></span><input class="amenity-input" required name="agentName" [(ngModel)]="draft.agentName" /><small *ngIf="fieldError('agentName')">{{ fieldError('agentName') }}</small></label>
                <label class="amenity-field"><span>Agent Type <b>*</b></span><select class="amenity-select" required name="agentType" [(ngModel)]="draft.agentType"><option *ngFor="let type of lookups.agentTypes" [value]="type">{{ type }}</option></select></label>
                <label class="amenity-field"><span>Contact Person Name</span><input class="amenity-input" name="contactPersonName" [(ngModel)]="draft.contactPersonName" /></label>
                <label class="amenity-field"><span>Contact Email</span><input class="amenity-input" type="email" name="contactEmail" [(ngModel)]="draft.contactEmail" /><small *ngIf="fieldError('contactEmail')">{{ fieldError('contactEmail') }}</small></label>
                <label class="amenity-field"><span>Contact Phone</span><input class="amenity-input" name="contactPhone" [(ngModel)]="draft.contactPhone" /></label>
                <label class="amenity-field"><span>Commission Type</span><select class="amenity-select" name="commissionType" [(ngModel)]="draft.commissionType"><option *ngFor="let type of lookups.commissionTypes" [value]="type">{{ type }}</option></select></label>
                <label class="amenity-field"><span>Commission Value</span><input class="amenity-input" type="number" min="0" step="0.01" name="commissionValue" [(ngModel)]="draft.commissionValue" /><small *ngIf="fieldError('commissionValue')">{{ fieldError('commissionValue') }}</small></label>
                <label class="amenity-field"><span>Payment Terms Days</span><input class="amenity-input" type="number" min="0" name="paymentTermsDays" [(ngModel)]="draft.paymentTermsDays" /><small *ngIf="fieldError('paymentTermsDays')">{{ fieldError('paymentTermsDays') }}</small></label>
                <label class="amenity-field"><span>External Agent Code</span><input class="amenity-input" name="externalAgentCode" [(ngModel)]="draft.externalAgentCode" /></label>
                <label class="amenity-field"><span>Status <b>*</b></span><select class="amenity-select" required name="status" [(ngModel)]="draft.status"><option>Active</option><option>Inactive</option><option>Blocked</option></select></label>
                <label class="amenity-field span-2"><span>Remarks</span><textarea class="amenity-input" name="remarks" [(ngModel)]="draft.remarks"></textarea></label>
              </section>
              <p class="amenity-error" *ngIf="saveError">{{ saveError }}</p>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog(!!formRef.dirty)">Cancel</button>
                <button class="amenity-primary-button" type="submit">Save</button>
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
      error: () => (this.error = 'Unable to load lookup values.'),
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
        this.error = 'Unable to load travel agents and OTAs.';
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
    if (checkDirty && this.hasUnsavedChanges() && !confirm('Discard unsaved changes?')) return;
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
    if (!confirm(`Delete agent ${row.agentCode}?`)) return;
    this.service.deleteTravelAgent(this.hotelId, row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = 'Unable to delete travel agent or OTA.'),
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

  private applyError(error: HttpErrorResponse) {
    this.saveError = error.error?.message ?? 'Unable to save travel agent or OTA.';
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
}
