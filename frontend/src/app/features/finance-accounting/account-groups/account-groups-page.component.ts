import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { AccountGroup, SaveAccountGroupRequest } from '../../../core/models/finance.model';
import { FinanceSetupService } from '../../../core/services/finance-setup.service';
import {
  FINANCE_FILTER_TITLE,
  ShellTopFilterDrawerService,
  financeSelectOptions,
  upsertFinanceShellFilters,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../finance-shell-filter-options';

@Component({
  selector: 'app-account-groups-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Account Groups</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="startNew()">New Group</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Groups</span><strong>{{ groups.length }}</strong></article>
        <article class="finance-kpi"><span>Visible</span><strong>{{ filteredGroups().length }}</strong></article>
        <article class="finance-kpi"><span>Active</span><strong>{{ activeGroups }}</strong></article>
        <article class="finance-kpi"><span>Classes</span><strong>{{ accountClassCount }}</strong></article>
      </section>

      <div class="finance-toolbar finance-toolbar-actions-only">
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </div>

      @if (showForm) {
        <form class="finance-form" (ngSubmit)="save()">
          <div class="finance-form-heading">
            <h2>{{ form.accountGroupId ? 'Edit Group' : 'New Group' }}</h2>
            <section class="finance-actions">
              <button type="button" class="finance-button secondary" (click)="cancelForm()">Cancel</button>
            </section>
          </div>
          <label class="finance-field">
            <span>Parent Group</span>
            <select [(ngModel)]="form.parentGroupId" name="parentGroupId">
              <option [ngValue]="null">None</option>
              @for (group of parentOptions(); track group.accountGroupId) {
                <option [ngValue]="group.accountGroupId">{{ group.groupCode }} - {{ group.groupName }}</option>
              }
            </select>
          </label>
          <label class="finance-field">
            <span>Code</span>
            <input [(ngModel)]="form.groupCode" name="groupCode" required />
          </label>
          <label class="finance-field">
            <span>Name</span>
            <input [(ngModel)]="form.groupName" name="groupName" required />
          </label>
          <label class="finance-field">
            <span>Account Class</span>
            <select [(ngModel)]="form.accountClass" name="accountClass">
              <option value="Asset">Asset</option>
              <option value="Liability">Liability</option>
              <option value="Equity">Equity</option>
              <option value="Income">Income</option>
              <option value="Expense">Expense</option>
            </select>
          </label>
          <label class="finance-field">
            <span>Display Order</span>
            <input type="number" min="0" step="1" [(ngModel)]="form.displayOrder" name="displayOrder" />
          </label>
          <label class="finance-field">
            <span>Status</span>
            <select [(ngModel)]="form.status" name="status">
              <option value="Active">Active</option>
              <option value="Inactive">Inactive</option>
            </select>
          </label>
          <section class="finance-actions">
            <button type="submit" class="finance-button" [disabled]="saving || !canSave()">Save</button>
          </section>
        </form>
      }

      <div class="finance-table-wrap">
        <div class="finance-section-heading">
          <h2>Groups</h2>
          <span class="finance-count">{{ filteredGroups().length }} records</span>
        </div>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!filteredGroups().length) {
          <div class="finance-empty">
            <p>No account groups found.</p>
            <section class="finance-actions">
              <button type="button" class="finance-button" (click)="startNew()">New Group</button>
            </section>
          </div>
        } @else {
          <table class="finance-table">
            <thead>
              <tr><th>Code</th><th>Name</th><th>Class</th><th>Parent</th><th>Order</th><th>Status</th><th></th></tr>
            </thead>
            <tbody>
              @for (group of filteredGroups(); track group.accountGroupId) {
                <tr>
                  <td>{{ group.groupCode }}</td>
                  <td>{{ group.groupName }}</td>
                  <td>{{ group.accountClass }}</td>
                  <td>{{ parentName(group.parentGroupId) }}</td>
                  <td>{{ group.displayOrder }}</td>
                  <td><span class="finance-status" [class.neutral]="group.status !== 'Active'">{{ group.status }}</span></td>
                  <td><button type="button" class="finance-button secondary" (click)="edit(group)">Edit</button></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </div>
    </section>
  `,
  styleUrls: ['./account-groups-page.component.scss'],
})
export class AccountGroupsPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinanceSetupService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  groups: AccountGroup[] = [];
  classFilter = '';
  statusFilter = 'Active';
  showForm = false;
  saving = false;
  errorMessage = '';
  form: SaveAccountGroupRequest = this.blankForm();

  get activeGroups() {
    return this.groups.filter(group => group.status === 'Active').length;
  }

  get accountClassCount() {
    return new Set(this.groups.map(group => group.accountClass)).size;
  }

  ngOnInit() {
    this.registerShellFilters();
    this.load();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  load() {
    this.service.accountGroups().subscribe({
      next: groups => {
        this.groups = groups;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  filteredGroups() {
    return this.groups.filter(group =>
      (!this.classFilter || group.accountClass === this.classFilter) &&
      (!this.statusFilter || group.status === this.statusFilter)
    );
  }

  parentOptions() {
    return this.groups.filter(group => group.accountGroupId !== this.form.accountGroupId);
  }

  parentName(parentGroupId: string | null | undefined) {
    if (!parentGroupId) return '--';
    const parent = this.groups.find(group => group.accountGroupId === parentGroupId);
    return parent ? `${parent.groupCode} - ${parent.groupName}` : '--';
  }

  startNew() {
    this.resetForm();
    this.showForm = true;
  }

  edit(group: AccountGroup) {
    this.form = { ...group };
    this.showForm = true;
  }

  cancelForm() {
    this.resetForm();
    this.showForm = false;
  }

  clearFilters() {
    this.classFilter = '';
    this.statusFilter = 'Active';
    this.registerShellFilters();
  }

  save() {
    if (!this.canSave()) return;

    this.saving = true;
    this.service.saveAccountGroup(this.form).subscribe({
      next: () => {
        this.saving = false;
        this.showForm = false;
        this.resetForm();
        this.load();
      },
      error: error => {
        this.saving = false;
        this.errorMessage = readError(error);
      },
    });
  }

  canSave() {
    return Boolean(this.form.groupCode.trim() && this.form.groupName.trim());
  }

  private resetForm() {
    this.form = this.blankForm();
  }

  private registerShellFilters(): void {
    this.unregisterShellFilters = upsertFinanceShellFilters(
      this.shellFilters,
      this.unregisterShellFilters,
      this.accountGroupsShellFilterConfig()
    );
  }

  private accountGroupsShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-account-groups',
      title: FINANCE_FILTER_TITLE,
      fields: [
        {
          id: 'classFilter',
          label: 'Class',
          type: 'select',
          options: financeSelectOptions('All classes', ['Asset', 'Liability', 'Equity', 'Income', 'Expense']),
        },
        {
          id: 'statusFilter',
          label: 'Status',
          type: 'select',
          options: financeSelectOptions('All statuses', ['Active', 'Inactive']),
          defaultValue: 'Active',
        },
      ],
      values: {
        classFilter: this.classFilter,
        statusFilter: this.statusFilter,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.classFilter = values['classFilter'] ?? '';
    this.statusFilter = values['statusFilter'] ?? 'Active';
    this.registerShellFilters();
  }

  private blankForm(): SaveAccountGroupRequest {
    return {
      groupCode: '',
      groupName: '',
      parentGroupId: null,
      accountClass: 'Asset',
      displayOrder: 0,
      status: 'Active',
    };
  }
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
