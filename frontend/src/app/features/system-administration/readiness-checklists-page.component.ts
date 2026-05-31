import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { ReadinessChecklistItem, ReadinessChecklistRun } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityPagerComponent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-readiness-checklists-page',
  standalone: true,
  imports: [FormsModule, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>{{ t('nav.readiness-checklists', 'Readiness Checklists') }}</h4>
        <input [attr.aria-label]="t('systemAdmin.column.environment', 'Environment')" [(ngModel)]="environmentName" [placeholder]="t('systemAdmin.column.environment', 'Environment')" />
        <input [attr.aria-label]="t('systemAdmin.column.checklist', 'Checklist type')" [(ngModel)]="checklistType" [placeholder]="t('systemAdmin.placeholder.checklistType', 'Checklist type')" />
        <select [attr.aria-label]="t('common.status', 'Status')" [(ngModel)]="status">
          <option value="">{{ t('common.all', 'All') }}</option>
          <option value="InProgress">{{ statusLabel('InProgress') }}</option>
          <option value="Passed">{{ statusLabel('Passed') }}</option>
          <option value="Approved">{{ statusLabel('Approved') }}</option>
          <option value="Failed">{{ statusLabel('Failed') }}</option>
        </select>
        <button type="button" (click)="load()">{{ t('common.refresh', 'Refresh') }}</button>
        <button type="button" (click)="createRun()">{{ t('systemAdmin.action.newRun', 'New Run') }}</button>
      </div>

      @if (message()) {
        <p class="system-admin-success">{{ message() }}</p>
      }
      @if (error()) {
        <p class="system-admin-error">{{ error() }}</p>
      }

      <div class="system-admin-table-wrap">
        <table class="system-admin-table">
          <thead>
            <tr>
              <th>{{ t('systemAdmin.column.environment', 'Environment') }}</th>
              <th>{{ t('systemAdmin.column.checklist', 'Checklist') }}</th>
              <th>{{ t('common.status', 'Status') }}</th>
              <th>{{ t('systemAdmin.column.started', 'Started') }}</th>
              <th>{{ t('systemAdmin.column.approved', 'Approved') }}</th>
              <th>{{ t('common.actions', 'Actions') }}</th>
            </tr>
          </thead>
          <tbody>
            @for (run of runs(); track run.id) {
              <tr [class.selected-row]="selectedRun()?.id === run.id">
                <td>{{ run.environmentName }}</td>
                <td>{{ run.checklistType }}</td>
                <td><span class="status-pill" [class.off]="run.status !== 'Approved'">{{ statusLabel(run.status) }}</span></td>
                <td>{{ run.startedOnUtc }}</td>
                <td>{{ run.approvedOnUtc || '-' }}</td>
                <td class="system-admin-actions">
                  <button type="button" (click)="selectRun(run)">{{ t('systemAdmin.action.items', 'Items') }}</button>
                  <button type="button" [disabled]="!canApprove(run)" (click)="approve(run)">{{ t('systemAdmin.action.approve', 'Approve') }}</button>
                </td>
              </tr>
            }
          </tbody>
        </table>
        <app-amenity-pager
          [length]="runs().length"
          [pageSize]="20"
          [pageSizeOptions]="[20, 50, 100]"
          [enableDomPagination]="true"
          [enableExport]="false"
        />
      </div>

      @if (selectedRun()) {
        <section class="system-admin-subsection">
          <div class="system-admin-toolbar">
            <h5>{{ selectedRun()?.environmentName }} / {{ selectedRun()?.checklistType }}</h5>
          </div>

          <div class="system-admin-table-wrap">
            <table class="system-admin-table">
              <thead>
                <tr>
                  <th>{{ t('systemAdmin.column.category', 'Category') }}</th>
                  <th>{{ t('systemAdmin.column.item', 'Item') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('systemAdmin.column.evidence', 'Evidence') }}</th>
                  <th>{{ t('systemAdmin.column.notes', 'Notes') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (item of items(); track item.id) {
                  <tr>
                    <td>{{ item.category }}</td>
                    <td>{{ item.title }}</td>
                    <td>
                      <select [ngModel]="item.status" (ngModelChange)="patchItem(item, { status: $event })" [attr.aria-label]="t('systemAdmin.column.itemStatus', 'Item status')">
                        <option value="Pending">{{ statusLabel('Pending') }}</option>
                        <option value="Passed">{{ statusLabel('Passed') }}</option>
                        <option value="Failed">{{ statusLabel('Failed') }}</option>
                        <option value="Waived">{{ statusLabel('Waived') }}</option>
                      </select>
                    </td>
                    <td><input [ngModel]="item.evidenceUrl || ''" (ngModelChange)="patchItem(item, { evidenceUrl: $event })" [attr.aria-label]="t('systemAdmin.column.evidenceUrl', 'Evidence URL')" /></td>
                    <td><input [ngModel]="item.notes || ''" (ngModelChange)="patchItem(item, { notes: $event })" [attr.aria-label]="t('systemAdmin.column.notes', 'Notes')" /></td>
                    <td><button type="button" (click)="saveItem(item)">{{ t('common.save', 'Save') }}</button></td>
                  </tr>
                }
              </tbody>
            </table>
            <app-amenity-pager
              [length]="items().length"
              [pageSize]="20"
              [pageSizeOptions]="[20, 50, 100]"
              [enableDomPagination]="true"
              [enableExport]="false"
            />
          </div>
        </section>
      }
    </section>
  `,
})
export class ReadinessChecklistsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  private readonly translations = inject(TranslationService);

  readonly runs = signal<ReadinessChecklistRun[]>([]);
  readonly items = signal<ReadinessChecklistItem[]>([]);
  readonly selectedRun = signal<ReadinessChecklistRun | null>(null);
  readonly error = signal('');
  readonly message = signal('');

  environmentName = 'UAT';
  checklistType = 'GoLive';
  status = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.clearMessages();
    this.api.listReadinessChecklistRuns({
      environmentName: this.environmentName,
      checklistType: this.checklistType,
      status: this.status,
    }).subscribe({
      next: runs => {
        this.runs.set(runs);
        if (runs.length && !this.selectedRun()) this.selectRun(runs[0]);
      },
      error: err => this.error.set(this.api.standardErrorMessage(err)),
    });
  }

  createRun() {
    this.clearMessages();
    this.api.createReadinessChecklistRun({
      environmentName: this.environmentName || 'UAT',
      checklistType: this.checklistType || 'GoLive',
    }).subscribe({
      next: run => {
        this.message.set(this.t('systemAdmin.readiness.runCreated', 'Checklist run created.'));
        this.runs.set([run, ...this.runs()]);
        this.selectRun(run);
      },
      error: err => this.error.set(this.api.standardErrorMessage(err)),
    });
  }

  selectRun(run: ReadinessChecklistRun) {
    this.selectedRun.set(run);
    this.api.listReadinessChecklistItems(run.id).subscribe({
      next: items => this.items.set(items.map(item => ({ ...item }))),
      error: err => this.error.set(this.api.standardErrorMessage(err)),
    });
  }

  patchItem(item: ReadinessChecklistItem, patch: Partial<ReadinessChecklistItem>) {
    this.items.update(items => items.map(existing => existing.id === item.id ? { ...existing, ...patch } : existing));
  }

  saveItem(item: ReadinessChecklistItem) {
    const run = this.selectedRun();
    if (!run) return;

    this.clearMessages();
    this.api.updateReadinessChecklistItem(run.id, item.id, {
      status: item.status,
      evidenceUrl: item.evidenceUrl || undefined,
      notes: item.notes || undefined,
    }).subscribe({
      next: saved => {
        this.message.set(this.t('systemAdmin.readiness.itemSaved', 'Checklist item saved.'));
        this.patchItem(item, saved);
      },
      error: err => this.error.set(this.api.standardErrorMessage(err)),
    });
  }

  approve(run: ReadinessChecklistRun) {
    this.clearMessages();
    this.api.approveReadinessChecklistRun(run.id, { notes: this.t('systemAdmin.readiness.approvedNote', 'Approved from System Administration') }).subscribe({
      next: approved => {
        this.message.set(this.t('systemAdmin.readiness.runApproved', 'Checklist run approved.'));
        this.runs.update(runs => runs.map(existing => existing.id === approved.id ? approved : existing));
        this.selectedRun.update(current => current?.id === approved.id ? approved : current);
      },
      error: err => this.error.set(this.api.standardErrorMessage(err)),
    });
  }

  canApprove(run: ReadinessChecklistRun) {
    return run.status === 'Passed';
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  statusLabel(status: string | null | undefined) {
    if (!status) return '-';
    const key = status.replace(/([a-z])([A-Z])/g, '$1-$2').toLowerCase();
    return this.t(`systemAdmin.status.${key}`, status);
  }

  private clearMessages() {
    this.error.set('');
    this.message.set('');
  }
}
