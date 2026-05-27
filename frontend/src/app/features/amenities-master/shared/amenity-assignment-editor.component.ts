import { Component, EventEmitter, Input, Output } from '@angular/core';
import type { AmenityAssignmentRequest, AmenityAssignmentRow, AmenityRow, AmenityStatus } from '../../../core/models/amenity.model';

@Component({
  selector: 'app-amenity-assignment-editor',
  standalone: true,
  imports: [],
  template: `
    <section class="assignment-editor">
      <table class="amenity-grid amenity-assignment-grid">
        <thead>
          <tr>
            <th scope="col" class="col-assignment-amenity">Amenity</th>
            <th scope="col" class="col-flag">Available</th>
            <th scope="col" class="col-flag">Free</th>
            <th scope="col" class="col-charge">Charge</th>
            <th scope="col" class="col-description">Description</th>
            <th scope="col" class="col-order">Order</th>
            <th scope="col" class="col-status">Status</th>
            @if (showActions) {
              <th scope="col" class="col-actions">Actions</th>
            }
          </tr>
        </thead>
        <tbody>
          @for (row of rows; track $index; let index = $index) {
            <tr>
              <td>
                @if (lockAmenity) {
                  <section class="amenity-assignment-name">
                    <strong>{{ row.name || row.amenityName || 'Amenity' }}</strong>
                    @if (row.amenityCode || row.amenityCategoryName) {
                      <span>{{ row.amenityCode }}{{ row.amenityCode && row.amenityCategoryName ? ' - ' : '' }}{{ row.amenityCategoryName }}</span>
                    }
                  </section>
                } @else {
                  <label class="amenity-table-field">
                    <span>Amenity</span>
                    <select class="amenity-select" [value]="row.amenityId" (change)="patch(index, { amenityId: numberValue($event) ?? 0 })">
                      <option [value]="0">Select</option>
                      @for (amenity of amenities; track amenity.amenityId) {
                        <option [value]="amenity.amenityId">{{ amenity.name }}</option>
                      }
                    </select>
                  </label>
                }
              </td>
              <td class="amenity-check-cell">
                <input class="amenity-checkbox" type="checkbox" aria-label="Available" [checked]="row.isAvailable" (change)="patch(index, { isAvailable: checkedValue($event) })" />
              </td>
              <td class="amenity-check-cell">
                <input
                  class="amenity-checkbox"
                  type="checkbox"
                  aria-label="Free"
                  [checked]="row.isFree"
                  (change)="patch(index, { isFree: checkedValue($event), chargeAmount: checkedValue($event) ? null : row.chargeAmount })"
                />
              </td>
              <td>
                <label class="amenity-table-field">
                  <span>Charge</span>
                  <input
                    class="amenity-input"
                    type="number"
                    min="0"
                    [disabled]="row.isFree"
                    [value]="row.chargeAmount ?? ''"
                    (change)="patch(index, { chargeAmount: numberValue($event) })"
                  />
                </label>
              </td>
              <td>
                <label class="amenity-table-field">
                  <span>Description</span>
                  <input class="amenity-input" [value]="row.description ?? ''" (change)="patch(index, { description: textValue($event) })" />
                </label>
              </td>
              <td>
                <label class="amenity-table-field">
                  <span>Order</span>
                  <input class="amenity-input" type="number" min="0" [value]="row.displayOrder ?? index + 1" (change)="patch(index, { displayOrder: numberValue($event) ?? 0 })" />
                </label>
              </td>
              <td>
                <label class="amenity-table-field">
                  <span>Status</span>
                  <select class="amenity-select" [value]="row.status" (change)="patch(index, { status: statusValue($event) })">
                    <option value="Active">Active</option>
                    <option value="Inactive">Inactive</option>
                  </select>
                </label>
              </td>
              @if (showActions) {
                <td class="amenity-actions">
                  <button class="amenity-row-action warn" type="button" (click)="remove(index)">Remove</button>
                </td>
              }
            </tr>
          }
        </tbody>
      </table>

      @if (allowAdd) {
        <button class="amenity-secondary-button" type="button" (click)="add()">Add Amenity</button>
      }
    </section>
  `,
  styles: [
    `
      .assignment-editor {
        display: grid;
        gap: 12px;
      }

      .amenity-assignment-grid {
        width: 100%;
      }

      .amenity-table-field {
        display: grid;
        gap: 4px;
        width: 100%;
        margin-top: 8px;
      }

      .amenity-table-field span {
        color: #555;
        font-size: 11px;
      }

      .amenity-assignment-name {
        display: grid;
        gap: 3px;
        min-width: 180px;
      }

      .amenity-assignment-name strong {
        color: #062c55;
        font-size: 13px;
        font-weight: 700;
      }

      .amenity-assignment-name span {
        color: #66758a;
        font-size: 11px;
      }
    `,
  ],
})
export class AmenityAssignmentEditorComponent {
  @Input() rows: AmenityAssignmentRow[] = [];
  @Input() amenities: AmenityRow[] = [];
  @Input() allowAdd = true;
  @Input() lockAmenity = false;
  @Input() showActions = true;
  @Input() showDisplayOrder = true;
  @Output() rowsChange = new EventEmitter<AmenityAssignmentRow[]>();

  add() {
    this.rowsChange.emit([
      ...this.rows,
      {
        amenityId: 0,
        isAvailable: true,
        isFree: true,
        chargeAmount: null,
        description: '',
        displayOrder: this.rows.length + 1,
        status: 'Active',
      },
    ]);
  }

  patch(index: number, patch: Partial<AmenityAssignmentRow>) {
    this.rowsChange.emit(this.rows.map((row, rowIndex) => (rowIndex === index ? { ...row, ...patch } : row)));
  }

  remove(index: number) {
    this.rowsChange.emit(this.rows.filter((_, rowIndex) => rowIndex !== index));
  }

  numberValue(event: Event): number | null {
    const value = (event.target as HTMLInputElement | HTMLSelectElement).value;
    return value === '' ? null : Number(value);
  }

  textValue(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }

  checkedValue(event: Event): boolean {
    return (event.target as HTMLInputElement).checked;
  }

  statusValue(event: Event): AmenityStatus {
    return (event.target as HTMLSelectElement).value as AmenityStatus;
  }
}

export function toAssignmentRequest(rows: AmenityAssignmentRow[]): AmenityAssignmentRequest[] {
  return rows
    .filter(row => row.amenityId > 0)
    .map(row => ({
      amenityId: row.amenityId,
      isAvailable: row.isAvailable,
      isFree: row.isFree,
      chargeAmount: row.isFree ? null : row.chargeAmount ?? null,
      description: row.description ?? null,
      displayOrder: row.displayOrder ?? 0,
      status: (row.status || 'Active') as AmenityStatus,
    }));
}

export function assignmentValidationMessage(rows: AmenityAssignmentRow[]): string | null {
  const selected = rows.filter(row => row.amenityId > 0);
  const duplicate = selected.find((row, index) => selected.findIndex(other => other.amenityId === row.amenityId) !== index);
  if (duplicate) return 'Duplicate amenity assignments are not allowed.';
  if (selected.some(row => !row.isFree && (row.chargeAmount == null || row.chargeAmount < 0))) {
    return 'Paid assignments require a charge amount of 0 or more.';
  }
  return null;
}
