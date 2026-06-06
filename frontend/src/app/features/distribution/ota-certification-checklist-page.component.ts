import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import type { Observable } from 'rxjs';
import type { OtaGoLiveChecklist, OtaGoLiveChecklistDetail } from '../../core/models/ota-go-live-readiness.model';
import { OtaGoLiveReadinessService } from '../../core/services/ota-go-live-readiness.service';

@Component({
  selector: 'app-ota-certification-checklist-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Certification Checklist</h1>
          <p>{{ detail?.connectionName || 'No checklist selected' }}</p>
        </section>
        <section class="ota-actions">
          <select [(ngModel)]="checklistId" (change)="loadDetail()">
            <option value="">Select checklist</option>
            <option *ngFor="let row of checklists" [value]="row.checklistId">{{ row.connectionName }} - {{ row.checklistStatus }}</option>
          </select>
          <button type="button" class="ota-button primary" (click)="validate()">Validate</button>
          <button type="button" class="ota-button" (click)="approve()">Approve</button>
          <button type="button" class="ota-button" (click)="markLive()">Live</button>
          <button type="button" class="ota-button danger" (click)="suspend()">Suspend</button>
        </section>
      </header>

      <section class="ota-metrics" *ngIf="detail">
        <article><span>Score</span><strong>{{ detail.readinessScore }}%</strong></article>
        <article><span>Status</span><strong>{{ detail.checklistStatus }}</strong></article>
        <article><span>Required</span><strong>{{ detail.requiredPassedItems }} / {{ detail.requiredItems }}</strong></article>
        <article><span>Failed</span><strong>{{ detail.failedItems + detail.blockedItems }}</strong></article>
      </section>

      <section class="ota-panel" *ngIf="detail">
        <h2>Checks</h2>
        <div class="ota-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Requirement</th>
                <th>Category</th>
                <th>Required</th>
                <th>Status</th>
                <th>Evidence</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let item of detail.items">
                <td>{{ item.requirement }}</td>
                <td>{{ item.category }}</td>
                <td>{{ item.isRequired ? 'Yes' : 'No' }}</td>
                <td><span class="ota-badge" [class.pass]="item.itemStatus === 'Passed'" [class.fail]="item.itemStatus === 'Failed'">{{ item.itemStatus }}</span></td>
                <td>{{ item.failureReason || item.evidence || '-' }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="ota-panel" *ngIf="detail">
        <h2>History</h2>
        <div class="timeline">
          <article *ngFor="let item of detail.history">
            <strong>{{ item.action }}</strong>
            <span>{{ item.fromStatus || '-' }} -> {{ item.toStatus || '-' }}</span>
            <small>{{ item.createdOnUtc | date: 'short' }}</small>
            <p *ngIf="item.note">{{ item.note }}</p>
          </article>
        </div>
      </section>

      <p *ngIf="message" class="ota-message">{{ message }}</p>
    </section>
  `,
  styles: [`
    .ota-page { display: grid; gap: 16px; padding: 16px; color: #172033; }
    .ota-toolbar, .ota-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .ota-toolbar { display: flex; justify-content: space-between; gap: 12px; align-items: end; flex-wrap: wrap; }
    .ota-actions { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; }
    h1, h2, p { margin: 0; } h1 { font-size: 22px; } h2 { font-size: 16px; margin-bottom: 12px; }
    p, td, span, small { color: #66768a; font-size: 12px; }
    select, button { min-height: 36px; border: 1px solid #cbd8e6; border-radius: 6px; background: #fff; padding: 0 10px; }
    .ota-button.primary { background: #1458d4; border-color: #1458d4; color: #fff; } .ota-button.danger { color: #a0272a; }
    .ota-metrics { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; }
    .ota-metrics article { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 14px; display: grid; gap: 6px; }
    .ota-metrics strong { color: #172033; font-size: 20px; }
    .ota-table-wrap { overflow-x: auto; } table { width: 100%; border-collapse: collapse; min-width: 760px; }
    th, td { border-bottom: 1px solid #edf2f7; padding: 10px; text-align: left; } th { color: #52657c; font-size: 11px; text-transform: uppercase; }
    .ota-badge { display: inline-flex; border-radius: 999px; padding: 3px 8px; background: #e8f0ff; color: #1458d4; font-weight: 800; }
    .ota-badge.pass { background: #e8f7ee; color: #107a3d; } .ota-badge.fail { background: #ffe8e8; color: #a0272a; }
    .timeline { display: grid; gap: 10px; } .timeline article { border-left: 3px solid #d7e1ec; padding-left: 12px; display: grid; gap: 3px; }
    .ota-message { color: #1458d4; font-weight: 800; }
    @media (max-width: 760px) { .ota-metrics { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
  `],
})
export class OtaCertificationChecklistPageComponent implements OnInit {
  private readonly service = inject(OtaGoLiveReadinessService);
  private readonly route = inject(ActivatedRoute);

  checklists: OtaGoLiveChecklist[] = [];
  detail: OtaGoLiveChecklistDetail | null = null;
  checklistId = '';
  message = '';

  ngOnInit() {
    this.checklistId = this.route.snapshot.queryParamMap.get('checklistId') || '';
    this.service.checklists({ pageSize: 100 }).subscribe(result => {
      this.checklists = result.items;
      this.checklistId ||= this.checklists[0]?.checklistId || '';
      this.loadDetail();
    });
  }

  loadDetail() {
    if (!this.checklistId) return;
    this.service.checklist(this.checklistId).subscribe(result => (this.detail = result));
  }

  validate() {
    this.call(() => this.service.runValidation(this.checklistId));
  }

  approve() {
    this.call(() => this.service.approve(this.checklistId));
  }

  markLive() {
    this.call(() => this.service.markLive(this.checklistId));
  }

  suspend() {
    this.call(() => this.service.suspend(this.checklistId));
  }

  private call(factory: () => Observable<{ message: string }>) {
    if (!this.checklistId) return;
    factory().subscribe(result => {
      this.message = result.message;
      this.loadDetail();
    });
  }
}
