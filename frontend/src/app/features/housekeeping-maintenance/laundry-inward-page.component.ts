import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DOCUMENT_STATUSES, LinenDocumentWorkflowBase, LINEN_DOCUMENT_WORKFLOW_TEMPLATE, type LinenDocumentWorkflowConfig } from './linen-shared';

@Component({
  selector: 'app-laundry-inward-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  styleUrls: ['./linen-pages.css'],
  template: LINEN_DOCUMENT_WORKFLOW_TEMPLATE,
})
export class LaundryInwardPageComponent extends LinenDocumentWorkflowBase {
  readonly documentStatuses = DOCUMENT_STATUSES;
  readonly config: LinenDocumentWorkflowConfig = {
    title: 'Laundry Inwards',
    subtitle: 'Receive clean, damaged, lost, and rejected quantities against outward lines',
    documentType: 'laundry-inwards',
    lineMode: 'inward',
    showRoom: false,
    showFloor: false,
    showBooking: false,
    showSource: false,
    showFromTo: false,
    showLaundry: true,
    showDestinations: true,
    showIssue: false,
    showDamage: false,
  };
}
