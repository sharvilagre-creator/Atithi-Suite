import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { ReadinessChecklistItem, ReadinessChecklistRun } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { AmenityPagerComponent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-readiness-checklists-page',
  standalone: true,
  imports: [FormsModule, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>Readiness Checklists</h4>
        <input aria-label="Environment" [(ngModel)]="environmentName" placeholder="Environment" />
        <input aria-label="Checklist type" [(ngModel)]="checklistType" placeholder="Checklist type" />
        <select aria-label="Status" [(ngModel)]="status">
          <option value="">All</option>
          <option value="InProgress">In Progress</option>
          <option value="Passed">Passed</option>
          <option value="Approved">Approved</option>
          <option value="Failed">Failed</option>
        </select>
        <button type="button" (click)="load()">Refresh</button>
        <button type="button" (click)="createRun()">New Run</button>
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
              <th>Environment</th>
              <th>Checklist</th>
              <th>Status</th>
              <th>Started</th>
              <th>Approved</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            @for (run of runs(); track run.id) {
              <tr [class.selected-row]="selectedRun()?.id === run.id">
                <td>{{ run.environmentName }}</td>
                <td>{{ run.checklistType }}</td>
                <td><span class="status-pill" [class.off]="run.status !== 'Approved'">{{ run.status }}</span></td>
                <td>{{ run.startedOnUtc }}</td>
                <td>{{ run.approvedOnUtc || '-' }}</td>
                <td class="system-admin-actions">
                  <button type="button" (click)="selectRun(run)">Items</button>
                  <button type="button" [disabled]="!canApprove(run)" (click)="approve(run)">Approve</button>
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
                  <th>Category</th>
                  <th>Item</th>
                  <th>Status</th>
                  <th>Evidence</th>
                  <th>Notes</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (item of items(); track item.id) {
                  <tr>
                    <td>{{ item.category }}</td>
                    <td>{{ item.title }}</td>
                    <td>
                      <select [ngModel]="item.status" (ngModelChange)="patchItem(item, { status: $event })" aria-label="Item status">
                        <option value="Pending">Pending</option>
                        <option value="Passed">Passed</option>
                        <option value="Failed">Failed</option>
                        <option value="Waived">Waived</option>
                      </select>
                    </td>
                    <td><input [ngModel]="item.evidenceUrl || ''" (ngModelChange)="patchItem(item, { evidenceUrl: $event })" aria-label="Evidence URL" /></td>
                    <td><input [ngModel]="item.notes || ''" (ngModelChange)="patchItem(item, { notes: $event })" aria-label="Notes" /></td>
                    <td><button type="button" (click)="saveItem(item)">Save</button></td>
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
        this.message.set('Checklist run created.');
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
        this.message.set('Checklist item saved.');
        this.patchItem(item, saved);
      },
      error: err => this.error.set(this.api.standardErrorMessage(err)),
    });
  }

  approve(run: ReadinessChecklistRun) {
    this.clearMessages();
    this.api.approveReadinessChecklistRun(run.id, { notes: 'Approved from System Administration' }).subscribe({
      next: approved => {
        this.message.set('Checklist run approved.');
        this.runs.update(runs => runs.map(existing => existing.id === approved.id ? approved : existing));
        this.selectedRun.update(current => current?.id === approved.id ? approved : current);
      },
      error: err => this.error.set(this.api.standardErrorMessage(err)),
    });
  }

  canApprove(run: ReadinessChecklistRun) {
    return run.status === 'Passed';
  }

  private clearMessages() {
    this.error.set('');
    this.message.set('');
  }
}
