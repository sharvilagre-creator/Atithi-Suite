import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DOCUMENT_STATUSES, LinenDocumentWorkflowBase, LINEN_DOCUMENT_WORKFLOW_TEMPLATE, type LinenDocumentWorkflowConfig } from './linen-shared';

@Component({
  selector: 'app-laundry-outward-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  styleUrls: ['./linen-pages.css'],
  template: LINEN_DOCUMENT_WORKFLOW_TEMPLATE,
})
export class LaundryOutwardPageComponent extends LinenDocumentWorkflowBase {
  readonly documentStatuses = DOCUMENT_STATUSES;
  readonly config: LinenDocumentWorkflowConfig = {
    title: 'Laundry Outwards',
    subtitle: 'Send dirty linen to internal or external laundry and track pending returns',
    documentType: 'laundry-outwards',
    lineMode: 'outward',
    showRoom: false,
    showFloor: false,
    showBooking: false,
    showSource: false,
    showFromTo: true,
    showLaundry: true,
    showDestinations: false,
    showIssue: false,
    showDamage: false,
  };
}
