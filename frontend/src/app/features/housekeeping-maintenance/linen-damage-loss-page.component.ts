import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DOCUMENT_STATUSES, LinenDocumentWorkflowBase, LINEN_DOCUMENT_WORKFLOW_TEMPLATE, type LinenDocumentWorkflowConfig } from './linen-shared';

@Component({
  selector: 'app-linen-damage-loss-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  styleUrls: ['./linen-pages.css'],
  template: LINEN_DOCUMENT_WORKFLOW_TEMPLATE,
})
export class LinenDamageLossPageComponent extends LinenDocumentWorkflowBase {
  readonly documentStatuses = DOCUMENT_STATUSES;
  readonly config: LinenDocumentWorkflowConfig = {
    title: 'Linen Damage & Loss',
    subtitle: 'Record damage, losses, write-offs, approvals, recovery amounts, and guest charges',
    documentType: 'damage-loss',
    lineMode: 'damage',
    showRoom: true,
    showFloor: false,
    showBooking: true,
    showSource: true,
    showFromTo: false,
    showLaundry: false,
    showDestinations: false,
    showIssue: false,
    showDamage: true,
  };
}
