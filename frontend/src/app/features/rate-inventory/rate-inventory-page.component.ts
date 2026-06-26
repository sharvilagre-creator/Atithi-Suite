import { CommonModule } from '@angular/common';
import { Component, DestroyRef, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { forkJoin, type Observable } from 'rxjs';
import type {
  CancellationPolicy,
  MealPlan,
  RateInventoryLookup,
  RateInventoryPagedResult,
  RatePlan,
  RoomInventory,
  RoomRateCalendar,
  TaxProfile,
  UpsertCancellationPolicyRequest,
  UpsertMealPlanRequest,
  UpsertRatePlanRequest,
  UpsertRoomInventoryRequest,
  UpsertRoomRateCalendarRequest,
  UpsertTaxProfileRequest,
} from '../../core/models/rate-inventory.model';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterField,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

export type RateInventoryPageKind =
  | 'meal-plans'
  | 'cancellation-policies'
  | 'rate-plans'
  | 'tax-profiles'
  | 'room-rate-calendar'
  | 'room-inventory-calendar';

type RateInventoryRow = MealPlan | CancellationPolicy | RatePlan | TaxProfile | RoomRateCalendar | RoomInventory;

@Component({
  selector: 'app-rate-inventory-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar rate-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" type="search" [(ngModel)]="search" [placeholder]="searchPlaceholder()" (keyup.enter)="applySearch()" />
        </label>

        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">{{ addButtonLabel() }}</button>
        </section>
      </header>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('master.unableToLoadRecords', 'Unable to load records')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="emptyTitle()" [message]="t('master.emptyMessage', 'Add a record or adjust the filters.')" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll rate-table-scroll">
            <table class="amenity-grid room-setup-grid rate-grid">
              <thead>
                @switch (kind) {
                  @case ('meal-plans') {
                    <tr><th>{{ t('rateInventory.mealPlanCode', 'Meal Plan Code') }}</th><th>{{ t('rateInventory.mealPlanName', 'Meal Plan Name') }}</th><th>{{ t('common.displayOrder', 'Display Order') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                  @case ('cancellation-policies') {
                    <tr><th>{{ t('rateInventory.policyCode', 'Policy Code') }}</th><th>{{ t('rateInventory.policyName', 'Policy Name') }}</th><th>{{ t('rateInventory.policyType', 'Policy Type') }}</th><th>{{ t('rateInventory.freeBeforeHours', 'Free Before Hours') }}</th><th>{{ t('rateInventory.cancelType', 'Cancel Type') }}</th><th>{{ t('rateInventory.cancelValue', 'Cancel Value') }}</th><th>{{ t('rateInventory.noShowType', 'No-show Type') }}</th><th>{{ t('rateInventory.noShowValue', 'No-show Value') }}</th><th>{{ t('rateInventory.refund', 'Refund') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                  @case ('rate-plans') {
                    <tr><th>{{ t('master.hotelName', 'Hotel Name') }}</th><th>{{ t('rateInventory.ratePlanCode', 'Rate Plan Code') }}</th><th>{{ t('rateInventory.ratePlanName', 'Rate Plan Name') }}</th><th>{{ t('rateInventory.mealPlan', 'Meal Plan') }}</th><th>{{ t('rateInventory.refundable', 'Refundable') }}</th><th>{{ t('rateInventory.payAtHotel', 'Pay at Hotel') }}</th><th>{{ t('rateInventory.onlinePayment', 'Online Payment') }}</th><th>{{ t('rateInventory.cancellationPolicy', 'Cancellation Policy') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                  @case ('tax-profiles') {
                    <tr><th>{{ t('rateInventory.taxProfileCode', 'Tax Profile Code') }}</th><th>{{ t('rateInventory.taxProfileName', 'Tax Profile Name') }}</th><th>{{ t('rateInventory.taxType', 'Tax Type') }}</th><th>{{ t('rateInventory.taxPercent', 'Tax %') }}</th><th>{{ t('rateInventory.effectiveFrom', 'Effective From') }}</th><th>{{ t('rateInventory.effectiveTo', 'Effective To') }}</th><th>{{ t('rateInventory.applicableOn', 'Applicable On') }}</th><th>{{ t('common.displayOrder', 'Display Order') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                  @case ('room-rate-calendar') {
                    <tr><th>{{ t('master.hotelName', 'Hotel Name') }}</th><th>{{ t('master.roomType', 'Room Type') }}</th><th>{{ t('master.ratePlan', 'Rate Plan') }}</th><th>{{ t('common.fromDate', 'From Date') }}</th><th>{{ t('common.toDate', 'To Date') }}</th><th>{{ t('rateInventory.baseRate', 'Base Rate') }}</th><th>{{ t('rateInventory.extraAdult', 'Extra Adult') }}</th><th>{{ t('rateInventory.extraChild', 'Extra Child') }}</th><th>{{ t('rateInventory.extraBed', 'Extra Bed') }}</th><th>{{ t('rateInventory.minimumStay', 'Minimum Stay') }}</th><th>{{ t('master.stopSell', 'Stop Sell') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                  @case ('room-inventory-calendar') {
                    <tr><th>{{ t('master.hotelName', 'Hotel Name') }}</th><th>{{ t('master.roomType', 'Room Type') }}</th><th>{{ t('rateInventory.inventoryDate', 'Inventory Date') }}</th><th>{{ t('rateInventory.totalRooms', 'Total Rooms') }}</th><th>{{ t('rateInventory.bookedRooms', 'Booked Rooms') }}</th><th>{{ t('rateInventory.blockedRooms', 'Blocked Rooms') }}</th><th>{{ t('rateInventory.availableRooms', 'Available Rooms') }}</th><th>{{ t('master.stopSell', 'Stop Sell') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                }
              </thead>
              <tbody>
                @for (row of rows; track rowId(row)) {
                  @switch (kind) {
                    @case ('meal-plans') {
                      <tr>
                        <td>{{ asMealPlan(row).mealPlanCode }}</td><td>{{ asMealPlan(row).mealPlanName }}</td><td>{{ asMealPlan(row).displayOrder }}</td><td>{{ displayValue(asMealPlan(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td>
                      </tr>
                    }
                    @case ('cancellation-policies') {
                      <tr>
                        <td>{{ asPolicy(row).policyCode }}</td><td>{{ asPolicy(row).policyName }}</td><td>{{ displayValue(asPolicy(row).policyType) }}</td><td>{{ asPolicy(row).freeCancellationBeforeHours }}</td><td>{{ displayValue(asPolicy(row).cancellationChargeType) }}</td><td>{{ asPolicy(row).cancellationChargeValue }}</td><td>{{ displayValue(asPolicy(row).noShowChargeType) }}</td><td>{{ asPolicy(row).noShowChargeValue }}</td><td>{{ yesNo(asPolicy(row).refundAllowed) }}</td><td>{{ displayValue(asPolicy(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td>
                      </tr>
                    }
                    @case ('rate-plans') {
                      <tr>
                        <td>{{ asRatePlan(row).hotelName }}</td><td>{{ asRatePlan(row).ratePlanCode }}</td><td>{{ asRatePlan(row).ratePlanName }}</td><td>{{ asRatePlan(row).mealPlanName || '-' }}</td><td>{{ yesNo(asRatePlan(row).isRefundable) }}</td><td>{{ yesNo(asRatePlan(row).payAtHotelAllowed) }}</td><td>{{ yesNo(asRatePlan(row).onlinePaymentRequired) }}</td><td>{{ asRatePlan(row).cancellationPolicyName || '-' }}</td><td>{{ displayValue(asRatePlan(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td>
                      </tr>
                    }
                    @case ('tax-profiles') {
                      <tr>
                        <td>{{ asTax(row).taxProfileCode }}</td><td>{{ asTax(row).taxProfileName }}</td><td>{{ displayValue(asTax(row).taxType) }}</td><td>{{ asTax(row).taxPercentage }}</td><td>{{ asTax(row).effectiveFrom }}</td><td>{{ asTax(row).effectiveTo || '-' }}</td><td>{{ displayValue(asTax(row).applicableOn) }}</td><td>{{ asTax(row).displayOrder }}</td><td>{{ displayValue(asTax(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td>
                      </tr>
                    }
                    @case ('room-rate-calendar') {
                      <tr>
                        <td>{{ asRateCalendar(row).hotelName }}</td><td>{{ asRateCalendar(row).roomTypeName }}</td><td>{{ asRateCalendar(row).ratePlanName }}</td><td>{{ asRateCalendar(row).fromDate }}</td><td>{{ asRateCalendar(row).toDate }}</td><td>{{ money(asRateCalendar(row).baseRate) }}</td><td>{{ money(asRateCalendar(row).extraAdultRate) }}</td><td>{{ money(asRateCalendar(row).extraChildRate) }}</td><td>{{ money(asRateCalendar(row).extraBedRate) }}</td><td>{{ asRateCalendar(row).minimumStayNights || '-' }}</td><td>{{ yesNo(asRateCalendar(row).stopSell) }}</td><td>{{ displayValue(asRateCalendar(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td>
                      </tr>
                    }
                    @case ('room-inventory-calendar') {
                      <tr>
                        <td>{{ asInventory(row).hotelName }}</td><td>{{ asInventory(row).roomTypeName }}</td><td>{{ asInventory(row).inventoryDate }}</td><td>{{ asInventory(row).totalRooms }}</td><td>{{ asInventory(row).bookedRooms }}</td><td>{{ asInventory(row).blockedRooms }}</td><td>{{ asInventory(row).availableRooms }}</td><td>{{ yesNo(asInventory(row).stopSell) }}</td><td>{{ displayValue(asInventory(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td>
                      </tr>
                    }
                  }
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="size" [pageSizeOptions]="[20, 50, 100]" (page)="changePage($event)" />
        </section>
      }

      @if (dialogOpen) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section class="amenity-modal rate-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
            <h3 class="amenity-modal-title">{{ dialogTitle() }}</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()">
              <section class="amenity-modal-body rate-form-grid">
                @switch (kind) {
                  @case ('meal-plans') {
                    <label class="amenity-field"><span>{{ t('rateInventory.mealPlanCode', 'Meal Plan Code') }} <b>*</b></span><input class="amenity-input" required name="mealPlanCode" [(ngModel)]="draft.mealPlanCode" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.mealPlanName', 'Meal Plan Name') }} <b>*</b></span><input class="amenity-input" required name="mealPlanName" [(ngModel)]="draft.mealPlanName" /></label>
                    <label class="amenity-field span-2"><span>{{ t('common.description', 'Description') }}</span><textarea class="amenity-input" name="description" [(ngModel)]="draft.description"></textarea></label>
                    <label class="amenity-field"><span>{{ t('common.displayOrder', 'Display Order') }}</span><input class="amenity-input" type="number" name="displayOrder" [(ngModel)]="draft.displayOrder" /></label>
                    <ng-container *ngTemplateOutlet="statusField"></ng-container>
                  }
                  @case ('cancellation-policies') {
                    <label class="amenity-field"><span>{{ t('rateInventory.policyCode', 'Policy Code') }} <b>*</b></span><input class="amenity-input" required name="policyCode" [(ngModel)]="draft.policyCode" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.policyName', 'Policy Name') }} <b>*</b></span><input class="amenity-input" required name="policyName" [(ngModel)]="draft.policyName" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.policyType', 'Policy Type') }} <b>*</b></span><select class="amenity-select" name="policyType" [(ngModel)]="draft.policyType"><option value="Cancellation">{{ displayValue('Cancellation') }}</option><option value="NoShow">{{ displayValue('NoShow') }}</option><option value="Both">{{ displayValue('Both') }}</option></select></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.freeCancellationBeforeHours', 'Free Cancellation Before Hours') }}</span><input class="amenity-input" type="number" min="0" name="freeCancellationBeforeHours" [(ngModel)]="draft.freeCancellationBeforeHours" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.cancellationChargeType', 'Cancellation Charge Type') }}</span><select class="amenity-select" name="cancellationChargeType" [(ngModel)]="draft.cancellationChargeType"><option *ngFor="let value of chargeTypes" [value]="value">{{ displayValue(value) }}</option></select></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.cancellationChargeValue', 'Cancellation Charge Value') }}</span><input class="amenity-input" type="number" min="0" step="0.01" name="cancellationChargeValue" [(ngModel)]="draft.cancellationChargeValue" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.noShowChargeType', 'No-show Charge Type') }}</span><select class="amenity-select" name="noShowChargeType" [(ngModel)]="draft.noShowChargeType"><option *ngFor="let value of chargeTypes" [value]="value">{{ displayValue(value) }}</option></select></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.noShowChargeValue', 'No-show Charge Value') }}</span><input class="amenity-input" type="number" min="0" step="0.01" name="noShowChargeValue" [(ngModel)]="draft.noShowChargeValue" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.refundAllowed', 'Refund Allowed') }}</span><input type="checkbox" name="refundAllowed" [(ngModel)]="draft.refundAllowed" /></label>
                    <label class="amenity-field"><span>{{ t('common.displayOrder', 'Display Order') }}</span><input class="amenity-input" type="number" name="displayOrder" [(ngModel)]="draft.displayOrder" /></label>
                    <ng-container *ngTemplateOutlet="statusField"></ng-container>
                    <label class="amenity-field span-2"><span>{{ t('common.description', 'Description') }}</span><textarea class="amenity-input" name="description" [(ngModel)]="draft.description"></textarea></label>
                  }
                  @case ('rate-plans') {
                    <ng-container *ngTemplateOutlet="hotelField"></ng-container>
                    <label class="amenity-field"><span>{{ t('rateInventory.ratePlanCode', 'Rate Plan Code') }} <b>*</b></span><input class="amenity-input" required name="ratePlanCode" [(ngModel)]="draft.ratePlanCode" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.ratePlanName', 'Rate Plan Name') }} <b>*</b></span><input class="amenity-input" required name="ratePlanName" [(ngModel)]="draft.ratePlanName" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.mealPlan', 'Meal Plan') }}</span><select class="amenity-select" name="mealPlanId" [(ngModel)]="draft.mealPlanId"><option [ngValue]="null">{{ t('rateInventory.selectMealPlan', 'Select Meal Plan') }}</option><option *ngFor="let item of mealPlans" [ngValue]="numberId(item.id)">{{ item.name }}</option></select></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.cancellationPolicy', 'Cancellation Policy') }}</span><select class="amenity-select" name="cancellationPolicyId" [(ngModel)]="draft.cancellationPolicyId"><option [ngValue]="null">{{ t('rateInventory.selectPolicy', 'Select Policy') }}</option><option *ngFor="let item of cancellationPolicies" [ngValue]="numberId(item.id)">{{ item.name }}</option></select></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.noShowPolicy', 'No-show Policy') }}</span><select class="amenity-select" name="noShowPolicyId" [(ngModel)]="draft.noShowPolicyId"><option [ngValue]="null">{{ t('rateInventory.selectPolicy', 'Select Policy') }}</option><option *ngFor="let item of noShowPolicies" [ngValue]="numberId(item.id)">{{ item.name }}</option></select></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.refundable', 'Refundable') }}</span><input type="checkbox" name="isRefundable" [(ngModel)]="draft.isRefundable" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.payAtHotelAllowed', 'Pay at Hotel Allowed') }}</span><input type="checkbox" name="payAtHotelAllowed" [(ngModel)]="draft.payAtHotelAllowed" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.onlinePaymentRequired', 'Online Payment Required') }}</span><input type="checkbox" name="onlinePaymentRequired" [(ngModel)]="draft.onlinePaymentRequired" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.minimumStayNights', 'Minimum Stay Nights') }}</span><input class="amenity-input" type="number" min="1" name="minimumStayNights" [(ngModel)]="draft.minimumStayNights" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.maximumStayNights', 'Maximum Stay Nights') }}</span><input class="amenity-input" type="number" min="1" name="maximumStayNights" [(ngModel)]="draft.maximumStayNights" /></label>
                    <label class="amenity-field"><span>{{ t('common.displayOrder', 'Display Order') }}</span><input class="amenity-input" type="number" name="displayOrder" [(ngModel)]="draft.displayOrder" /></label>
                    <ng-container *ngTemplateOutlet="statusField"></ng-container>
                    <label class="amenity-field span-2"><span>{{ t('common.description', 'Description') }}</span><textarea class="amenity-input" name="description" [(ngModel)]="draft.description"></textarea></label>
                  }
                  @case ('tax-profiles') {
                    <label class="amenity-field"><span>{{ t('rateInventory.taxProfileCode', 'Tax Profile Code') }} <b>*</b></span><input class="amenity-input" required name="taxProfileCode" [(ngModel)]="draft.taxProfileCode" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.taxProfileName', 'Tax Profile Name') }} <b>*</b></span><input class="amenity-input" required name="taxProfileName" [(ngModel)]="draft.taxProfileName" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.taxType', 'Tax Type') }} <b>*</b></span><select class="amenity-select" name="taxType" [(ngModel)]="draft.taxType"><option *ngFor="let value of taxTypes" [value]="value">{{ displayValue(value) }}</option></select></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.taxPercentage', 'Tax Percentage') }} <b>*</b></span><input class="amenity-input" required type="number" min="0" step="0.0001" name="taxPercentage" [(ngModel)]="draft.taxPercentage" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.effectiveFrom', 'Effective From') }} <b>*</b></span><input class="amenity-input" required type="date" name="effectiveFrom" [(ngModel)]="draft.effectiveFrom" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.effectiveTo', 'Effective To') }}</span><input class="amenity-input" type="date" name="effectiveTo" [(ngModel)]="draft.effectiveTo" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.applicableOn', 'Applicable On') }} <b>*</b></span><select class="amenity-select" name="applicableOn" [(ngModel)]="draft.applicableOn"><option *ngFor="let value of applicableOnValues" [value]="value">{{ displayValue(value) }}</option></select></label>
                    <label class="amenity-field"><span>{{ t('common.displayOrder', 'Display Order') }}</span><input class="amenity-input" type="number" name="displayOrder" [(ngModel)]="draft.displayOrder" /></label>
                    <ng-container *ngTemplateOutlet="statusField"></ng-container>
                  }
                  @case ('room-rate-calendar') {
                    <ng-container *ngTemplateOutlet="hotelField"></ng-container>
                    <ng-container *ngTemplateOutlet="roomTypeField"></ng-container>
                    <label class="amenity-field"><span>{{ t('master.ratePlan', 'Rate Plan') }} <b>*</b></span><select class="amenity-select" required name="ratePlanId" [(ngModel)]="draft.ratePlanId"><option value="">{{ t('master.selectRatePlan', 'Select Rate Plan') }}</option><option *ngFor="let item of filteredDraftRatePlans()" [value]="item.id">{{ item.name }}</option></select></label>
                    <ng-container *ngTemplateOutlet="dateRangeFields"></ng-container>
                    <label class="amenity-field"><span>{{ t('rateInventory.baseRate', 'Base Rate') }} <b>*</b></span><input class="amenity-input" required type="number" min="0" step="0.01" name="baseRate" [(ngModel)]="draft.baseRate" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.extraAdultRate', 'Extra Adult Rate') }}</span><input class="amenity-input" type="number" min="0" step="0.01" name="extraAdultRate" [(ngModel)]="draft.extraAdultRate" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.extraChildRate', 'Extra Child Rate') }}</span><input class="amenity-input" type="number" min="0" step="0.01" name="extraChildRate" [(ngModel)]="draft.extraChildRate" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.extraBedRate', 'Extra Bed Rate') }}</span><input class="amenity-input" type="number" min="0" step="0.01" name="extraBedRate" [(ngModel)]="draft.extraBedRate" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.minimumStayNights', 'Minimum Stay Nights') }}</span><input class="amenity-input" type="number" min="1" name="minimumStayNights" [(ngModel)]="draft.minimumStayNights" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.maximumStayNights', 'Maximum Stay Nights') }}</span><input class="amenity-input" type="number" min="1" name="maximumStayNights" [(ngModel)]="draft.maximumStayNights" /></label>
                    <label class="amenity-field"><span>{{ t('master.stopSell', 'Stop Sell') }}</span><input type="checkbox" name="stopSell" [(ngModel)]="draft.stopSell" /></label>
                    <ng-container *ngTemplateOutlet="statusField"></ng-container>
                  }
                  @case ('room-inventory-calendar') {
                    <ng-container *ngTemplateOutlet="hotelField"></ng-container>
                    <ng-container *ngTemplateOutlet="roomTypeField"></ng-container>
                    <ng-container *ngTemplateOutlet="dateRangeFields"></ng-container>
                    <label class="amenity-field"><span>{{ t('rateInventory.totalRooms', 'Total Rooms') }} <b>*</b></span><input class="amenity-input" required type="number" min="0" name="totalRooms" [(ngModel)]="draft.totalRooms" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.bookedRooms', 'Booked Rooms') }}</span><input class="amenity-input" type="number" name="bookedRooms" [(ngModel)]="draft.bookedRooms" [readonly]="!!editingRow" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.blockedRooms', 'Blocked Rooms') }}</span><input class="amenity-input" type="number" min="0" name="blockedRooms" [(ngModel)]="draft.blockedRooms" /></label>
                    <label class="amenity-field"><span>{{ t('rateInventory.availableRooms', 'Available Rooms') }}</span><input class="amenity-input" type="number" [value]="availableDraftRooms()" readonly /></label>
                    <label class="amenity-field"><span>{{ t('master.stopSell', 'Stop Sell') }}</span><input type="checkbox" name="stopSell" [(ngModel)]="draft.stopSell" /></label>
                    <ng-container *ngTemplateOutlet="statusField"></ng-container>
                    <label class="amenity-field span-2"><span>{{ t('master.remarks', 'Remarks') }}</span><textarea class="amenity-input" name="remarks" [(ngModel)]="draft.remarks"></textarea></label>
                  }
                }
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog(!!formRef.dirty)">{{ t('common.cancel', 'Cancel') }}</button>
                <button class="amenity-primary-button" type="submit">{{ t('common.save', 'Save') }}</button>
              </footer>
            </form>
          </section>
        </section>
      }

      <ng-template #statusField>
        <label class="amenity-field"><span>{{ t('common.status', 'Status') }} <b>*</b></span><select class="amenity-select" required name="status" [(ngModel)]="draft.status"><option value="Active">{{ displayValue('Active') }}</option><option value="Inactive">{{ displayValue('Inactive') }}</option></select></label>
      </ng-template>
      <ng-template #hotelField>
        <label class="amenity-field"><span>{{ t('master.hotel', 'Hotel') }} <b>*</b></span><select class="amenity-select" required name="hotelId" [(ngModel)]="draft.hotelId" (ngModelChange)="draftHotelChanged()"><option value="">{{ t('master.selectHotel', 'Select Hotel') }}</option><option *ngFor="let hotel of hotels" [value]="hotel.id">{{ hotel.name }}</option></select></label>
      </ng-template>
      <ng-template #roomTypeField>
        <label class="amenity-field"><span>{{ t('master.roomType', 'Room Type') }} <b>*</b></span><select class="amenity-select" required name="roomTypeId" [(ngModel)]="draft.roomTypeId"><option value="">{{ t('master.selectRoomType', 'Select Room Type') }}</option><option *ngFor="let item of filteredDraftRoomTypes()" [value]="item.id">{{ item.name }}</option></select></label>
      </ng-template>
      <ng-template #dateRangeFields>
        <label class="amenity-field"><span>{{ t('common.fromDate', 'From Date') }} <b>*</b></span><input class="amenity-input" required type="date" name="fromDate" [(ngModel)]="draft.fromDate" /></label>
        <label class="amenity-field"><span>{{ t('common.toDate', 'To Date') }} <b>*</b></span><input class="amenity-input" required type="date" name="toDate" [(ngModel)]="draft.toDate" [readonly]="!!editingRow" /></label>
      </ng-template>
    </section>
  `,
  styles: [
    `
      .rate-toolbar {
        grid-template-columns: minmax(280px, 1fr) auto;
        align-items: end;
        gap: 10px;
      }
      .rate-toolbar .amenity-toolbar-field {
        max-width: 520px;
      }
      .rate-table-scroll {
        overflow: auto;
      }
      .rate-grid {
        min-width: 980px;
      }
      .rate-modal {
        width: min(920px, calc(100vw - 28px));
      }
      .rate-form-grid {
        display: grid;
        grid-template-columns: repeat(3, minmax(0, 1fr));
        gap: 12px;
      }
      .rate-form-grid .span-2 {
        grid-column: span 2;
      }
      .amenity-field input[type='checkbox'] {
        width: 18px;
        height: 18px;
      }
      @media (max-width: 900px) {
        .rate-toolbar {
          grid-template-columns: 1fr;
        }
        .rate-form-grid {
          grid-template-columns: 1fr;
        }
        .rate-form-grid .span-2 {
          grid-column: auto;
        }
      }
    `,
  ],
})
export class RateInventoryPageComponent implements OnInit, OnDestroy {
  private readonly api = inject(RateInventoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  readonly chargeTypes = ['None', 'FixedAmount', 'Percentage', 'OneNight', 'FullAmount', 'AdvanceAmount'];
  readonly taxTypes = ['GST', 'VAT', 'SalesTax', 'ServiceTax', 'CityTax', 'TourismTax', 'Other'];
  readonly applicableOnValues = ['RoomAmount', 'ExtraCharges', 'TotalAmount', 'ServiceAmount'];

  kind: RateInventoryPageKind = 'meal-plans';
  rows: RateInventoryRow[] = [];
  hotels: RateInventoryLookup[] = [];
  roomTypes: RateInventoryLookup[] = [];
  ratePlans: RateInventoryLookup[] = [];
  mealPlans: RateInventoryLookup[] = [];
  cancellationPolicies: RateInventoryLookup[] = [];
  noShowPolicies: RateInventoryLookup[] = [];
  search = '';
  status = '';
  hotelId = '';
  roomTypeId = '';
  ratePlanId = '';
  fromDate = '';
  toDate = '';
  stopSell = '';
  page = 1;
  size = 20;
  totalCount = 0;
  loading = false;
  error: string | null = null;
  dialogOpen = false;
  editingRow: RateInventoryRow | null = null;
  draft: any = {};

  ngOnInit() {
    this.route.data.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(data => {
      this.kind = (data['kind'] as RateInventoryPageKind | undefined) ?? 'meal-plans';
      this.resetFilters();
      this.registerShellFilters();
      this.loadLookups();
      this.load();
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  load() {
    this.loading = true;
    this.error = null;
    const query = {
      page: this.page,
      size: this.size,
      search: this.search,
      status: this.status,
      hotelId: this.hotelId,
      roomTypeId: this.roomTypeId,
      ratePlanId: this.ratePlanId,
      fromDate: this.fromDate,
      toDate: this.toDate,
      stopSell: this.stopSell === '' ? undefined : this.stopSell === 'true',
    };
    this.listRequest(query).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
        this.loading = false;
      },
      error: () => {
        this.error = this.t('rateInventory.loadError', 'Could not load rate and inventory records.');
        this.loading = false;
      },
    });
  }

  loadLookups() {
    forkJoin({
      hotels: this.api.listHotels(),
      roomTypes: this.api.listRoomTypeLookups(),
      ratePlans: this.api.listRatePlanLookups(),
      mealPlans: this.api.listMealPlanLookups(),
      cancellationPolicies: this.api.listCancellationPolicyLookups('Cancellation'),
      noShowPolicies: this.api.listCancellationPolicyLookups('NoShow'),
    }).subscribe(result => {
      this.hotels = result.hotels;
      this.roomTypes = result.roomTypes;
      this.ratePlans = result.ratePlans;
      this.mealPlans = result.mealPlans;
      this.cancellationPolicies = result.cancellationPolicies;
      this.noShowPolicies = result.noShowPolicies;
      this.registerShellFilters();
    });
  }

  applySearch() {
    this.page = 1;
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.size = event.pageSize;
    this.load();
  }

  openDialog() {
    this.editingRow = null;
    this.draft = this.emptyDraft();
    this.dialogOpen = true;
  }

  edit(row: RateInventoryRow) {
    this.editingRow = row;
    this.draft = this.draftFromRow(row);
    this.dialogOpen = true;
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm(this.t('common.discardUnsavedChanges', 'Discard unsaved changes?'))) return;
    this.dialogOpen = false;
    this.editingRow = null;
    this.draft = {};
  }

  save() {
    const request = this.normalizedDraft();
    this.saveRequest(request).subscribe({
      next: () => {
        this.closeDialog(false);
        this.loadLookups();
        this.load();
      },
      error: (error: { error?: { message?: string } }) => window.alert(error.error?.message ?? this.t('common.saveFailedVerifyFields', 'Save failed. Please verify required fields.')),
    });
  }

  remove(row: RateInventoryRow) {
    if (!window.confirm(this.t('common.deleteConfirm', 'Delete {name}?', { name: this.rowName(row) }))) return;
    this.deleteRequest(row).subscribe({
      next: () => {
        this.loadLookups();
        this.load();
      },
      error: (error: { error?: { message?: string } }) => window.alert(error.error?.message ?? this.t('common.deleteFailed', 'Delete failed.')),
    });
  }

  hotelChanged() {
    this.roomTypeId = '';
    this.ratePlanId = '';
    this.registerShellFilters();
  }

  draftHotelChanged() {
    this.draft.roomTypeId = '';
    this.draft.ratePlanId = '';
  }

  filteredRoomTypes() {
    return this.hotelId ? this.roomTypes.filter(item => item.parentId === this.hotelId) : this.roomTypes;
  }

  filteredRatePlans() {
    return this.hotelId ? this.ratePlans.filter(item => item.parentId === this.hotelId) : this.ratePlans;
  }

  filteredDraftRoomTypes() {
    const hotelId = String(this.draft['hotelId'] ?? '');
    return hotelId ? this.roomTypes.filter(item => item.parentId === hotelId) : this.roomTypes;
  }

  filteredDraftRatePlans() {
    const hotelId = String(this.draft['hotelId'] ?? '');
    return hotelId ? this.ratePlans.filter(item => item.parentId === hotelId) : this.ratePlans;
  }

  needsHotelFilter() {
    return this.kind === 'rate-plans' || this.isCalendar();
  }

  isCalendar() {
    return this.kind === 'room-rate-calendar' || this.kind === 'room-inventory-calendar';
  }

  searchPlaceholder() {
    return this.isCalendar()
      ? this.t('master.searchRecords', 'Search records')
      : this.t('master.searchEntity', 'Search {name}', { name: this.addLabel() });
  }

  addLabel() {
    switch (this.kind) {
      case 'meal-plans':
        return this.t('rateInventory.mealPlan', 'Meal Plan');
      case 'cancellation-policies':
        return this.t('rateInventory.policy', 'Policy');
      case 'rate-plans':
        return this.t('master.ratePlan', 'Rate Plan');
      case 'tax-profiles':
        return this.t('rateInventory.taxProfile', 'Tax Profile');
      case 'room-rate-calendar':
        return this.t('rateInventory.roomRate', 'Room Rate');
      case 'room-inventory-calendar':
        return this.t('rateInventory.roomInventory', 'Room Inventory');
    }
  }

  addButtonLabel() {
    return this.t('common.addEntity', 'Add {name}', { name: this.addLabel() });
  }

  dialogTitle() {
    return this.editingRow
      ? this.t('common.editEntity', 'Edit {name}', { name: this.addLabel() })
      : this.t('common.addEntity', 'Add {name}', { name: this.addLabel() });
  }

  emptyTitle() {
    return this.t('master.emptyTitle', 'No {name} records found', { name: this.addLabel() });
  }

  rowId(row: RateInventoryRow) {
    return String((row as { id: string | number }).id);
  }

  rowName(row: RateInventoryRow) {
    switch (this.kind) {
      case 'meal-plans':
        return this.asMealPlan(row).mealPlanName;
      case 'cancellation-policies':
        return this.asPolicy(row).policyName;
      case 'rate-plans':
        return this.asRatePlan(row).ratePlanName;
      case 'tax-profiles':
        return this.asTax(row).taxProfileName;
      case 'room-rate-calendar':
        return `${this.asRateCalendar(row).roomTypeName} ${this.asRateCalendar(row).fromDate}`;
      case 'room-inventory-calendar':
        return `${this.asInventory(row).roomTypeName} ${this.asInventory(row).inventoryDate}`;
    }
  }

  yesNo(value: boolean) {
    return value ? this.t('common.yes', 'Yes') : this.t('common.no', 'No');
  }

  displayValue(value: string | null | undefined) {
    if (!value) return '-';
    const key = `master.value.${this.valueKey(value)}`;
    return this.t(key, value);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { maximumFractionDigits: 2 }).format(value ?? 0);
  }

  numberId(value: string) {
    return Number(value);
  }

  availableDraftRooms() {
    return Math.max(0, Number(this.draft['totalRooms'] ?? 0) - Number(this.draft['bookedRooms'] ?? 0) - Number(this.draft['blockedRooms'] ?? 0));
  }

  asMealPlan(row: RateInventoryRow) {
    return row as MealPlan;
  }

  asPolicy(row: RateInventoryRow) {
    return row as CancellationPolicy;
  }

  asRatePlan(row: RateInventoryRow) {
    return row as RatePlan;
  }

  asTax(row: RateInventoryRow) {
    return row as TaxProfile;
  }

  asRateCalendar(row: RateInventoryRow) {
    return row as RoomRateCalendar;
  }

  asInventory(row: RateInventoryRow) {
    return row as RoomInventory;
  }

  private listRequest(query: any): Observable<RateInventoryPagedResult<any>> {
    switch (this.kind) {
      case 'meal-plans':
        return this.api.listMealPlans(query);
      case 'cancellation-policies':
        return this.api.listCancellationPolicies(query);
      case 'rate-plans':
        return this.api.listRatePlans(query);
      case 'tax-profiles':
        return this.api.listTaxProfiles(query);
      case 'room-rate-calendar':
        return this.api.listRoomRateCalendars(query);
      case 'room-inventory-calendar':
        return this.api.listRoomInventories(query);
    }
  }

  private saveRequest(request: any): Observable<unknown> {
    const id = this.editingRow ? this.rowId(this.editingRow) : null;
    switch (this.kind) {
      case 'meal-plans':
        return id ? this.api.updateMealPlan(Number(id), request as UpsertMealPlanRequest) : this.api.createMealPlan(request as UpsertMealPlanRequest);
      case 'cancellation-policies':
        return id ? this.api.updateCancellationPolicy(Number(id), request as UpsertCancellationPolicyRequest) : this.api.createCancellationPolicy(request as UpsertCancellationPolicyRequest);
      case 'rate-plans':
        return id ? this.api.updateRatePlan(id, request as UpsertRatePlanRequest) : this.api.createRatePlan(request as UpsertRatePlanRequest);
      case 'tax-profiles':
        return id ? this.api.updateTaxProfile(Number(id), request as UpsertTaxProfileRequest) : this.api.createTaxProfile(request as UpsertTaxProfileRequest);
      case 'room-rate-calendar':
        return id ? this.api.updateRoomRateCalendar(id, request as UpsertRoomRateCalendarRequest) : this.api.createRoomRateCalendar(request as UpsertRoomRateCalendarRequest);
      case 'room-inventory-calendar':
        return id ? this.api.updateRoomInventory(id, request as UpsertRoomInventoryRequest) : this.api.createRoomInventory(request as UpsertRoomInventoryRequest);
    }
  }

  private deleteRequest(row: RateInventoryRow): Observable<void> {
    const id = this.rowId(row);
    switch (this.kind) {
      case 'meal-plans':
        return this.api.deleteMealPlan(Number(id));
      case 'cancellation-policies':
        return this.api.deleteCancellationPolicy(Number(id));
      case 'rate-plans':
        return this.api.deleteRatePlan(id);
      case 'tax-profiles':
        return this.api.deleteTaxProfile(Number(id));
      case 'room-rate-calendar':
        return this.api.deleteRoomRateCalendar(id);
      case 'room-inventory-calendar':
        return this.api.deleteRoomInventory(id);
    }
  }

  private registerShellFilters(): void {
    const config = this.rateShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private rateShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: `rate-inventory-${this.kind}`,
      title: this.t('rateInventory.filtersTitle', 'Rate and inventory filters'),
      fields: this.rateFilterFields(),
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private rateFilterFields(): ShellTopFilterField[] {
    const fields: ShellTopFilterField[] = [];

    if (this.needsHotelFilter()) {
      fields.push({
        id: 'hotelId',
        label: this.t('master.hotel', 'Hotel'),
        type: 'select',
        options: this.hotelOptions(),
        width: 'lg',
      });
    }

    if (this.isCalendar()) {
      fields.push({
        id: 'roomTypeId',
        label: this.t('master.roomType', 'Room Type'),
        type: 'select',
        options: this.roomTypeOptions(),
        width: 'lg',
      });

      if (this.kind === 'room-rate-calendar') {
        fields.push({
          id: 'ratePlanId',
          label: this.t('master.ratePlan', 'Rate Plan'),
          type: 'select',
          options: this.ratePlanOptions(),
          width: 'lg',
        });
      }

      fields.push(
        {
          id: 'fromDate',
          label: this.t('common.from', 'From'),
          type: 'date',
          width: 'sm',
        },
        {
          id: 'toDate',
          label: this.t('common.to', 'To'),
          type: 'date',
          width: 'sm',
        },
        {
          id: 'stopSell',
          label: this.t('master.stopSell', 'Stop Sell'),
          type: 'select',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            { label: this.t('common.yes', 'Yes'), value: 'true' },
            { label: this.t('common.no', 'No'), value: 'false' },
          ],
        }
      );
    }

    fields.push({
      id: 'status',
      label: this.t('common.status', 'Status'),
      type: 'select',
      options: [
        { label: this.t('master.allStatus', 'All Status'), value: '' },
        { label: this.displayValue('Active'), value: 'Active' },
        { label: this.displayValue('Inactive'), value: 'Inactive' },
      ],
    });

    return fields;
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      hotelId: this.hotelId,
      roomTypeId: this.roomTypeId,
      ratePlanId: this.ratePlanId,
      fromDate: this.fromDate,
      toDate: this.toDate,
      stopSell: this.stopSell,
      status: this.status,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const nextHotelId = this.needsHotelFilter() ? values['hotelId'] || '' : '';
    const hotelChanged = nextHotelId !== this.hotelId;

    this.hotelId = nextHotelId;
    this.roomTypeId = this.isCalendar() && !hotelChanged ? values['roomTypeId'] || '' : '';
    this.ratePlanId = this.kind === 'room-rate-calendar' && !hotelChanged ? values['ratePlanId'] || '' : '';
    this.fromDate = this.isCalendar() ? values['fromDate'] || '' : '';
    this.toDate = this.isCalendar() ? values['toDate'] || '' : '';
    this.stopSell = this.isCalendar() ? values['stopSell'] || '' : '';
    this.status = values['status'] || '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.allHotels', 'All Hotels'), value: '' },
      ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
    ];
  }

  private roomTypeOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.allRoomTypes', 'All Room Types'), value: '' },
      ...this.filteredRoomTypes().map(roomType => ({ label: roomType.name, value: roomType.id })),
    ];
  }

  private ratePlanOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.allRatePlans', 'All Rate Plans'), value: '' },
      ...this.filteredRatePlans().map(ratePlan => ({ label: ratePlan.name, value: ratePlan.id })),
    ];
  }

  private emptyDraft() {
    const hotelId = this.hotelId || this.hotels[0]?.id || '';
    const today = new Date().toISOString().slice(0, 10);
    switch (this.kind) {
      case 'meal-plans':
        return { mealPlanCode: '', mealPlanName: '', description: '', displayOrder: 0, status: 'Active' };
      case 'cancellation-policies':
        return {
          policyCode: '',
          policyName: '',
          policyType: 'Both',
          description: '',
          freeCancellationBeforeHours: 0,
          cancellationChargeType: 'None',
          cancellationChargeValue: 0,
          noShowChargeType: 'None',
          noShowChargeValue: 0,
          refundAllowed: true,
          displayOrder: 0,
          status: 'Active',
        };
      case 'rate-plans':
        return {
          hotelId,
          ratePlanCode: '',
          ratePlanName: '',
          mealPlanId: null,
          cancellationPolicyId: null,
          noShowPolicyId: null,
          description: '',
          isRefundable: true,
          payAtHotelAllowed: true,
          onlinePaymentRequired: false,
          minimumStayNights: null,
          maximumStayNights: null,
          displayOrder: 0,
          status: 'Active',
        };
      case 'tax-profiles':
        return {
          taxProfileCode: '',
          taxProfileName: '',
          taxType: 'GST',
          taxPercentage: 0,
          effectiveFrom: today,
          effectiveTo: '',
          applicableOn: 'RoomAmount',
          displayOrder: 0,
          status: 'Active',
        };
      case 'room-rate-calendar':
        return {
          hotelId,
          roomTypeId: '',
          ratePlanId: '',
          fromDate: this.fromDate || today,
          toDate: this.toDate || this.fromDate || today,
          baseRate: 0,
          extraAdultRate: 0,
          extraChildRate: 0,
          extraBedRate: 0,
          minimumStayNights: null,
          maximumStayNights: null,
          stopSell: false,
          status: 'Active',
        };
      case 'room-inventory-calendar':
        return {
          hotelId,
          roomTypeId: '',
          fromDate: this.fromDate || today,
          toDate: this.toDate || this.fromDate || today,
          totalRooms: 0,
          bookedRooms: 0,
          blockedRooms: 0,
          stopSell: false,
          status: 'Active',
          remarks: '',
        };
    }
  }

  private draftFromRow(row: RateInventoryRow) {
    switch (this.kind) {
      case 'room-rate-calendar': {
        const rate = this.asRateCalendar(row);
        return { ...rate, toDate: rate.fromDate };
      }
      case 'room-inventory-calendar': {
        const inventory = this.asInventory(row);
        return { ...inventory, fromDate: inventory.inventoryDate, toDate: inventory.inventoryDate };
      }
      default:
        return { ...row };
    }
  }

  private normalizedDraft() {
    const emptyToNull = (value: unknown) => value === '' || value === undefined ? null : value;
    const numberOrNull = (value: unknown) => value === '' || value === null || value === undefined ? null : Number(value);
    const common = { ...this.draft };

    if ('displayOrder' in common) common.displayOrder = Number(common.displayOrder ?? 0);
    if ('mealPlanCode' in common) common.mealPlanCode = String(common.mealPlanCode ?? '').trim().toUpperCase();
    if ('policyCode' in common) common.policyCode = String(common.policyCode ?? '').trim().toUpperCase();
    if ('ratePlanCode' in common) common.ratePlanCode = String(common.ratePlanCode ?? '').trim().toUpperCase();
    if ('taxProfileCode' in common) common.taxProfileCode = String(common.taxProfileCode ?? '').trim().toUpperCase();

    for (const key of ['minimumStayNights', 'maximumStayNights', 'mealPlanId', 'cancellationPolicyId', 'noShowPolicyId']) {
      if (key in common) common[key] = numberOrNull(common[key]);
    }

    for (const key of ['effectiveTo', 'description', 'remarks']) {
      if (key in common) common[key] = emptyToNull(common[key]);
    }

    for (const key of ['baseRate', 'extraAdultRate', 'extraChildRate', 'extraBedRate', 'taxPercentage', 'cancellationChargeValue', 'noShowChargeValue']) {
      if (key in common) common[key] = Number(common[key] ?? 0);
    }

    for (const key of ['freeCancellationBeforeHours', 'totalRooms', 'bookedRooms', 'blockedRooms']) {
      if (key in common) common[key] = Number(common[key] ?? 0);
    }

    return common;
  }

  private resetFilters() {
    this.search = '';
    this.status = '';
    this.hotelId = '';
    this.roomTypeId = '';
    this.ratePlanId = '';
    this.fromDate = '';
    this.toDate = '';
    this.stopSell = '';
    this.page = 1;
    this.totalCount = 0;
    this.rows = [];
  }

  private valueKey(value: string) {
    return String(value)
      .replace(/([a-z0-9])([A-Z])/g, '$1-$2')
      .replace(/[\s_/]+/g, '-')
      .toLowerCase();
  }
}
