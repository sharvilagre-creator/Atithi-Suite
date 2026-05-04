import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import type { AmenityCategoryRow, AmenityForm, AmenityLevel, AmenityRow, AmenityStatus } from '../../../core/models/amenity.model';

@Component({
  selector: 'app-amenity-dialog',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <section class="amenity-modal-backdrop" role="presentation" (click)="cancel.emit()">
      <section class="amenity-modal amenity-edit-modal" role="dialog" aria-modal="true" [attr.aria-label]="amenity ? 'Edit Amenity' : 'Add Amenity'" (click)="$event.stopPropagation()">
        <h2 class="amenity-modal-title">{{ amenity ? 'Edit Amenity' : 'Add Amenity' }}</h2>
        <form [formGroup]="form" (ngSubmit)="submit()" class="amenity-dialog-form">
          <section class="amenity-modal-body">
            <section class="dialog-grid">
              <label class="amenity-field">
                <span>Amenity Code</span>
                <input class="amenity-input" formControlName="amenityCode" maxlength="50" />
                @if (form.controls.amenityCode.touched && form.controls.amenityCode.invalid) {
                  <small class="amenity-error">Code is required</small>
                }
              </label>

              <label class="amenity-field">
                <span>Name</span>
                <input class="amenity-input" formControlName="name" maxlength="150" />
                @if (form.controls.name.touched && form.controls.name.invalid) {
                  <small class="amenity-error">Name is required</small>
                }
              </label>

              <label class="amenity-field">
                <span>Category</span>
                <select class="amenity-select" formControlName="amenityCategoryId">
                  <option [ngValue]="null">No category</option>
                  @for (category of categories; track category.id) {
                    <option [ngValue]="category.id">{{ category.categoryName }}</option>
                  }
                </select>
              </label>

              <label class="amenity-field">
                <span>Level</span>
                <select class="amenity-select" formControlName="amenityLevel">
                  <option value="Hotel">Hotel</option>
                  <option value="RoomType">Room Type</option>
                  <option value="Both">Both</option>
                </select>
              </label>

              <label class="amenity-field">
                <span>Icon</span>
                <input class="amenity-input" formControlName="icon" maxlength="80" />
              </label>

              <label class="amenity-field">
                <span>Display Order</span>
                <input class="amenity-input" type="number" min="0" formControlName="displayOrder" />
                @if (form.controls.displayOrder.touched && form.controls.displayOrder.invalid) {
                  <small class="amenity-error">Display order must be 0 or more</small>
                }
              </label>

              <label class="amenity-check-label">
                <input type="checkbox" formControlName="isChargeable" />
                <span>Chargeable by default</span>
              </label>

              <label class="amenity-field">
                <span>Default Charge</span>
                <input class="amenity-input" type="number" min="0" formControlName="defaultChargeAmount" />
                @if (form.controls.defaultChargeAmount.touched && form.controls.defaultChargeAmount.invalid) {
                  <small class="amenity-error">Charge must be 0 or more</small>
                }
              </label>

              <label class="amenity-field">
                <span>Status</span>
                <select class="amenity-select" formControlName="status">
                  <option value="Active">Active</option>
                  <option value="Inactive">Inactive</option>
                </select>
              </label>

              <label class="amenity-field span-2">
                <span>Description</span>
                <textarea class="amenity-input" formControlName="description" rows="3"></textarea>
              </label>
            </section>
          </section>

          <footer class="amenity-modal-actions">
            <button class="amenity-cancel-button" type="button" (click)="cancel.emit()">Cancel</button>
            <button class="amenity-primary-button" type="submit">Save</button>
          </footer>
        </form>
      </section>
    </section>
  `,
  styles: [
    `
      .dialog-grid {
        display: grid;
        grid-template-columns: repeat(3, minmax(220px, 1fr));
        gap: 14px 18px;
        width: 100%;
        max-width: 100%;
        box-sizing: border-box;
      }

      .span-2 {
        grid-column: 1 / -1;
      }

      @media (max-width: 900px) {
        .dialog-grid {
          grid-template-columns: repeat(2, minmax(220px, 1fr));
        }
      }

      @media (max-width: 680px) {
        .dialog-grid {
          grid-template-columns: 1fr;
          width: 100%;
        }
      }
    `,
  ],
})
export class AmenityDialogComponent implements OnChanges {
  @Input() amenity: AmenityRow | null = null;
  @Input() categories: AmenityCategoryRow[] = [];
  @Output() saved = new EventEmitter<AmenityForm>();
  @Output() cancel = new EventEmitter<void>();

  private readonly fb = inject(FormBuilder);

  readonly form = this.fb.group({
    amenityCode: ['', Validators.required],
    name: ['', Validators.required],
    amenityCategoryId: [null as number | null],
    amenityLevel: ['Both' as AmenityLevel, Validators.required],
    icon: [''],
    description: [''],
    isChargeable: [false],
    defaultChargeAmount: [null as number | null, Validators.min(0)],
    displayOrder: [0, [Validators.required, Validators.min(0)]],
    status: ['Active' as AmenityStatus, Validators.required],
  });

  ngOnChanges(changes: SimpleChanges) {
    if (changes['amenity']) this.resetForm();
  }

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const payload: AmenityForm = {
      amenityCode: value.amenityCode ?? '',
      name: value.name ?? '',
      amenityCategoryId: value.amenityCategoryId ?? null,
      amenityLevel: value.amenityLevel ?? 'Both',
      icon: value.icon ?? '',
      description: value.description ?? '',
      isChargeable: Boolean(value.isChargeable),
      defaultChargeAmount: value.isChargeable ? value.defaultChargeAmount : null,
      displayOrder: value.displayOrder ?? 0,
      status: value.status ?? 'Active',
    };
    this.saved.emit(payload);
  }

  private resetForm() {
    const amenity = this.amenity;
    this.form.reset({
      amenityCode: amenity?.amenityCode ?? '',
      name: amenity?.name ?? '',
      amenityCategoryId: amenity?.amenityCategoryId ?? null,
      amenityLevel: (amenity?.amenityLevel ?? 'Both') as AmenityLevel,
      icon: amenity?.icon ?? '',
      description: amenity?.description ?? '',
      isChargeable: amenity?.isChargeable ?? false,
      defaultChargeAmount: amenity?.defaultChargeAmount ?? null,
      displayOrder: amenity?.displayOrder ?? 0,
      status: (amenity?.status ?? 'Active') as AmenityStatus,
    });
  }
}
