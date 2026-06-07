import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DOCUMENT_STATUSES, LinenDocumentWorkflowBase, LINEN_DOCUMENT_WORKFLOW_TEMPLATE, type LinenDocumentWorkflowConfig } from './linen-shared';

@Component({
  selector: 'app-linen-issue-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  styleUrls: ['./linen-pages.css'],
  template: LINEN_DOCUMENT_WORKFLOW_TEMPLATE,
})
export class LinenIssuePageComponent extends LinenDocumentWorkflowBase {
  readonly documentStatuses = DOCUMENT_STATUSES;
  readonly config: LinenDocumentWorkflowConfig = {
    title: 'Linen Issues',
    subtitle: 'Issue clean linen from stores to rooms, floor pantries, carts, or departments',
    documentType: 'issues',
    lineMode: 'issue',
    showRoom: true,
    showFloor: true,
    showBooking: false,
    showSource: false,
    showFromTo: true,
    showLaundry: false,
    showDestinations: false,
    showIssue: true,
    showDamage: false,
  };
}
