import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { LinenCategory, LinenItem, SaveLinenCategoryRequest, SaveLinenItemRequest } from '../../core/models/linen-laundry.model';
import { ACTIVE_STATUSES, LinenRoutedPageBase, money, statusClass } from './linen-shared';

@Component({
  selector: 'app-linen-item-master-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  styleUrls: ['./linen-pages.css'],
  template: `
    <section class="linen-page">
      <header class="linen-heading">
        <section>
          <p>Housekeeping & Maintenance</p>
          <h1>Linen Item Master</h1>
          <span>Maintain categories, SKUs, replacement values, and reusable flags</span>
        </section>
        <section class="linen-heading-actions">
          <label>
            <span>Hotel</span>
            <select [ngModel]="hotelId" (ngModelChange)="changeHotel($event)" [disabled]="!hotels.length">
              <option value="">Select hotel</option>
              @for (hotel of hotels; track hotel.hotelId) {
                <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
              }
            </select>
          </label>
          <button type="button" class="linen-button primary" (click)="load()" [disabled]="loading || !hotelId">Refresh</button>
        </section>
      </header>

      @if (errorMessage) {
        <section class="linen-alert">{{ errorMessage }}</section>
      }

      <section class="linen-workspace">
        <section class="linen-panel linen-form">
          <header><h2>Category</h2><button type="button" class="linen-button primary" (click)="saveCategory()" [disabled]="loading || !hotelId">Save</button></header>
          <section class="linen-form-grid">
            <label><span>Code</span><input [(ngModel)]="categoryForm.categoryCode" /></label>
            <label><span>Name</span><input [(ngModel)]="categoryForm.categoryName" /></label>
            <label><span>Status</span><select [(ngModel)]="categoryForm.status">@for (status of activeStatuses; track status) { <option [value]="status">{{ status }}</option> }</select></label>
            <label class="linen-wide"><span>Description</span><input [(ngModel)]="categoryForm.description" /></label>
          </section>

          <section class="linen-table-wrap">
            <table>
              <thead><tr><th>Code</th><th>Name</th><th>Status</th><th></th></tr></thead>
              <tbody>
                @for (category of categories; track category.linenItemCategoryId) {
                  <tr>
                    <td><strong>{{ category.categoryCode }}</strong></td>
                    <td>{{ category.categoryName }}</td>
                    <td><span class="linen-badge" [ngClass]="badgeClass(category.status)">{{ category.status }}</span></td>
                    <td><button type="button" class="linen-button" (click)="editCategory(category)">Edit</button></td>
                  </tr>
                } @empty {
                  <tr><td colspan="4" class="linen-empty">{{ loading ? 'Loading categories' : 'No categories' }}</td></tr>
                }
              </tbody>
            </table>
          </section>
        </section>

        <section class="linen-panel linen-form">
          <header><h2>Item</h2><button type="button" class="linen-button primary" (click)="saveItem()" [disabled]="loading || !hotelId">Save</button></header>
          <section class="linen-form-grid">
            <label><span>Category ID</span><input [(ngModel)]="itemForm.linenItemCategoryId" /></label>
            <label><span>Code</span><input [(ngModel)]="itemForm.itemCode" /></label>
            <label><span>Name</span><input [(ngModel)]="itemForm.itemName" /></label>
            <label><span>UOM</span><input [(ngModel)]="itemForm.unitOfMeasure" /></label>
            <label><span>Standard Issue</span><input type="number" min="0" step="0.001" [(ngModel)]="itemForm.standardIssueQty" /></label>
            <label><span>Replacement Cost</span><input type="number" min="0" step="0.01" [(ngModel)]="itemForm.replacementCost" /></label>
            <label><span>Life Cycles</span><input type="number" min="0" step="1" [(ngModel)]="itemForm.expectedLifeCycles" /></label>
            <label><span>Status</span><select [(ngModel)]="itemForm.status">@for (status of activeStatuses; track status) { <option [value]="status">{{ status }}</option> }</select></label>
            <label class="linen-check"><input type="checkbox" [(ngModel)]="itemForm.reusable" /> Reusable</label>
            <label class="linen-check"><input type="checkbox" [(ngModel)]="itemForm.trackSerialNumber" /> Track serial</label>
          </section>
        </section>
      </section>

      <section class="linen-panel">
        <header><h2>Items</h2><label><span>Search</span><input [(ngModel)]="search" (keyup.enter)="load()" /></label></header>
        <section class="linen-table-wrap">
          <table>
            <thead><tr><th>Code</th><th>Name</th><th>Category</th><th>UOM</th><th>Replacement</th><th>Status</th><th></th></tr></thead>
            <tbody>
              @for (item of items; track item.linenItemId) {
                <tr>
                  <td><strong>{{ item.itemCode }}</strong></td>
                  <td>{{ item.itemName }}</td>
                  <td>{{ item.categoryName }}</td>
                  <td>{{ item.unitOfMeasure }}</td>
                  <td>{{ formatMoney(item.replacementCost) }}</td>
                  <td><span class="linen-badge" [ngClass]="badgeClass(item.status)">{{ item.status }}</span></td>
                  <td><button type="button" class="linen-button" (click)="editItem(item)">Edit</button></td>
                </tr>
              } @empty {
                <tr><td colspan="7" class="linen-empty">{{ loading ? 'Loading items' : 'No items' }}</td></tr>
              }
            </tbody>
          </table>
        </section>
      </section>
    </section>
  `,
})
export class LinenItemMasterPageComponent extends LinenRoutedPageBase {
  activeStatuses = ACTIVE_STATUSES;
  categories: LinenCategory[] = [];
  items: LinenItem[] = [];
  search = '';
  editingCategoryId: string | null = null;
  editingItemId: string | null = null;
  categoryForm: SaveLinenCategoryRequest = { categoryCode: '', categoryName: '', description: null, status: 'Active' };
  itemForm: SaveLinenItemRequest = {
    linenItemCategoryId: '',
    itemCode: '',
    itemName: '',
    unitOfMeasure: 'Piece',
    standardIssueQty: null,
    replacementCost: 0,
    expectedLifeCycles: null,
    reusable: true,
    trackSerialNumber: false,
    status: 'Active',
  };

