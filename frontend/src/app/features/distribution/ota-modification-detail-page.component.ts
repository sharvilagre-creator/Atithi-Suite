import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type { Observable } from 'rxjs';
import type { OtaModificationReviewDetail } from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-ota-modification-detail-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <a routerLink="/admin/distribution/ota-modifications" class="ota-link">Back</a>
          <h1>{{ detail?.externalReservationId || 'OTA Modification' }}</h1>
          <p>{{ detail?.modificationType || '-' }} / {{ detail?.riskLevel || '-' }} / {{ detail?.reviewStatus || '-' }}</p>
        </section>
        <section class="ota-actions">
          <label class="ota-note">
            <span>Audit note</span>
            <textarea [(ngModel)]="decisionNote" name="decisionNote" rows="2"></textarea>
          </label>
          <button type="button" class="ota-button" (click)="validate()">Validate</button>
          <button type="button" class="ota-button" [disabled]="!canApprove()" (click)="approve()">Approve</button>
          <button type="button" class="ota-button primary" [disabled]="!canApply()" (click)="apply()">Apply</button>
          <button type="button" class="ota-button" [disabled]="!canRetry()" (click)="retry()">Retry</button>
          <button type="button" class="ota-button danger" [disabled]="!canReject()" (click)="reject()">Reject</button>
          <button type="button" class="ota-button" [disabled]="!canIgnore()" (click)="ignore()">Ignore</button>
          <button type="button" class="ota-button" (click)="loadRawPayload()">Raw Payload</button>
        </section>
      </header>

      <p *ngIf="message" class="ota-message">{{ message }}</p>

      <section *ngIf="detail && isExpediaDetail()" class="ota-panel expedia-risk">
        <h2>Expedia Review</h2>
        <p>{{ expediaRiskMessage() }}</p>
        <dl>
          <dt>Payment</dt><dd>{{ detail.otaModifiedSnapshot?.paymentCollectType || detail.otaModifiedSnapshot?.expediaBusinessModel || '-' }}</dd>
          <dt>Virtual card</dt><dd>{{ detail.otaModifiedSnapshot?.virtualCardStatus || '-' }}</dd>
          <dt>Confirmation</dt><dd>{{ detail.otaModifiedSnapshot?.providerConfirmationStatus || '-' }}</dd>
          <dt>Provider modified</dt><dd>{{ detail.externalModifiedOnUtc ? (detail.externalModifiedOnUtc | date: 'short') : '-' }}</dd>
        </dl>
      </section>

      <section *ngIf="detail && isGoMmtDetail()" class="ota-panel go-mmt-risk">
        <h2>Go-MMT Review</h2>
        <dl>
          <dt>Package</dt><dd>{{ detail.otaModifiedSnapshot?.externalPackageCode || '-' }}</dd>
          <dt>Payment</dt><dd>{{ detail.otaModifiedSnapshot?.goMmtPaymentStatus || detail.otaModifiedSnapshot?.paymentCollectType || '-' }}</dd>
          <dt>GST invoice</dt><dd>{{ detail.otaModifiedSnapshot?.goMmtInvoiceStatus || '-' }}</dd>
          <dt>Corporate</dt><dd>{{ detail.otaModifiedSnapshot?.isMyBizBooking ? 'MyBiz' : detail.otaModifiedSnapshot?.isMyPartnerBooking ? 'Partner' : '-' }}</dd>
          <dt>Policy</dt><dd>{{ detail.otaModifiedSnapshot?.cancellationPolicyCode || '-' }}</dd>
        </dl>
      </section>

      <section *ngIf="detail" class="ota-grid">
        <section class="ota-panel">
          <h2>Current PMS</h2>
          <dl>
            <ng-container *ngFor="let row of snapshotRows('currentBookingSnapshot')">
              <dt>{{ row.label }}</dt>
              <dd>{{ row.value || '-' }}</dd>
            </ng-container>
          </dl>
        </section>

        <section class="ota-panel">
          <h2>OTA Modified</h2>
          <dl>
            <ng-container *ngFor="let row of snapshotRows('otaModifiedSnapshot')">
              <dt>{{ row.label }}</dt>
              <dd>{{ row.value || '-' }}</dd>
            </ng-container>
          </dl>
        </section>
      </section>

      <section *ngIf="detail" class="ota-panel">
        <h2>Changes</h2>
        <section class="ota-table-wrap">
          <table class="ota-table">
            <thead>
              <tr>
                <th>Group</th>
                <th>Field</th>
                <th>Old</th>
                <th>New</th>
                <th>Severity</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let change of detail.changes">
                <td>{{ change.changeGroup }}</td>
                <td>{{ change.fieldName }}</td>
                <td>{{ change.oldValue || '-' }}</td>
                <td>{{ change.newValue || '-' }}</td>
                <td><span class="ota-badge" [class.warn]="change.changeSeverity === 'High' || change.changeSeverity === 'Critical'">{{ change.changeSeverity }}</span></td>
              </tr>
            </tbody>
          </table>
        </section>
        <p *ngIf="detail.changes.length === 0" class="ota-empty">No field-level changes were detected.</p>
      </section>

      <section *ngIf="detail" class="ota-grid">
        <section class="ota-panel">
          <h2>Validation</h2>
          <p>{{ detail.validationStatus || 'NotValidated' }}</p>
          <ul>
            <li *ngFor="let error of detail.validationErrors">{{ error.code }}: {{ error.message }}</li>
          </ul>
        </section>
        <section class="ota-panel">
          <h2>Impact</h2>
          <p>{{ detail.impactSummary?.summaryText || 'No impact summary.' }}</p>
          <dl>
            <dt>ARI</dt><dd>{{ detail.impactSummary?.ariImpact ? 'Yes' : 'No' }}</dd>
            <dt>Inventory</dt><dd>{{ detail.impactSummary?.inventoryImpact ? 'Yes' : 'No' }}</dd>
            <dt>Amount</dt><dd>{{ detail.impactSummary?.amountDifference ?? '-' }}</dd>
          </dl>
        </section>
      </section>

      <section *ngIf="detail?.statusHistory?.length" class="ota-panel">
        <h2>Status History</h2>
        <ul>
          <li *ngFor="let item of detail?.statusHistory">{{ item.newStatus }} - {{ item.reason || 'Status changed' }}</li>
        </ul>
      </section>

      <section *ngIf="detail?.rawPayloadJson" class="ota-panel">
        <h2>Raw Payload</h2>
        <pre>{{ detail?.rawPayloadJson }}</pre>
      </section>
    </section>
  `,
  styles: [`
    .ota-page { display: grid; gap: 16px; padding: 16px; }
    .ota-toolbar, .ota-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .ota-toolbar { display: flex; justify-content: space-between; gap: 12px; align-items: center; }
    .ota-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 16px; }
    h1, h2, p, dl { margin: 0; }
    h1 { font-size: 22px; }
    h2 { margin-bottom: 12px; font-size: 16px; }
    p, dt { color: #66768a; font-size: 12px; }
    dl { display: grid; grid-template-columns: minmax(120px, 180px) minmax(0, 1fr); gap: 8px 12px; }
    dt { font-weight: 800; }
    dd { margin: 0; min-width: 0; overflow-wrap: anywhere; }
    .ota-actions { display: flex; flex-wrap: wrap; gap: 8px; }
    .ota-note { display: grid; gap: 4px; min-width: min(260px, 100%); color: #52657c; font-size: 12px; font-weight: 800; }
    .ota-note textarea { min-height: 36px; min-width: 0; border: 1px solid #bfd0df; border-radius: 6px; padding: 7px 9px; resize: vertical; }
    .ota-button { min-height: 34px; border: 1px solid #b9c9da; border-radius: 6px; background: #fff; color: #18324a; font-weight: 800; padding: 7px 11px; cursor: pointer; }
    .ota-button.primary { border-color: #0f6b73; background: #0f6b73; color: #fff; }
    .ota-button.danger { border-color: #c84d4d; color: #8b1f1f; }
    .ota-button:disabled { opacity: 0.55; cursor: not-allowed; }
    .ota-link { color: #0f6b73; font-weight: 800; text-decoration: none; }
    .ota-message { color: #0f6b73; font-weight: 800; }
    .ota-table-wrap { overflow-x: auto; }
    .ota-table { width: 100%; min-width: 760px; border-collapse: collapse; }
    th, td { border-bottom: 1px solid #e3ebf3; padding: 10px; text-align: left; vertical-align: top; }
    th { color: #52657c; font-size: 12px; text-transform: uppercase; }
    .ota-badge { display: inline-flex; min-height: 24px; align-items: center; border: 1px solid #b7d8de; background: #f2fbfc; color: #0f6b73; padding: 2px 8px; font-weight: 900; }
    .ota-badge.warn { border-color: #e7c26c; background: #fff7df; color: #744b00; }
    .ota-empty { margin-top: 12px; }
    ul { margin: 8px 0 0; padding-left: 18px; }
    pre { margin: 0; white-space: pre-wrap; overflow-wrap: anywhere; font-size: 12px; }
    @media (max-width: 760px) { .ota-toolbar, .ota-grid { display: grid; grid-template-columns: 1fr; } }
  `],
})
export class OtaModificationDetailPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);
  private readonly route = inject(ActivatedRoute);

  detail: OtaModificationReviewDetail | null = null;
  message = '';
  decisionNote = '';

  ngOnInit() {
    this.load();
  }

  load() {
    const id = this.reviewId();
    if (!id) return;
    this.ota.modification(id).subscribe({
      next: detail => {
        this.detail = detail;
        this.message = '';
      },
      error: () => (this.message = 'OTA modification could not be loaded.'),
    });
  }

  validate() {
    this.run(this.ota.validateModification(this.reviewId()), 'Validation completed.');
  }

  approve() {
    this.run(this.ota.approveModification(this.reviewId(), this.decisionRequest()), 'Modification approved.');
  }

  apply() {
    this.run(this.ota.applyModification(this.reviewId(), this.applyRequest()), 'Modification applied.');
  }

  reject() {
    const request = this.requiredDecisionRequest('rejecting');
    if (!request) return;
    this.run(this.ota.rejectModification(this.reviewId(), request), 'Modification rejected.');
  }

  ignore() {
    const request = this.requiredDecisionRequest('ignoring');
    if (!request) return;
    this.run(this.ota.ignoreModification(this.reviewId(), request), 'Modification ignored.');
  }

  retry() {
    this.run(this.ota.retryModification(this.reviewId()), 'Modification retry queued.');
  }

  loadRawPayload() {
    const id = this.reviewId();
    if (!id) return;
    this.ota.modification(id, true).subscribe({
      next: detail => {
        this.detail = detail;
        this.message = detail.rawPayloadJson ? 'Raw payload loaded.' : 'Raw payload is not available for this user.';
      },
      error: (error: { error?: { message?: string } }) => (this.message = error?.error?.message || 'Raw payload could not be loaded.'),
    });
  }

  snapshotRows(key: 'currentBookingSnapshot' | 'otaModifiedSnapshot') {
    const snapshot = this.detail?.[key];
    return [
      { label: 'Stay', value: `${snapshot?.checkInDate || '-'} to ${snapshot?.checkoutDate || '-'}` },
      { label: 'Room', value: snapshot?.roomTypeName || snapshot?.externalRoomTypeCode },
      { label: 'Rate', value: snapshot?.ratePlanName || snapshot?.externalRatePlanCode },
      { label: 'Package', value: snapshot?.externalPackageCode },
      { label: 'Guest', value: snapshot?.guestName },
      { label: 'Email', value: snapshot?.guestEmail },
      { label: 'Mobile', value: snapshot?.guestMobile },
      { label: 'Guests', value: `${snapshot?.adults ?? '-'} adults, ${snapshot?.children ?? 0} children` },
      { label: 'Amount', value: snapshot?.totalAmount === undefined || snapshot?.totalAmount === null ? '' : `${snapshot.totalAmount} ${snapshot.currencyCode || ''}` },
      { label: 'Payment', value: snapshot?.paymentCollectType || snapshot?.goMmtPaymentStatus },
      { label: 'Expedia model', value: snapshot?.expediaBusinessModel },
      { label: 'Virtual card', value: snapshot?.virtualCardStatus },
      { label: 'Confirmation', value: snapshot?.providerConfirmationStatus },
      { label: 'GST invoice', value: snapshot?.goMmtInvoiceStatus },
      { label: 'Corporate', value: snapshot?.isMyBizBooking ? 'MyBiz' : snapshot?.isMyPartnerBooking ? 'Partner' : '' },
      { label: 'Policy', value: snapshot?.cancellationPolicyCode },
      { label: 'Request', value: snapshot?.specialRequest },
    ];
  }

  isExpediaDetail() {
    return this.detail?.otaChannelName?.toLowerCase().includes('expedia') ||
      !!this.detail?.otaModifiedSnapshot?.expediaBusinessModel ||
      !!this.detail?.otaModifiedSnapshot?.virtualCardStatus;
  }

  isGoMmtDetail() {
    return this.detail?.otaChannelName?.toLowerCase().includes('makemytrip') ||
      this.detail?.otaChannelName?.toLowerCase().includes('goibibo') ||
      !!this.detail?.otaModifiedSnapshot?.goMmtPaymentStatus ||
      !!this.detail?.otaModifiedSnapshot?.goMmtInvoiceStatus;
  }

  expediaRiskMessage() {
    if (!this.detail) return '';
    if (this.detail.riskLevel === 'Critical') return 'Payment, virtual-card, or lifecycle changes require manual approval before apply.';
    if (this.detail.requiresApproval) return 'Review Expedia stay, rate, and payment changes before applying.';
    return 'This Expedia modification can follow the configured low-risk workflow.';
  }

  canApprove() {
    return !!this.detail && ['NeedsReview', 'Validated'].includes(this.detail.reviewStatus);
  }

  canApply() {
    if (!this.detail) return false;
    if (['Applied', 'Rejected', 'Ignored'].includes(this.detail.reviewStatus)) return false;
    if (this.isExpediaDetail() && this.detail.riskLevel === 'Critical' && this.detail.reviewStatus !== 'Approved') return false;
    if (this.detail.requiresApproval && !['Approved', 'Validated'].includes(this.detail.reviewStatus) && !this.detail.canAutoApply) return false;
    return this.detail.validationStatus !== 'Invalid';
  }

  canRetry() {
    return !!this.detail && ['Failed', 'RetryFailed'].includes(this.detail.reviewStatus);
  }

  canReject() {
    return !!this.detail && !['Applied', 'Rejected', 'Ignored'].includes(this.detail.reviewStatus);
  }

  canIgnore() {
    return !!this.detail && !['Applied', 'Rejected', 'Ignored'].includes(this.detail.reviewStatus);
  }

  private reviewId() {
    return this.route.snapshot.paramMap.get('reviewId') || '';
  }

  private decisionRequest() {
    return {
      remarks: this.decisionNote.trim() || null,
      rowVersion: this.detail?.rowVersion || null,
    };
  }

  private applyRequest() {
    return {
      remarks: this.decisionNote.trim() || null,
      rowVersion: this.detail?.rowVersion || null,
    };
  }

  private requiredDecisionRequest(action: string) {
    const request = this.decisionRequest();
    if (!request.remarks) {
      this.message = `Enter an audit note before ${action} this modification.`;
      return null;
    }

    return request;
  }

  private run(request: Observable<{ success?: boolean; message?: string }>, successMessage: string) {
    request.subscribe({
      next: (result: { success?: boolean; message?: string }) => {
        this.message = result.message || successMessage;
        this.load();
      },
      error: (error: { error?: { message?: string } }) => (this.message = error?.error?.message || 'Action could not be completed.'),
    });
  }
}
