import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import type { AmenityCategoryForm, AmenityCategoryRow, AmenityStatus } from '../../../core/models/amenity.model';

@Component({
  selector: 'app-amenity-category-dialog',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <section class="amenity-modal-backdrop" role="presentation" (click)="cancel.emit()">
      <section class="amenity-modal category-modal" role="dialog" aria-modal="true" [attr.aria-label]="category ? 'Edit Amenity Category' : 'Add Amenity Category'" (click)="$event.stopPropagation()">
        <h2 class="amenity-modal-title">{{ category ? 'Edit Amenity Category' : 'Add Amenity Category' }}</h2>
        <form [formGroup]="form" (ngSubmit)="submit()" class="amenity-dialog-form">
          <section class="amenity-modal-body">
            <section class="dialog-grid">
              <label class="amenity-field">
                <span>Category Code</span>
                <input class="amenity-input" formControlName="categoryCode" maxlength="50" />
                @if (form.controls.categoryCode.touched && form.controls.categoryCode.invalid) {
                  <small class="amenity-error">Code is required</small>
                }
              </label>

              <label class="amenity-field">
                <span>Category Name</span>
                <input class="amenity-input" formControlName="categoryName" maxlength="150" />
                @if (form.controls.categoryName.touched && form.controls.categoryName.invalid) {
                  <small class="amenity-error">Name is required</small>
                }
              </label>

              <label class="amenity-field span-2">
                <span>Description</span>
                <textarea class="amenity-input" formControlName="description" rows="3"></textarea>
              </label>

              <label class="amenity-field">
                <span>Display Order</span>
                <input class="amenity-input" type="number" min="0" formControlName="displayOrder" />
                @if (form.controls.displayOrder.touched && form.controls.displayOrder.invalid) {
                  <small class="amenity-error">Display order must be 0 or more</small>
                }
              </label>

              <label class="amenity-field">
                <span>Status</span>
                <select class="amenity-select" formControlName="status">
                  <option value="Active">Active</option>
                  <option value="Inactive">Inactive</option>
                </select>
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
        grid-template-columns: repeat(2, minmax(240px, 1fr));
        gap: 14px 18px;
        width: 100%;
        max-width: 100%;
        box-sizing: border-box;
      }

      .span-2 {
        grid-column: 1 / -1;
      }

      @media (max-width: 640px) {
        .dialog-grid {
          grid-template-columns: 1fr;
          width: 100%;
        }
      }
    `,
  ],
})
export class AmenityCategoryDialogComponent implements OnChanges {
  @Input() category: AmenityCategoryRow | null = null;
  @Output() saved = new EventEmitter<AmenityCategoryForm>();
  @Output() cancel = new EventEmitter<void>();

  private readonly fb = inject(FormBuilder);

  readonly form = this.fb.nonNullable.group({
    categoryCode: ['', Validators.required],
    categoryName: ['', Validators.required],
    description: [''],
    displayOrder: [0, [Validators.required, Validators.min(0)]],
    status: ['Active' as AmenityStatus, Validators.required],
  });

  ngOnChanges(changes: SimpleChanges) {
    if (changes['category']) this.resetForm();
  }

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saved.emit(this.form.getRawValue() satisfies AmenityCategoryForm);
  }

  private resetForm() {
    const category = this.category;
    this.form.reset({
      categoryCode: category?.categoryCode ?? '',
      categoryName: category?.categoryName ?? '',
      description: category?.description ?? '',
      displayOrder: category?.displayOrder ?? 0,
      status: (category?.status ?? 'Active') as AmenityStatus,
    });
  }
}