  override load() {
    if (!this.hotelId) return;
    this.setBusy(this.service.categories(this.hotelId, { pageSize: 200 }), page => {
      this.categories = page.items;
    });
    this.service.items(this.hotelId, { search: this.search, pageSize: 200 }).subscribe({
      next: page => {
        this.items = page.items;
      },
      error: error => {
        this.errorMessage = String(error?.error?.message ?? 'Unable to load linen items.');
      },
    });
  }

  saveCategory() {
    this.setBusy(this.service.saveCategory(this.hotelId, this.categoryForm, this.editingCategoryId), () => {
      this.categoryForm = { categoryCode: '', categoryName: '', description: null, status: 'Active' };
      this.editingCategoryId = null;
      this.load();
    });
  }

  saveItem() {
    this.setBusy(this.service.saveItem(this.hotelId, this.itemForm, this.editingItemId), () => {
      this.itemForm = { linenItemCategoryId: '', itemCode: '', itemName: '', unitOfMeasure: 'Piece', standardIssueQty: null, replacementCost: 0, expectedLifeCycles: null, reusable: true, trackSerialNumber: false, status: 'Active' };
      this.editingItemId = null;
      this.load();
    });
  }

  editCategory(category: LinenCategory) {
    this.editingCategoryId = category.linenItemCategoryId;
    this.categoryForm = { categoryCode: category.categoryCode, categoryName: category.categoryName, description: category.description, status: category.status };
  }

  editItem(item: LinenItem) {
    this.editingItemId = item.linenItemId;
    this.itemForm = { linenItemCategoryId: item.linenItemCategoryId, itemCode: item.itemCode, itemName: item.itemName, unitOfMeasure: item.unitOfMeasure, standardIssueQty: item.standardIssueQty, replacementCost: item.replacementCost, expectedLifeCycles: item.expectedLifeCycles, reusable: item.reusable, trackSerialNumber: item.trackSerialNumber, status: item.status };
  }

  formatMoney(value: number | null | undefined) {
    return money(value);
  }

  badgeClass(status: string | null | undefined) {
    return statusClass(status);
  }
}
