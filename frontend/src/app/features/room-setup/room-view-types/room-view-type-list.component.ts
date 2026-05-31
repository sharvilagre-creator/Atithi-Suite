import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { RoomApiService } from '../../../core/services/room-api.service';
import type { RoomViewType, UpsertRoomViewTypeRequest } from '../../../core/models/room-setup.model';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-room-view-type-list',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" #searchBox [placeholder]="'roomSetup.searchViewTypes' | t" [attr.aria-label]="'roomSetup.searchViewTypes' | t" [value]="search" (keyup.enter)="applySearch(searchBox.value)" />
        </label>
        <section></section>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="applySearch(searchBox.value)">{{ 'common.search' | t }}</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">{{ 'roomSetup.addViewType' | t }}</button>
        </section>
      </header>

      @if (rows.length === 0) {
        <app-amenity-empty-state [title]="'roomSetup.noViewTypesFound' | t" [message]="'roomSetup.emptyViewTypes' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll" tabindex="0" [attr.aria-label]="'roomViewType.table' | t">
            <table class="amenity-grid room-setup-grid">
              <thead>
                <tr>
                  <th scope="col" class="col-code">{{ 'roomSetup.code' | t }}</th>
                  <th scope="col" class="col-name">{{ 'roomSetup.name' | t }}</th>
                  <th scope="col" class="col-description">{{ 'common.description' | t }}</th>
                  <th scope="col" class="col-order">{{ 'roomSetup.order' | t }}</th>
                  <th scope="col" class="col-status">{{ 'common.status' | t }}</th>
                  <th scope="col" class="col-actions">{{ 'common.actions' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (row of rows; track row.id) {
                  <tr>
                    <td>{{ row.viewTypeCode }}</td>
                    <td>{{ row.viewTypeName }}</td>
                    <td>{{ row.description || '-' }}</td>
                    <td>{{ row.displayOrder }}</td>
                    <td>{{ statusTranslationKey(row.status) | t }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ 'common.edit' | t }}</button>
                      <button class="amenity-row-action warn" type="button" (click)="deactivate(row)">{{ 'roomSetup.deactivate' | t }}</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="size" [pageSizeOptions]="[8, 20, 50, 100]" (page)="changePage($event)" />
        </section>
      }

      @if (dialogOpen) {
        <section class="amenity-modal-backdrop">
          <section class="amenity-modal">
            <h3 class="amenity-modal-title">{{ (editingId ? 'roomSetup.editViewType' : 'roomSetup.addViewType') | t }}</h3>
            <form class="amenity-dialog-form" [formGroup]="form" (ngSubmit)="save()">
              <section class="amenity-modal-body">
                <label class="amenity-field"><span>{{ 'roomSetup.code' | t }} <span class="room-required">*</span></span><input class="amenity-input" formControlName="viewTypeCode" /></label>
                <label class="amenity-field"><span>{{ 'roomSetup.name' | t }} <span class="room-required">*</span></span><input class="amenity-input" formControlName="viewTypeName" /></label>
                <label class="amenity-field"><span>{{ 'common.description' | t }}</span><textarea class="amenity-input" formControlName="description"></textarea></label>
                <label class="amenity-field"><span>{{ 'common.displayOrder' | t }}</span><input class="amenity-input" type="number" formControlName="displayOrder" /></label>
                <label class="amenity-field"><span>{{ 'common.status' | t }}</span><select class="amenity-select" formControlName="status"><option value="Active">{{ 'roomType.active' | t }}</option><option value="Inactive">{{ 'roomType.inactive' | t }}</option></select></label>
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog()">{{ 'common.cancel' | t }}</button>
                <button class="amenity-primary-button" type="submit">{{ 'common.save' | t }}</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
})
export class RoomViewTypeListComponent implements OnInit {
  private readonly api = inject(RoomApiService);
  private readonly fb = inject(FormBuilder);

  readonly form = this.fb.nonNullable.group({
    viewTypeCode: ['', Validators.required],
    viewTypeName: ['', Validators.required],
    description: [''],
    displayOrder: [0],
    status: ['Active'],
  });
  rows: RoomViewType[] = [];
  search = '';
  editingId: number | null = null;
  dialogOpen = false;
  page = 1;
  size = 8;
  totalCount = 0;

  ngOnInit() { this.load(); }
  load() {
    this.api.listRoomViewTypes({ page: this.page, size: this.size, search: this.search, sort: 'displayOrder:asc' }).subscribe(result => {
      this.rows = result.items;
      this.totalCount = result.totalCount;
    });
  }
  applySearch(search: string) { this.search = search.trim(); this.page = 1; this.load(); }
  changePage(event: AmenityPageEvent) { this.page = event.pageIndex + 1; this.size = event.pageSize; this.load(); }
  openDialog() { this.reset(); this.dialogOpen = true; }
  closeDialog() { this.dialogOpen = false; this.reset(); }
  save() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const request: UpsertRoomViewTypeRequest = this.form.getRawValue();
    const afterSave = () => { this.closeDialog(); this.load(); };
    if (this.editingId) {
      this.api.updateRoomViewType(this.editingId, request).subscribe(afterSave);
    } else {
      this.api.createRoomViewType(request).subscribe(afterSave);
    }
  }
  edit(row: RoomViewType) { this.editingId = row.id; this.form.patchValue({ ...row, description: row.description ?? '' }); this.dialogOpen = true; }
  deactivate(row: RoomViewType) { this.api.deleteRoomViewType(row.id).subscribe(() => this.load()); }
  statusTranslationKey(status: string) { return status === 'Inactive' ? 'roomType.inactive' : 'roomType.active'; }
  reset() { this.editingId = null; this.form.reset({ viewTypeCode: '', viewTypeName: '', description: '', displayOrder: 0, status: 'Active' }); }
}
