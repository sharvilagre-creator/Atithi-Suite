import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LinenDocumentWorkflowBase, LINEN_DOCUMENT_WORKFLOW_TEMPLATE, DOCUMENT_STATUSES, type LinenDocumentWorkflowConfig } from './linen-shared';

@Component({
  selector: 'app-dirty-linen-collection-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  styleUrls: ['./linen-pages.css'],
  template: LINEN_DOCUMENT_WORKFLOW_TEMPLATE,
})
export class DirtyLinenCollectionPageComponent extends LinenDocumentWorkflowBase {
  readonly documentStatuses = DOCUMENT_STATUSES;
  readonly config: LinenDocumentWorkflowConfig = {
    title: 'Dirty Linen Collections',
    subtitle: 'Draft, post, and cancel dirty linen collected from rooms or stock locations',
    documentType: 'dirty-collections',
    lineMode: 'quantity',
    showRoom: true,
    showFloor: false,
    showBooking: false,
    showSource: true,
    showFromTo: false,
    showLaundry: false,
    showDestinations: true,
    showIssue: false,
    showDamage: false,
  };
}
