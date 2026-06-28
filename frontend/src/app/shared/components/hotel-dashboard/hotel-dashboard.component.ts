import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable, Subscription, forkJoin, of } from 'rxjs';
import { catchError, finalize } from 'rxjs/operators';
import { AuthService } from '../../../core/auth/auth.service';
import type { RateInventoryLookup } from '../../../core/models/rate-inventory.model';
import type {
  BookingSourceBreakdown,
  DashboardPanelItem,
  FrontDeskDashboardResponse,
  HousekeepingDashboardSummaryResponse,
  MaintenanceDashboardSummaryResponse,
  ManagementDashboardResponse,
  OccupancyTrend,
  ReportResult,
  ReportRow,
  RevenueDashboardResponse,
  RevenueTrend,
} from '../../../core/models/reports-dashboard.model';
import { RateInventoryService } from '../../../core/services/rate-inventory.service';
import { ReportsDashboardService } from '../../../core/services/reports-dashboard.service';
import { LanguageService } from '../../../core/services/language.service';
import { TranslationService } from '../../../core/services/translation.service';
import { repairMojibakeText } from '../../../core/text/mojibake.util';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../pms-ui';

interface SummaryCard {
  titleKey: string;
  titleFallback: string;
  value: number;
  valueKind?: 'number' | 'money';
  deltaKey: string;
  deltaFallback: string;
  deltaParams?: Record<string, string | number>;
  periodKey: string;
  periodFallback: string;
  icon: string;
  tone: 'up' | 'down';
  reportCode: string;
}

interface QuickStat {
  labelKey: string;
  labelFallback: string;
  value: number;
  valueKind?: 'number' | 'money' | 'percent';
  detailKey: string;
  detailFallback: string;
  tone: 'neutral' | 'good' | 'warn' | 'danger';
}

interface RoomStatus {
  labelKey: string;
  labelFallback: string;
  value: number;
  percent: number;
  color: string;
}

interface RevenueChartPoint {
  label: string;
  value: number;
}

interface ReservationBar {
  day: string;
  booked: number;
  blocked: number;
  bookedHeight: number;
  blockedHeight: number;
}

interface PlatformBreakdown {
  name: string;
  share: number;
  count: number;
  color: string;
}

interface BookingRow {
  id: string;
  guest: string;
  roomType: string;
  roomNumber: string;
  nights: number;
  checkIn: string;
  checkOut: string;
  status: string;
}

interface TaskItem {
  title: string;
  titleKey?: string;
  titleParams?: Record<string, string | number>;
  date: string;
  time: string;
  status: string;
  priority: string;
  assignee: string;
}

interface ActivityItem {
  title: string;
  titleKey?: string;
  description: string;
  descriptionKey?: string;
  descriptionParams?: Record<string, string | number>;
  time: string;
  icon: string;
}

interface DashboardPayload {
  management: ManagementDashboardResponse | null;
  frontDesk: FrontDeskDashboardResponse | null;
  revenue: RevenueDashboardResponse | null;
  housekeeping: HousekeepingDashboardSummaryResponse | null;
  maintenance: MaintenanceDashboardSummaryResponse | null;
  bookingReport: ReportResult | null;
}

const palette = ['#0f5f94', '#5f91b5', '#d9a441', '#f0cf80', '#b98422', '#e8eef3'];

@Component({
  selector: 'app-hotel-dashboard',
  standalone: true,
  imports: [FormsModule, RouterLink, PmsScreenLoaderComponent],
  styles: [
    `
      :host {
        display: table-cell;
        width: auto;
        height: calc(100vh - var(--erp-topbar-height, 44px));
        min-height: 0;
        vertical-align: top;
        background: #f4f7fa;
      }

      .hotel-dashboard {
        --dash-bg: #f5f8fb;
        --dash-card: #fff;
        --dash-text: var(--atithi-navy, #062c55);
        --dash-muted: #69798d;
        --dash-line: #d7e1ea;
        --dash-accent: var(--atithi-gold, #d9a441);
        --dash-accent-dark: var(--atithi-gold-dark, #b98422);
        --dash-info: #0f5f94;
        --dash-success: #16825f;
        --dash-danger: #b63d4a;
        --dash-purple: #6a4fb3;
        --dash-soft-blue: #e9f2f8;
        --dash-soft-gold: #fff3d6;
        --dash-soft-green: #e6f6ef;
        --dash-soft-red: #ffe2e4;
        color: var(--dash-text);
        position: relative;
        display: block;
        height: calc(100vh - var(--erp-topbar-height, 44px));
        min-height: 0;
        padding: 0 clamp(14px, 1.4vw, 20px) clamp(120px, 12vh, 160px);
        overflow-x: hidden;
        overflow-y: auto;
        overscroll-behavior: contain;
        scrollbar-color: #9baec1 #edf2f6;
        scrollbar-gutter: stable;
        scrollbar-width: thin;
        background:
          linear-gradient(180deg, #edf6fb 0, #f7f9fb 190px, #f4f7fa 100%);
        font-family: Inter, Raleway, Arial, sans-serif;
        width: 100%;
        min-width: 0;
      }

      .hotel-dashboard::-webkit-scrollbar {
        width: 11px;
      }

      .hotel-dashboard::-webkit-scrollbar-track {
        background: #edf2f6;
      }

      .hotel-dashboard::-webkit-scrollbar-thumb {
        border: 2px solid #edf2f6;
        border-radius: 999px;
        background: #9baec1;
      }

      .hotel-dashboard::-webkit-scrollbar-thumb:hover {
        background: #72879d;
      }

      .dashboard-topbar {
        display: flex;
        flex-wrap: nowrap;
        align-items: center;
        gap: 10px;
        margin-bottom: 12px;
        padding: 4px 0 2px;
      }

      .dashboard-title {
        margin: 0;
        font-size: clamp(18px, 1.35vw, 24px);
        font-weight: 900;
        line-height: 1.1;
        letter-spacing: 0;
        white-space: nowrap;
      }

      .dashboard-meta {
        display: flex;
        flex: 1 1 auto;
        flex-wrap: nowrap;
        gap: 8px;
        align-items: center;
        min-width: 0;
        overflow: hidden;
      }

      .dashboard-pill {
        display: inline-flex;
        align-items: center;
        gap: 8px;
        min-height: 30px;
        max-width: 100%;
        padding: 5px 10px;
        border: 1px solid #d8e4ef;
        border-radius: 999px;
        background: rgba(255, 255, 255, 0.88);
        box-shadow: 0 8px 18px rgba(6, 44, 85, 0.05);
        color: var(--dash-text);
        font-size: 11px;
        font-weight: 800;
      }

      .dashboard-pill.live {
        border-color: rgba(22, 130, 95, 0.2);
        background: linear-gradient(180deg, #f3fbf7 0, #ebf7f0 100%);
        color: var(--dash-success);
      }

      .dashboard-pill strong {
        color: var(--dash-text);
        font-size: 11px;
        font-weight: 900;
        white-space: nowrap;
      }

      .dashboard-pill-label {
        color: var(--dash-muted);
        font-size: 10px;
        font-weight: 900;
        letter-spacing: 0.04em;
        text-transform: uppercase;
      }

      .status-dot {
        width: 8px;
        height: 8px;
        border-radius: 999px;
        background: var(--dash-success);
        box-shadow: 0 0 0 4px rgba(22, 130, 95, 0.12);
      }

      .booking-search,
      .dashboard-select {
        width: 100%;
        min-width: 0;
        height: 40px;
        box-sizing: border-box;
        border: 1px solid var(--dash-line);
        border-radius: 10px;
        background: rgba(255, 255, 255, 0.96);
        box-shadow: 0 10px 24px rgba(6, 44, 85, 0.05);
        color: var(--dash-text);
        font: inherit;
        font-size: 13px;
        outline: 0;
      }

      .booking-search {
        padding: 0 15px;
      }

      .dashboard-select {
        padding: 0 12px;
        font-weight: 700;
      }

      .booking-search:focus,
      .dashboard-select:focus {
        border-color: var(--dash-info);
        box-shadow: 0 0 0 3px rgba(15, 95, 148, 0.12);
        background: #fff;
      }

      .icon-button {
        display: grid;
        place-items: center;
        width: 46px;
        height: 40px;
        border: 1px solid #cddbeb;
        border-radius: 10px;
        background: linear-gradient(180deg, #fff 0, #edf4fa 100%);
        box-shadow: 0 10px 24px rgba(6, 44, 85, 0.06);
        color: var(--dash-text);
        cursor: pointer;
        font-size: 18px;
        font-weight: 900;
        transition: transform 0.14s ease, box-shadow 0.14s ease, border-color 0.14s ease, background 0.14s ease;
      }

      .icon-button:hover {
        border-color: rgba(15, 95, 148, 0.35);
        background: linear-gradient(180deg, #fff 0, #e8f3fb 100%);
        transform: translateY(-1px);
      }

      .icon-button:focus-visible {
        outline: 3px solid rgba(15, 95, 148, 0.18);
        outline-offset: 2px;
      }

      .dashboard-refresh-button {
        margin-left: auto;
        flex: 0 0 auto;
      }

      .refresh-mark {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        font-size: 20px;
        line-height: 1;
      }

      .refresh-mark.is-loading {
        animation: dashboard-spin 0.9s linear infinite;
      }

      @keyframes dashboard-spin {
        to {
          transform: rotate(360deg);
        }
      }

      .dashboard-alert {
        margin-bottom: 14px;
        padding: 12px 14px;
        border: 1px solid #efb6b8;
        border-radius: 8px;
        background: #fff6f6;
        color: #9b252c;
        font-size: 13px;
        font-weight: 800;
      }

      .operations-strip {
        display: grid;
        grid-template-columns: repeat(4, minmax(0, 1fr));
        gap: 12px;
        margin: 0 0 18px;
      }

      .operations-chip {
        display: flex;
        justify-content: space-between;
        align-items: center;
        gap: 12px;
        min-height: 74px;
        padding: 12px 14px;
        border: 1px solid #d7e3ee;
        border-radius: 12px;
        background: rgba(255, 255, 255, 0.92);
        box-shadow: 0 12px 24px rgba(6, 44, 85, 0.05);
      }

      .operations-chip.good {
        border-color: rgba(22, 130, 95, 0.18);
        background: linear-gradient(180deg, #f7fcfa 0, #edf8f2 100%);
      }

      .operations-chip.warn {
        border-color: rgba(217, 164, 65, 0.22);
        background: linear-gradient(180deg, #fffaf0 0, #fff4dd 100%);
      }

      .operations-chip.danger {
        border-color: rgba(182, 61, 74, 0.18);
        background: linear-gradient(180deg, #fff6f6 0, #ffebec 100%);
      }

      .operations-chip > span {
        display: grid;
        gap: 4px;
        min-width: 0;
      }

      .operations-label {
        color: var(--dash-text);
        font-size: 14px;
        font-weight: 900;
        line-height: 1.25;
      }

      .operations-detail {
        color: var(--dash-muted);
        font-size: 11px;
        font-weight: 800;
        line-height: 1.35;
      }

      .operations-value {
        color: var(--dash-text);
        font-size: clamp(22px, 2vw, 28px);
        font-weight: 900;
        line-height: 1;
        font-variant-numeric: tabular-nums;
        white-space: nowrap;
      }

      .dashboard-shell {
        display: grid;
        grid-template-columns: minmax(0, 1fr) minmax(300px, 326px);
        gap: 18px;
        width: 100%;
      }

      .dashboard-side {
        align-self: start;
        display: grid;
        gap: 18px;
      }

      .summary-grid {
        display: grid;
        grid-template-columns: repeat(4, minmax(0, 1fr));
        gap: 14px;
        margin-bottom: 18px;
      }

      .metric-card,
      .dashboard-card {
        border-radius: 8px;
        background: var(--dash-card);
        border: 1px solid var(--dash-line);
        box-shadow: 0 14px 30px rgba(6, 44, 85, 0.07);
      }

      .metric-card {
        display: grid;
        align-content: space-between;
        min-height: 126px;
        padding: 17px;
        cursor: pointer;
        text-decoration: none;
        transition: transform 0.14s ease, box-shadow 0.14s ease, border-color 0.14s ease;
      }

      .metric-card:hover,
      .metric-card:focus-visible {
        border-color: rgba(15, 95, 148, 0.45);
        box-shadow: 0 16px 34px rgba(6, 44, 85, 0.1);
        transform: translateY(-1px);
      }

      .metric-card:focus-visible {
        outline: 3px solid rgba(15, 95, 148, 0.18);
        outline-offset: 2px;
      }

      .metric-head {
        display: flex;
        justify-content: space-between;
        gap: 12px;
        color: var(--dash-muted);
        font-size: 12px;
        font-weight: 900;
        line-height: 1.35;
      }

      .metric-icon {
        display: grid;
        place-items: center;
        flex: 0 0 auto;
        width: 32px;
        height: 32px;
        border-radius: 7px;
        background: color-mix(in srgb, var(--metric-accent) 13%, #fff);
        color: var(--metric-accent);
        font-size: 14px;
        font-weight: 900;
      }

      .metric-value {
        margin: 6px 0 12px;
        color: var(--dash-text);
        font-size: clamp(24px, 2.1vw, 30px);
        font-weight: 900;
        line-height: 1;
        font-variant-numeric: tabular-nums;
      }

      .metric-delta {
        display: inline-flex;
        align-items: center;
        max-width: 100%;
        min-height: 22px;
        padding: 3px 8px;
        border-radius: 999px;
        background: var(--dash-accent);
        color: #062c55;
        font-size: 11px;
        font-weight: 900;
        vertical-align: middle;
      }

      .metric-delta.down {
        background: var(--dash-soft-red);
        color: #a73737;
      }

      .metric-period {
        display: inline-block;
        margin-left: 6px;
        color: var(--dash-muted);
        font-size: 11px;
        vertical-align: middle;
      }

      .dashboard-grid {
        display: grid;
        grid-template-columns: minmax(270px, 0.52fr) minmax(0, 1fr);
        gap: 18px;
        width: 100%;
      }

      .dashboard-card {
        min-width: 0;
        padding: 18px;
        overflow: hidden;
      }

      .wide-card {
        grid-column: span 2;
      }

      .card-title-row {
        display: flex;
        justify-content: space-between;
        gap: 12px;
        align-items: center;
        margin-bottom: 16px;
      }

      .card-title {
        margin: 0;
        color: var(--dash-text);
        font-size: 16px;
        font-weight: 900;
      }

      .subtle-text {
        color: var(--dash-muted);
        font-size: 12px;
        font-weight: 800;
      }

      .muted-button {
        min-width: 34px;
        height: 34px;
        border: 0;
        border-radius: 7px;
        background: var(--dash-accent);
        color: var(--dash-text);
        cursor: pointer;
        font-size: 12px;
        font-weight: 900;
        padding: 0 12px;
      }

      .availability-bar {
        display: flex;
        height: 68px;
        overflow: hidden;
        border-radius: 8px;
        background: #edf2f6;
        box-shadow: inset 0 0 0 1px rgba(255, 255, 255, 0.76);
      }

      .availability-bar span {
        display: block;
        min-width: 0;
        border-right: 4px solid #fff;
      }

      .availability-bar span:last-child {
        border-right: 0;
      }

      .availability-stats {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
        gap: 16px 22px;
        margin-top: 18px;
      }

      .availability-stat {
        display: grid;
        grid-template-columns: 6px minmax(0, 1fr);
        gap: 10px;
        align-items: start;
        padding: 10px;
        border-radius: 8px;
        background: #f8fbfd;
      }

      .availability-mark {
        width: 6px;
        height: 44px;
        border-radius: 999px;
      }

      .stat-label {
        display: block;
        color: var(--dash-muted);
        font-size: 12px;
      }

      .stat-value {
        display: block;
        margin-top: 2px;
        font-size: clamp(23px, 2vw, 28px);
        font-weight: 900;
        line-height: 1.05;
        font-variant-numeric: tabular-nums;
      }

      .chart-frame {
        width: 100%;
        overflow: hidden;
        border-radius: 8px;
        background: linear-gradient(180deg, #fff 0, #f8fbfd 100%);
      }

      .revenue-chart {
        display: block;
        width: 100%;
        height: clamp(220px, 22vw, 256px);
      }

      .reservation-chart {
        display: flex;
        align-items: end;
        gap: clamp(9px, 1.3vw, 18px);
        height: 178px;
        padding: 10px 8px 0;
        border-bottom: 1px solid var(--dash-line);
        background:
          repeating-linear-gradient(0deg, transparent 0 35px, rgba(215, 225, 234, 0.52) 36px 37px);
      }

      .reservation-bar {
        display: grid;
        align-items: end;
        width: 34px;
        max-width: 100%;
        height: 150px;
        filter: drop-shadow(0 8px 12px rgba(6, 44, 85, 0.09));
      }

      .reservation-bar span:first-child {
        border-radius: 7px 7px 0 0;
        background: var(--dash-accent);
      }

      .reservation-bar span:last-child {
        border-radius: 0 0 7px 7px;
        background: var(--dash-info);
      }

      .reservation-labels {
        display: flex;
        justify-content: space-between;
        gap: 8px;
        margin-top: 8px;
        color: var(--dash-muted);
        font-size: 11px;
      }

      .reservation-legend,
      .platform-row {
        display: flex;
        align-items: center;
        gap: 8px;
      }

      .reservation-legend {
        justify-content: flex-end;
        margin-top: 10px;
        color: var(--dash-muted);
        font-size: 11px;
        font-weight: 800;
      }

      .legend-dot,
      .platform-dot {
        width: 8px;
        height: 8px;
        border-radius: 50%;
      }

      .platform-layout {
        display: grid;
        grid-template-columns: minmax(150px, 190px) 1fr;
        gap: 24px;
        align-items: center;
      }

      .donut {
        position: relative;
        width: min(180px, 100%);
        aspect-ratio: 1;
        border-radius: 50%;
        background: conic-gradient(#e8eef3 0 100%);
        box-shadow: inset 0 0 0 1px rgba(6, 44, 85, 0.04), 0 14px 28px rgba(6, 44, 85, 0.08);
      }

      .donut::after {
        content: "";
        position: absolute;
        inset: 25%;
        border-radius: 50%;
        background: #fff;
      }

      .platform-list {
        display: grid;
        gap: 9px;
        color: var(--dash-muted);
        font-size: 12px;
      }

      .platform-row {
        display: grid;
        grid-template-columns: 10px 46px minmax(0, 1fr) 44px;
        min-height: 32px;
        padding: 7px 8px;
        border-radius: 8px;
        background: #f8fbfd;
        color: var(--dash-muted);
      }

      .platform-row strong {
        color: var(--dash-text);
      }

      .booking-toolbar {
        display: grid;
        grid-template-columns: minmax(0, 1fr) 140px;
        gap: 12px;
        min-width: min(100%, 440px);
      }

      .booking-table-wrap {
        overflow-x: auto;
      }

      .booking-table {
        width: 100%;
        min-width: 820px;
        border-collapse: separate;
        border-spacing: 0;
        color: var(--dash-text);
        font-size: 12px;
      }

      .booking-table th,
      .booking-table td {
        padding: 13px 12px;
        text-align: left;
        border-bottom: 1px solid var(--dash-line);
        vertical-align: middle;
      }

      .booking-table th {
        position: sticky;
        top: 0;
        z-index: 1;
        background: #eef6fb;
        color: var(--dash-muted);
        font-size: 11px;
        font-weight: 900;
      }

      .sort-button {
        display: inline-flex;
        gap: 5px;
        align-items: center;
        border: 0;
        background: transparent;
        color: inherit;
        cursor: pointer;
        font: inherit;
        font-weight: 900;
      }

      .pill {
        display: inline-flex;
        align-items: center;
        border-radius: 999px;
        padding: 4px 9px;
        font-size: 11px;
        font-weight: 900;
        white-space: nowrap;
      }

      .room-pill,
      .status-checked-in,
      .status-confirmed,
      .status-checkedin {
        background: var(--dash-soft-gold);
        color: var(--dash-text);
      }

      .status-pending,
      .status-hold {
        background: #fff1b8;
        color: #7b5a00;
      }

      .status-checked-out,
      .status-checkedout {
        background: #e6f4ff;
        color: #1b638f;
      }

      .status-cancelled,
      .status-no-show,
      .status-noshow {
        background: var(--dash-soft-red);
        color: #a73737;
      }

      .empty-row {
        text-align: center !important;
        color: var(--dash-muted);
        font-weight: 800;
      }

      .rating-score {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        width: 74px;
        height: 50px;
        border-radius: 8px;
        background: var(--dash-soft-gold);
        font-size: 28px;
        font-weight: 900;
      }

      .rating-head {
        display: flex;
        align-items: center;
        gap: 14px;
        margin-bottom: 18px;
      }

      .rating-label {
        display: block;
        font-weight: 900;
      }

      .rating-count {
        display: block;
        color: var(--dash-muted);
        font-size: 11px;
      }

      .rating-row {
        display: grid;
        grid-template-columns: 80px minmax(0, 1fr) 28px;
        gap: 10px;
        align-items: center;
        margin-top: 12px;
        color: var(--dash-muted);
        font-size: 12px;
      }

      .rating-line {
        height: 7px;
        overflow: hidden;
        border-radius: 999px;
        background: #edf2f6;
      }

      .rating-line span {
        display: block;
        height: 100%;
        border-radius: inherit;
        background: var(--dash-accent);
      }

      .task-list,
      .activity-list {
        display: grid;
        gap: 10px;
      }

      .task {
        display: grid;
        grid-template-columns: 16px minmax(0, 1fr);
        gap: 10px;
        padding: 12px;
        border-radius: 8px;
        border: 1px solid rgba(15, 95, 148, 0.08);
        background: #eef6fb;
      }

      .task:nth-child(even) {
        border-color: rgba(217, 164, 65, 0.16);
        background: #fff7e3;
      }

      .task-check {
        width: 10px;
        height: 10px;
        margin-top: 3px;
        border-radius: 50%;
        border: 2px solid var(--dash-info);
        background: #fff;
      }

      .task-date,
      .task-meta,
      .activity-desc,
      .activity-time {
        color: var(--dash-muted);
        font-size: 11px;
      }

      .task-title,
      .activity-title {
        margin: 3px 0 5px;
        color: var(--dash-text);
        font-size: 12px;
        font-weight: 900;
        line-height: 1.35;
      }

      .activity {
        display: grid;
        grid-template-columns: 30px minmax(0, 1fr);
        gap: 10px;
        padding: 10px 0;
        border-bottom: 1px solid var(--dash-line);
      }

      .activity-icon {
        display: grid;
        place-items: center;
        width: 28px;
        height: 28px;
        border-radius: 50%;
        background: var(--dash-soft-blue);
        color: var(--dash-info);
        font-weight: 900;
      }

      @media (max-width: 1320px) {
        .dashboard-shell {
          grid-template-columns: 1fr;
        }

        .dashboard-side {
          display: grid;
          grid-template-columns: repeat(3, minmax(0, 1fr));
          gap: 18px;
        }
      }

      @media (max-width: 1120px) {
        .operations-strip {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .summary-grid,
        .dashboard-side {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .dashboard-grid {
          grid-template-columns: 1fr;
        }

        .wide-card {
          grid-column: auto;
        }
      }

      @media (max-width: 991px) {
        :host {
          display: block;
          height: auto;
        }

        .hotel-dashboard {
          height: auto;
          min-height: calc(100vh - var(--erp-topbar-height, 44px));
          overflow: visible;
        }
      }

      @media (max-width: 760px) {
        .hotel-dashboard {
          padding: 0 14px 72px !important;
        }

        .operations-strip,
        .summary-grid,
        .dashboard-side,
        .booking-toolbar,
        .platform-layout {
          grid-template-columns: 1fr;
        }

        .dashboard-topbar {
          flex-wrap: wrap;
          align-items: flex-start;
        }

        .dashboard-meta {
          flex-basis: 100%;
          flex-wrap: wrap;
          overflow: visible;
        }

        .dashboard-refresh-button,
        .icon-button {
          width: 46px;
        }

        .dashboard-refresh-button {
          margin-left: 0;
        }

        .availability-stats {
          grid-template-columns: 1fr;
        }

        .reservation-chart {
          justify-content: space-between;
        }

        .reservation-bar {
          width: 28px;
        }
      }
    `,
  ],
  template: `
    <section class="hotel-dashboard">
      <section class="dashboard-topbar">
        <h1 class="dashboard-title">{{ t('legacyDashboard.title', 'Dashboard') }}</h1>
        <section class="dashboard-meta" [attr.aria-label]="t('legacyDashboard.sectionLabel', 'Operations dashboard')">
          <span class="dashboard-pill live">
            <span class="status-dot" aria-hidden="true"></span>
            <span>{{ t('legacyDashboard.liveOperations', 'Live operations') }}</span>
          </span>
          <span class="dashboard-pill">
            <span class="dashboard-pill-label">{{ t('reports.filters.businessDate', 'Business date') }}</span>
            <strong>{{ formatDate(businessDate) }}</strong>
          </span>
        </section>
        <button type="button" class="icon-button dashboard-refresh-button" [attr.aria-label]="t('legacyDashboard.refreshDashboard', 'Refresh dashboard')" [title]="t('common.refresh', 'Refresh')" (click)="refresh()">
          <span class="refresh-mark" [class.is-loading]="loading" aria-hidden="true">&#8635;</span>
        </button>
      </section>

      @if (errorMessage) {
        <section class="dashboard-alert">{{ errorMessage }}</section>
      }

      @if (loading) {
        <app-pms-screen-loader
          [message]="t('common.loading', 'Loading')"
          [subtext]="t('legacyDashboard.loadingSubtext', 'Preparing dashboard data.')">
        </app-pms-screen-loader>
      }

      <section class="operations-strip">
        @for (stat of quickStats; track stat.labelKey) {
          <section class="operations-chip" [class.good]="stat.tone === 'good'" [class.warn]="stat.tone === 'warn'" [class.danger]="stat.tone === 'danger'">
            <span>
              <span class="operations-label">{{ t(stat.labelKey, stat.labelFallback) }}</span>
              <span class="operations-detail">{{ t(stat.detailKey, stat.detailFallback) }}</span>
            </span>
            <strong class="operations-value">{{ quickStatValue(stat) }}</strong>
          </section>
        }
      </section>

      <section class="dashboard-shell">
        <section class="dashboard-main">
          <section class="summary-grid">
            @for (card of summaryCards; track card.titleKey; let first = $first) {
              <a
                class="metric-card"
                [class.featured]="first"
                [routerLink]="['/admin/reports', card.reportCode]"
                [attr.aria-label]="openReportLabel(card)"
              >
                <section class="metric-head">
                  <span>{{ t(card.titleKey, card.titleFallback) }}</span>
                  <span class="metric-icon">{{ card.icon }}</span>
                </section>
                <p class="metric-value">{{ cardValue(card) }}</p>
                <section class="metric-footer">
                  <span>
                    <span class="metric-delta" [class.down]="card.tone === 'down'">{{ summaryDelta(card) }}</span>
                    <span class="metric-period">{{ t(card.periodKey, card.periodFallback) }}</span>
                  </span>
                  <span class="metric-progress" aria-hidden="true"><span [style.width.%]="metricProgress(card)"></span></span>
                </section>
              </a>
            }
          </section>

          <section class="dashboard-grid">
            <article class="dashboard-card">
              <section class="card-title-row">
                <h2 class="card-title">{{ t('legacyDashboard.roomStatusOverview', 'Room Status') }}</h2>
                <span class="subtle-text">{{ selectedHotelName }}</span>
              </section>
              <section class="availability-bar" [attr.aria-label]="t('legacyDashboard.roomStatusDistribution', 'Room status distribution')">
                @for (status of roomStatusDistribution; track status.labelKey) {
                  <span [style.width.%]="status.percent" [style.background]="status.color"></span>
                }
              </section>
              <section class="availability-stats">
                @for (status of roomStatusDistribution; track status.labelKey) {
                  <section class="availability-stat">
                    <span class="availability-mark" [style.background]="status.color"></span>
                    <span>
                      <span class="stat-label">{{ t(status.labelKey, status.labelFallback) }}</span>
                      <span class="stat-value">{{ status.value }}</span>
                    </span>
                  </section>
                }
              </section>
            </article>

            <article class="dashboard-card">
              <section class="card-title-row">
                <h2 class="card-title">{{ t('legacyDashboard.revenue', 'Revenue') }}</h2>
                <select class="dashboard-select" [(ngModel)]="rangePreset" (ngModelChange)="rangeChanged($event)">
                  <option value="7">{{ t('legacyDashboard.last7Days', 'Last 7 Days') }}</option>
                  <option value="30">{{ t('legacyDashboard.last30Days', 'Last 30 Days') }}</option>
                  <option value="month">{{ t('legacyDashboard.thisMonth', 'This Month') }}</option>
                </select>
              </section>
              <section class="revenue-mini-grid">
                <section class="revenue-mini">
                  <span>{{ t('legacyDashboard.collected', 'Collected') }}</span>
                  <strong>{{ currencyValue(revenueCollected) }}</strong>
                </section>
                <section class="revenue-mini">
                  <span>{{ t('legacyDashboard.balanceDue', 'Balance Due') }}</span>
                  <strong>{{ currencyValue(outstandingBalance) }}</strong>
                </section>
                <section class="revenue-mini">
                  <span>{{ t('legacyDashboard.occupancy', 'Occupancy') }}</span>
                  <strong>{{ percentValue(occupancyPercentage) }}</strong>
                </section>
              </section>
              <section class="chart-frame">
                <svg class="revenue-chart" viewBox="0 0 640 238" role="img" [attr.aria-label]="t('legacyDashboard.revenueTrendChart', 'Revenue trend line chart')">
                  <defs>
                    <linearGradient id="hotelDashboardRevenueFill" x1="0" x2="0" y1="0" y2="1">
                      <stop offset="0%" stop-color="#d9a441" stop-opacity="0.35" />
                      <stop offset="100%" stop-color="#0f5f94" stop-opacity="0.08" />
                    </linearGradient>
                  </defs>
                  <path d="M24 190 H620 M24 146 H620 M24 102 H620 M24 58 H620" stroke="#dde5ec" />
                  <path [attr.d]="revenueAreaPath" fill="url(#hotelDashboardRevenueFill)" />
                  <polyline [attr.points]="revenueLinePoints" fill="none" stroke="#d9a441" stroke-width="3" stroke-linecap="round" stroke-linejoin="round" />
                  <path [attr.d]="revenuePeakGuidePath" stroke="#d9a441" stroke-dasharray="4 4" />
                  <circle [attr.cx]="revenuePeak.x" [attr.cy]="revenuePeak.y" r="7" fill="#fff" stroke="#d9a441" stroke-width="3" />
                  <rect [attr.x]="revenuePeak.labelX" y="18" width="112" height="44" rx="7" fill="#fff3d6" />
                  <text [attr.x]="revenuePeak.labelX + 10" y="35" fill="#062c55" font-size="10" font-weight="700">{{ t('legacyDashboard.totalRevenue', 'Total Revenue') }}</text>
                  <text [attr.x]="revenuePeak.labelX + 10" y="51" fill="#062c55" font-size="12" font-weight="900">{{ revenuePeak.label }}</text>
                  @for (axis of revenueAxisLabels; track axis.text) {
                    <text [attr.x]="axis.x" y="210" fill="#6f7c8b" font-size="11">{{ axis.text }}</text>
                  }
                </svg>
              </section>
            </article>

            <article class="dashboard-card">
              <section class="card-title-row">
                <h2 class="card-title">{{ t('legacyDashboard.occupancyTrend', 'Occupancy Trend') }}</h2>
                <span class="subtle-text">{{ t('legacyDashboard.bookedBlockedRooms', 'Booked / blocked rooms') }}</span>
              </section>
              <section class="reservation-chart" [attr.aria-label]="t('legacyDashboard.bookedAndBlockedRooms', 'Booked and blocked rooms')">
                @for (bar of reservationBars; track bar.day) {
                  <section class="reservation-bar" [title]="reservationBarTitle(bar)">
                    <span [style.height.px]="bar.blockedHeight"></span>
                    <span [style.height.px]="bar.bookedHeight"></span>
                  </section>
                }
              </section>
              <section class="reservation-labels">
                @for (bar of reservationBars; track bar.day) {
                  <span>{{ axisLabel(bar.day) }}</span>
                }
              </section>
              <section class="reservation-legend">
                <span class="legend-dot" style="background:#0f5f94"></span> {{ t('legacyDashboard.booked', 'Booked') }}
                <span class="legend-dot" style="background:#d9a441"></span> {{ t('legacyDashboard.blocked', 'Blocked') }}
              </section>
            </article>

            <article class="dashboard-card">
              <section class="card-title-row">
                <h2 class="card-title">{{ t('legacyDashboard.bookingBySource', 'Booking by Source') }}</h2>
                <span class="subtle-text">{{ t('legacyDashboard.bookingCount', '{count} bookings', { count: platformTotal }) }}</span>
              </section>
              <section class="platform-layout">
                <section class="donut" [attr.aria-label]="t('legacyDashboard.bookingBySourceChart', 'Booking by source donut chart')" [style.background]="platformGradient">
                  <span class="donut-center">{{ numberValue(platformTotal) }}</span>
                </section>
                <section class="platform-list">
                  @for (platform of platforms; track platform.name) {
                    <section class="platform-row">
                      <span class="platform-dot" [style.background]="platform.color"></span>
                      <strong>{{ platform.share }}%</strong>
                      <span>{{ platform.name }}</span>
                      <span>{{ numberValue(platform.count) }}</span>
                    </section>
                  } @empty {
                    <section class="subtle-text">{{ t('legacyDashboard.noBookingSourceData', 'No booking source data available.') }}</section>
                  }
                </section>
              </section>
            </article>

            <article class="dashboard-card wide-card">
              <section class="card-title-row">
                <h2 class="card-title">{{ t('legacyDashboard.bookingList', 'Booking List') }}</h2>
                <section class="booking-toolbar">
                  <input
                    class="booking-search"
                    type="search"
                    [placeholder]="t('legacyDashboard.bookingSearchPlaceholder', 'Search guest, status, booking')"
                    [(ngModel)]="searchText"
                  />
                  <select class="dashboard-select" [(ngModel)]="statusFilter">
                    @for (status of bookingStatuses; track status) {
                      <option [value]="status">{{ statusLabel(status) }}</option>
                    }
                  </select>
                </section>
              </section>
              <section class="booking-table-wrap">
                <table class="booking-table">
                  <thead>
                    <tr>
                      @for (column of bookingColumns; track column.key) {
                        <th>
                          <button type="button" class="sort-button">
                            {{ t(column.labelKey, column.labelFallback) }} <span>^</span>
                          </button>
                        </th>
                      }
                    </tr>
                  </thead>
                  <tbody>
                    @for (row of filteredBookings; track row.id) {
                      <tr>
                        <td>{{ row.id }}</td>
                        <td>{{ row.guest }}</td>
                        <td><span class="pill room-pill">{{ row.roomType }}</span></td>
                        <td>{{ row.roomNumber }}</td>
                        <td>{{ bookingDuration(row) }}</td>
                        <td>{{ formatDate(row.checkIn) }} - {{ formatDate(row.checkOut) }}</td>
                        <td><span class="pill {{ statusClass(row.status) }}">{{ statusLabel(row.status) }}</span></td>
                      </tr>
                    } @empty {
                      <tr>
                        <td class="empty-row" colspan="7">{{ t('legacyDashboard.noBookingsMatch', 'No bookings match the selected search or status.') }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </section>
            </article>
          </section>
        </section>

        <aside class="dashboard-side">
          <article class="dashboard-card">
            <section class="card-title-row">
              <h2 class="card-title">{{ t('legacyDashboard.overallRating', 'Overall Rating') }}</h2>
              <span class="subtle-text">{{ t('legacyDashboard.guestFeedback', 'Guest feedback') }}</span>
            </section>
            <section class="rating-head">
              <span class="rating-score">4.6</span>
              <span>
                <span class="rating-label">{{ t('legacyDashboard.impressive', 'Impressive') }}</span>
                <span class="rating-count">{{ t('legacyDashboard.reviewCount', 'from {count} reviews', { count: 254 }) }}</span>
              </span>
            </section>
            @for (rating of ratings; track rating.labelKey) {
              <section class="rating-row">
                <span>{{ t(rating.labelKey, rating.labelFallback) }}</span>
                <span class="rating-line"><span [style.width.%]="rating.value * 20"></span></span>
                <strong>{{ rating.value }}</strong>
              </section>
            }
          </article>

          <article class="dashboard-card">
            <section class="card-title-row">
              <h2 class="card-title">{{ t('legacyDashboard.tasks', 'Tasks') }}</h2>
              <button type="button" class="muted-button" [attr.aria-label]="t('legacyDashboard.addNewTask', 'Add new task')">+</button>
            </section>
            <section class="task-list">
              @for (task of tasks; track task.title) {
                <section class="task">
                  <span class="task-check" aria-hidden="true"></span>
                  <span>
                    <span class="task-date">{{ formatDate(task.date) }} - {{ relativeTimeLabel(task.time) }}</span>
                    <p class="task-title">{{ taskTitle(task) }}</p>
                    <span class="task-meta">{{ taskStatusLabel(task.status) }} - {{ taskPriorityLabel(task.priority) }} - {{ taskAssigneeLabel(task.assignee) }}</span>
                  </span>
                </section>
              } @empty {
                <section class="panel-empty">{{ t('legacyDashboard.noOpenTasks', 'No open operational tasks.') }}</section>
              }
            </section>
          </article>

          <article class="dashboard-card">
            <section class="card-title-row">
              <h2 class="card-title">{{ t('legacyDashboard.recentActivities', 'Recent Activities') }}</h2>
              <span class="subtle-text">{{ t('legacyDashboard.today', 'Today') }}</span>
            </section>
            <section class="activity-list">
              @for (activity of activities; track activity.title) {
                <section class="activity">
                  <span class="activity-icon">{{ activity.icon }}</span>
                  <span>
                    <span class="activity-time">{{ relativeDateLabel(activity.time) }}</span>
                    <p class="activity-title">{{ activityTitle(activity) }}</p>
                    <span class="activity-desc">{{ activityDescription(activity) }}</span>
                  </span>
                </section>
              } @empty {
                <section class="panel-empty">{{ t('legacyDashboard.noRecentActivities', 'No recent activity for today.') }}</section>
              }
            </section>
          </article>
        </aside>
      </section>
    </section>
  `,
})
export class HotelDashboardComponent implements OnInit, OnDestroy {
  private readonly auth = inject(AuthService);
  private readonly hotelsApi = inject(RateInventoryService);
  private readonly dashboardApi = inject(ReportsDashboardService);
  private readonly languageService = inject(LanguageService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly translations = inject(TranslationService);
  private readonly subscriptions = new Subscription();
  private unregisterShellFilters: (() => void) | null = null;

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  rangePreset = 'month';
  fromDate = firstDayOfMonth();
  toDate = today();
  businessDate = today();
  loading = false;
  errorMessage = '';
  searchText = '';
  statusFilter = 'All Status';

  summaryCards: SummaryCard[] = this.emptySummaryCards();
  quickStats: QuickStat[] = this.emptyQuickStats();
  revenueTotal = 0;
  revenueCollected = 0;
  outstandingBalance = 0;
  occupancyPercentage = 0;

  roomStatusDistribution: RoomStatus[] = roomStatuses(0, 0, 0, 0);
  revenueSeries: RevenueChartPoint[] = [{ label: 'Today', value: 0 }];
  reservationBars: ReservationBar[] = [];
  platforms: PlatformBreakdown[] = [];
  bookings: BookingRow[] = [];
  tasks: TaskItem[] = [];
  activities: ActivityItem[] = [];

  readonly ratings = [
    { labelKey: 'legacyDashboard.rating.facilities', labelFallback: 'Facilities', value: 4.4 },
    { labelKey: 'legacyDashboard.rating.cleanliness', labelFallback: 'Cleanliness', value: 4.7 },
    { labelKey: 'legacyDashboard.rating.services', labelFallback: 'Services', value: 4.6 },
    { labelKey: 'legacyDashboard.rating.comfort', labelFallback: 'Comfort', value: 4.8 },
    { labelKey: 'legacyDashboard.rating.location', labelFallback: 'Location', value: 4.5 },
  ];

  readonly bookingStatuses = ['All Status', 'Checked-In', 'Pending', 'Checked-Out', 'Cancelled', 'Confirmed', 'No-Show'];

  readonly bookingColumns: { key: keyof BookingRow; labelKey: string; labelFallback: string }[] = [
    { key: 'id', labelKey: 'legacyDashboard.bookingId', labelFallback: 'Booking ID' },
    { key: 'guest', labelKey: 'frontOffice.common.guestName', labelFallback: 'Guest Name' },
    { key: 'roomType', labelKey: 'master.roomType', labelFallback: 'Room Type' },
    { key: 'roomNumber', labelKey: 'legacyDashboard.roomNumber', labelFallback: 'Room Number' },
    { key: 'nights', labelKey: 'legacyDashboard.duration', labelFallback: 'Duration' },
    { key: 'checkIn', labelKey: 'legacyDashboard.checkInOut', labelFallback: 'Check-In & Check-Out' },
    { key: 'status', labelKey: 'common.status', labelFallback: 'Status' },
  ];

  get selectedHotelName() {
    return displayText(this.hotels.find(hotel => hotel.id === this.hotelId)?.name ?? this.t('master.hotel', 'Hotel'));
  }

  get filteredBookings() {
    const search = this.searchText.trim().toLowerCase();
    return this.bookings.filter(row => {
      const matchesStatus = this.statusFilter === 'All Status' || row.status === this.statusFilter;
      const text = `${row.id} ${row.guest} ${row.roomType} ${row.roomNumber} ${row.status}`.toLowerCase();
      return matchesStatus && (!search || text.includes(search));
    });
  }

  get revenueLinePoints() {
    return this.chartPoints().map(point => `${point.x},${point.y}`).join(' ');
  }

  get revenueAreaPath() {
    const points = this.chartPoints();
    if (!points.length) return '';
    const line = points.map((point, index) => `${index === 0 ? 'M' : 'L'} ${point.x} ${point.y}`).join(' ');
    return `${line} L ${points.at(-1)?.x ?? 34} 198 L ${points[0].x} 198 Z`;
  }

  get revenuePeak() {
    const points = this.chartPoints();
    const peak = points.reduce((current, item) => item.value > current.value ? item : current, points[0] ?? { x: 34, y: 190, value: 0 });
    return {
      ...peak,
      label: this.money(peak.value),
      labelX: Math.min(504, Math.max(24, peak.x - 56)),
    };
  }

  get revenuePeakGuidePath() {
    return `M ${this.revenuePeak.x} 58 V198`;
  }

  get revenueAxisLabels() {
    const points = this.chartPoints();
    if (points.length <= 6) return points.map(point => ({ x: point.x - 18, text: this.axisLabel(point.label) }));
    const indexes = [0, Math.floor(points.length / 4), Math.floor(points.length / 2), Math.floor(points.length * 0.75), points.length - 1];
    return Array.from(new Set(indexes)).map(index => ({ x: points[index].x - 18, text: this.axisLabel(points[index].label) }));
  }

  get platformTotal() {
    return this.platforms.reduce((sum, item) => sum + item.count, 0);
  }

  get platformGradient() {
    if (!this.platforms.length || this.platformTotal <= 0) return 'conic-gradient(#e8eef3 0 100%)';
    let start = 0;
    const stops = this.platforms.map((platform, index) => {
      const end = index === this.platforms.length - 1 ? 100 : start + (platform.count / this.platformTotal) * 100;
      const stop = `${platform.color} ${start.toFixed(2)}% ${end.toFixed(2)}%`;
      start = end;
      return stop;
    });
    return `conic-gradient(${stops.join(', ')})`;
  }

  ngOnInit() {
    this.loadHotels();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
    this.subscriptions.unsubscribe();
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    const value = this.translations.translateOrDefault(key, fallback);
    return params
      ? Object.entries(params).reduce((message, [name, replacement]) => {
        const displayValue = typeof replacement === 'number' ? this.number(replacement) : replacement;
        return message.replaceAll(`{${name}}`, String(displayValue));
      }, value)
      : value;
  }

  openReportLabel(card: SummaryCard) {
    return this.t('legacyDashboard.openReport', 'Open {name} report', {
      name: this.t(card.titleKey, card.titleFallback),
    });
  }

  cardValue(card: SummaryCard) {
    return card.valueKind === 'money' ? this.money(card.value) : this.number(card.value);
  }

  quickStatValue(stat: QuickStat) {
    if (stat.valueKind === 'money') return this.money(stat.value);
    if (stat.valueKind === 'percent') return `${this.number(stat.value)}%`;
    return this.number(stat.value);
  }

  metricProgress(card: SummaryCard) {
    if (card.valueKind === 'money') {
      return this.revenueTotal > 0 ? clampPercent((card.value / this.revenueTotal) * 100) : 0;
    }

    const max = Math.max(...this.summaryCards.filter(item => item.valueKind !== 'money').map(item => item.value), 1);
    return clampPercent((card.value / max) * 100);
  }

  currencyValue(value: number) {
    return this.money(value);
  }

  percentValue(value: number) {
    return `${this.number(value)}%`;
  }

  numberValue(value: number) {
    return this.number(value);
  }

  summaryDelta(card: SummaryCard) {
    const params = card.deltaParams
      ? Object.fromEntries(Object.entries(card.deltaParams).map(([key, value]) => [
        key,
        typeof value === 'number' ? this.number(value) : value,
      ]))
      : undefined;
    return this.t(card.deltaKey, card.deltaFallback, params);
  }

  reservationBarTitle(bar: ReservationBar) {
    return this.t('legacyDashboard.reservationBarTitle', '{booked} booked, {blocked} blocked', {
      booked: bar.booked,
      blocked: bar.blocked,
    });
  }

  statusLabel(status: string) {
    if (status === 'All Status') return this.t('master.allStatus', 'All Status');
    return this.t(statusTranslationKey(status), status);
  }

  bookingDuration(row: BookingRow) {
    return this.t(row.nights === 1 ? 'legacyDashboard.oneNight' : 'legacyDashboard.nights', row.nights === 1 ? '{count} night' : '{count} nights', {
      count: row.nights || 0,
    });
  }

  taskTitle(task: TaskItem) {
    return task.titleKey ? this.t(task.titleKey, task.title, task.titleParams) : task.title;
  }

  taskStatusLabel(status: string) {
    return this.t(taskStatusTranslationKey(status), status);
  }

  taskPriorityLabel(priority: string) {
    return this.t(taskPriorityTranslationKey(priority), priority);
  }

  taskAssigneeLabel(assignee: string) {
    return this.t(taskAssigneeTranslationKey(assignee), assignee);
  }

  activityTitle(activity: ActivityItem) {
    return activity.titleKey ? this.t(activity.titleKey, activity.title) : activity.title;
  }

  activityDescription(activity: ActivityItem) {
    return activity.descriptionKey ? this.t(activity.descriptionKey, activity.description, activity.descriptionParams) : activity.description;
  }

  relativeTimeLabel(value: string) {
    return value === 'Today' ? this.t('legacyDashboard.today', 'Today') : value;
  }

  relativeDateLabel(value: string) {
    return value === 'Today' ? this.t('legacyDashboard.today', 'Today') : this.formatDate(value);
  }

  axisLabel(value: string) {
    return value === 'Today' ? this.t('legacyDashboard.today', 'Today') : value;
  }

  formatDate(value: string) {
    return formatDate(value, this.locale());
  }

  refresh() {
    this.loadDashboard();
  }

  rangeChanged(value: string) {
    const now = new Date();
    if (value === '7' || value === '30') {
      const days = Number(value);
      const start = new Date(now);
      start.setDate(start.getDate() - days + 1);
      this.fromDate = toIsoDate(start);
    } else {
      this.fromDate = firstDayOfMonth();
    }

    this.toDate = today();
    this.loadDashboard();
  }

  loadDashboard() {
    if (!this.hotelId) return;
    this.loading = true;
    this.errorMessage = '';

    const request = forkJoin({
      management: this.safe(this.dashboardApi.managementDashboard(this.hotelId, { fromDate: this.fromDate, toDate: this.toDate })),
      frontDesk: this.safe(this.dashboardApi.frontDeskDashboard(this.hotelId, { businessDate: this.businessDate })),
      revenue: this.safe(this.dashboardApi.revenueDashboard(this.hotelId, { fromDate: this.fromDate, toDate: this.toDate, groupBy: 'day' })),
      housekeeping: this.safe(this.dashboardApi.housekeepingSummary(this.hotelId, { businessDate: this.businessDate })),
      maintenance: this.safe(this.dashboardApi.maintenanceSummary(this.hotelId, { businessDate: this.businessDate })),
      bookingReport: this.safe(this.dashboardApi.report('booking-report', {
        hotelId: this.hotelId,
        fromDate: this.fromDate,
        toDate: this.toDate,
        pageNumber: 1,
        pageSize: 8,
        sortDirection: 'desc',
      })),
    });

    this.subscriptions.add(request.pipe(finalize(() => this.loading = false)).subscribe(payload => {
      const hasLiveData = payload.management || payload.frontDesk || payload.revenue || payload.housekeeping || payload.maintenance;
      if (!hasLiveData) {
        this.errorMessage = this.t('legacyDashboard.liveDataUnavailable', 'Live dashboard data is unavailable. Showing an empty operational view.');
      }

      this.applyPayload(payload);
    }));
  }

  statusClass(status: string) {
    return `status-${status.toLowerCase().replace(/[^a-z0-9]+/g, '-')}`;
  }

  private money(value: number) {
    return money(value, this.locale());
  }

  private number(value: number) {
    return number(value, this.locale());
  }

  private locale() {
    return this.languageService.currentLanguage;
  }

  private emptySummaryCards(): SummaryCard[] {
    return [
      {
        titleKey: 'legacyDashboard.newBookings',
        titleFallback: 'New Bookings',
        value: 0,
        deltaKey: 'legacyDashboard.confirmedCount',
        deltaFallback: '{count} confirmed',
        deltaParams: { count: 0 },
        periodKey: 'legacyDashboard.thisPeriod',
        periodFallback: 'this period',
        icon: 'B',
        tone: 'up',
        reportCode: 'booking-report',
      },
      {
        titleKey: 'legacyDashboard.checkIn',
        titleFallback: 'Check-In',
        value: 0,
        deltaKey: 'legacyDashboard.pendingCount',
        deltaFallback: '{count} pending',
        deltaParams: { count: 0 },
        periodKey: 'legacyDashboard.today',
        periodFallback: 'today',
        icon: 'IN',
        tone: 'up',
        reportCode: 'arrival-report',
      },
      {
        titleKey: 'legacyDashboard.checkOut',
        titleFallback: 'Check-Out',
        value: 0,
        deltaKey: 'legacyDashboard.pendingCount',
        deltaFallback: '{count} pending',
        deltaParams: { count: 0 },
        periodKey: 'legacyDashboard.today',
        periodFallback: 'today',
        icon: 'OUT',
        tone: 'up',
        reportCode: 'departure-report',
      },
      {
        titleKey: 'legacyDashboard.totalRevenue',
        titleFallback: 'Total Revenue',
        value: 0,
        valueKind: 'money',
        deltaKey: 'legacyDashboard.collectedPercent',
        deltaFallback: '{percent}% collected',
        deltaParams: { percent: 0 },
        periodKey: 'legacyDashboard.thisPeriod',
        periodFallback: 'this period',
        icon: '$',
        tone: 'up',
        reportCode: 'invoice-report',
      },
    ];
  }

  private emptyQuickStats(): QuickStat[] {
    return [
      {
        labelKey: 'legacyDashboard.quick.occupancy',
        labelFallback: 'Occupancy',
        value: 0,
        valueKind: 'percent',
        detailKey: 'legacyDashboard.quick.occupancyDetail',
        detailFallback: 'Rooms sold this period',
        tone: 'neutral',
      },
      {
        labelKey: 'legacyDashboard.quick.availableRooms',
        labelFallback: 'Available Rooms',
        value: 0,
        detailKey: 'legacyDashboard.quick.availableRoomsDetail',
        detailFallback: 'Ready to sell today',
        tone: 'neutral',
      },
      {
        labelKey: 'legacyDashboard.quick.balanceDue',
        labelFallback: 'Balance Due',
        value: 0,
        valueKind: 'money',
        detailKey: 'legacyDashboard.quick.balanceDueDetail',
        detailFallback: 'Requires follow-up',
        tone: 'neutral',
      },
      {
        labelKey: 'legacyDashboard.quick.openWork',
        labelFallback: 'Open Work',
        value: 0,
        detailKey: 'legacyDashboard.quick.openWorkDetail',
        detailFallback: 'Check-in, checkout, tasks',
        tone: 'neutral',
      },
    ];
  }

  private loadHotels() {
    this.loading = true;
    this.subscriptions.add(this.hotelsApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = this.preferredHotelId(hotels);
        this.registerShellFilters();
        if (!this.hotelId) {
          this.loading = false;
          this.errorMessage = this.t('legacyDashboard.noActiveHotels', 'No active hotels are available for dashboard reporting.');
          return;
        }

        this.loadDashboard();
      },
      error: () => {
        this.unregisterShellFilters?.();
        this.unregisterShellFilters = null;
        this.loading = false;
        this.errorMessage = this.t('legacyDashboard.hotelListLoadError', 'Unable to load hotel list for dashboard reporting.');
      },
    }));
  }

  private registerShellFilters(): void {
    if (!this.hotels.length) {
      this.unregisterShellFilters?.();
      this.unregisterShellFilters = null;
      return;
    }

    const config = this.dashboardShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private dashboardShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'hotel-dashboard',
      title: this.t('legacyDashboard.title', 'Dashboard'),
      summaryText: this.t('legacyDashboard.drawerSummary', 'Switch the hotel context for this dashboard.'),
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          options: this.hotelOptions(),
          defaultValue: this.hotelId || this.hotels[0]?.id || '',
          width: 'lg',
        },
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id }));
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      hotelId: this.hotelId,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] || this.hotelId || this.hotels[0]?.id || '';
    this.registerShellFilters();
    if (this.hotelId) {
      this.loadDashboard();
    }
  }

  private preferredHotelId(hotels: readonly RateInventoryLookup[]): string {
    const selectedHotelId = this.auth.currentUser()?.selectedHotelId?.trim();
    if (selectedHotelId && hotels.some(hotel => hotel.id === selectedHotelId)) {
      return selectedHotelId;
    }

    return hotels[0]?.id ?? '';
  }

  private safe<T>(request: Observable<T>): Observable<T | null> {
    return request.pipe(catchError(() => of(null)));
  }

  private applyPayload(payload: DashboardPayload) {
    const management = payload.management?.summary;
    const front = payload.frontDesk?.summary;
    const revenue = payload.revenue?.summary;
    const housekeeping = payload.housekeeping;
    const maintenance = payload.maintenance;

    const totalBookings = management?.totalBookings ?? 0;
    const totalRevenue = management?.totalRevenue || revenue?.invoiceRevenue || 0;
    const paidAmount = management?.paidAmount || revenue?.paymentCollection || 0;
    const collectionPercentage = totalRevenue > 0 ? Math.round((paidAmount / totalRevenue) * 100) : 0;
    const balanceDue = front?.balanceDueAmount ?? management?.balanceAmount ?? revenue?.outstandingBalance ?? 0;
    const occupancy = Math.round(management?.occupancyPercentage ?? 0);
    const availableRooms = front?.availableRooms ?? 0;
    const pendingCheckIns = front?.pendingCheckIns ?? 0;
    const pendingCheckouts = front?.pendingCheckouts ?? 0;
    const openOperationalTasks =
      (housekeeping?.pendingTasks ?? 0) +
      (maintenance?.openRequests ?? 0) +
      pendingCheckIns +
      pendingCheckouts +
      (front?.balanceDueBookings ?? 0);

    this.revenueTotal = totalRevenue;
    this.revenueCollected = paidAmount;
    this.outstandingBalance = balanceDue;
    this.occupancyPercentage = occupancy;

    this.quickStats = [
      {
        labelKey: 'legacyDashboard.quick.occupancy',
        labelFallback: 'Occupancy',
        value: occupancy,
        valueKind: 'percent',
        detailKey: 'legacyDashboard.quick.occupancyDetail',
        detailFallback: 'Rooms sold this period',
        tone: occupancy >= 70 ? 'good' : occupancy >= 45 ? 'neutral' : 'warn',
      },
      {
        labelKey: 'legacyDashboard.quick.availableRooms',
        labelFallback: 'Available Rooms',
        value: availableRooms,
        detailKey: 'legacyDashboard.quick.availableRoomsDetail',
        detailFallback: 'Ready to sell today',
        tone: availableRooms > 0 ? 'good' : 'danger',
      },
      {
        labelKey: 'legacyDashboard.quick.balanceDue',
        labelFallback: 'Balance Due',
        value: balanceDue,
        valueKind: 'money',
        detailKey: 'legacyDashboard.quick.balanceDueDetail',
        detailFallback: 'Requires follow-up',
        tone: balanceDue > 0 ? 'warn' : 'good',
      },
      {
        labelKey: 'legacyDashboard.quick.openWork',
        labelFallback: 'Open Work',
        value: openOperationalTasks,
        detailKey: 'legacyDashboard.quick.openWorkDetail',
        detailFallback: 'Check-in, checkout, tasks',
        tone: openOperationalTasks > 6 ? 'danger' : openOperationalTasks > 0 ? 'warn' : 'good',
      },
    ];

    this.summaryCards = [
      {
        titleKey: 'legacyDashboard.newBookings',
        titleFallback: 'New Bookings',
        value: totalBookings,
        deltaKey: 'legacyDashboard.confirmedCount',
        deltaFallback: '{count} confirmed',
        deltaParams: { count: management?.confirmedBookings ?? 0 },
        periodKey: 'legacyDashboard.thisPeriod',
        periodFallback: 'this period',
        icon: 'B',
        tone: 'up',
        reportCode: 'booking-report',
      },
      {
        titleKey: 'legacyDashboard.checkIn',
        titleFallback: 'Check-In',
        value: front?.arrivals ?? management?.checkedInBookings ?? 0,
        deltaKey: 'legacyDashboard.pendingCount',
        deltaFallback: '{count} pending',
        deltaParams: { count: pendingCheckIns },
        periodKey: 'legacyDashboard.today',
        periodFallback: 'today',
        icon: 'IN',
        tone: pendingCheckIns > 0 ? 'down' : 'up',
        reportCode: 'arrival-report',
      },
      {
        titleKey: 'legacyDashboard.checkOut',
        titleFallback: 'Check-Out',
        value: front?.departures ?? management?.checkedOutBookings ?? 0,
        deltaKey: 'legacyDashboard.pendingCount',
        deltaFallback: '{count} pending',
        deltaParams: { count: pendingCheckouts },
        periodKey: 'legacyDashboard.today',
        periodFallback: 'today',
        icon: 'OUT',
        tone: pendingCheckouts > 0 ? 'down' : 'up',
        reportCode: 'departure-report',
      },
      {
        titleKey: 'legacyDashboard.totalRevenue',
        titleFallback: 'Total Revenue',
        value: totalRevenue,
        valueKind: 'money',
        deltaKey: 'legacyDashboard.collectedPercent',
        deltaFallback: '{percent}% collected',
        deltaParams: { percent: collectionPercentage },
        periodKey: 'legacyDashboard.thisPeriod',
        periodFallback: 'this period',
        icon: '$',
        tone: collectionPercentage >= 80 || totalRevenue === 0 ? 'up' : 'down',
        reportCode: 'invoice-report',
      },
    ];

    const occupied = front?.inHouseGuests ?? management?.checkedInBookings ?? 0;
    const reserved = (front?.arrivals ?? 0) + (front?.pendingCheckIns ?? 0);
    const available = front?.availableRooms ?? 0;
    const notReady = (housekeeping?.dirtyRooms ?? 0) + (maintenance?.outOfOrderRooms ?? 0) + (maintenance?.outOfServiceRooms ?? 0);
    this.roomStatusDistribution = roomStatuses(occupied, reserved, available, notReady);

    this.revenueSeries = toRevenueSeries(payload.revenue?.revenueTrend?.length ? payload.revenue.revenueTrend : payload.management?.revenueTrend, this.locale());
    this.reservationBars = toReservationBars(payload.management?.occupancyTrend ?? [], this.locale());
    this.platforms = toPlatforms(payload.management?.bookingSourceBreakdown ?? []);
    this.bookings = toBookings(payload.bookingReport?.rows ?? []);
    this.tasks = toTasks(payload.frontDesk, housekeeping, maintenance, this.businessDate);
    this.activities = toActivities(payload.frontDesk);
  }

  private chartPoints() {
    const series = this.revenueSeries.length ? this.revenueSeries : [{ label: 'Today', value: 0 }];
    const max = Math.max(...series.map(item => item.value), 1);
    const width = 586;
    const startX = 34;
    const topY = 58;
    const bottomY = 190;
    return series.map((item, index) => {
      const x = series.length === 1 ? 320 : startX + (width / (series.length - 1)) * index;
      const y = bottomY - (item.value / max) * (bottomY - topY);
      return { x: Math.round(x), y: Math.round(y), label: item.label, value: item.value };
    });
  }
}

function toRevenueSeries(trend: RevenueTrend[] | undefined, locale: string): RevenueChartPoint[] {
  if (!trend?.length) return [{ label: 'Today', value: 0 }];
  return trend.slice(-12).map(item => ({
    label: item.label || shortDate(item.businessDate, locale),
    value: item.totalRevenue || 0,
  }));
}

function toReservationBars(trend: OccupancyTrend[], locale: string): ReservationBar[] {
  const rows = trend.length ? trend.slice(-7) : [{ label: 'Today', bookedRooms: 0, blockedRooms: 0 } as OccupancyTrend];
  const max = Math.max(...rows.map(row => Math.max(row.bookedRooms || 0, row.blockedRooms || 0)), 1);
  return rows.map(row => ({
    day: row.label || shortDate(row.businessDate, locale),
    booked: row.bookedRooms || 0,
    blocked: row.blockedRooms || 0,
    bookedHeight: scaleHeight(row.bookedRooms || 0, max, 18, 130),
    blockedHeight: scaleHeight(row.blockedRooms || 0, max, 0, 54),
  }));
}

function toPlatforms(items: BookingSourceBreakdown[]): PlatformBreakdown[] {
  const rows = items.filter(item => (item.bookingCount || 0) > 0).slice(0, 6);
  const total = rows.reduce((sum, item) => sum + item.bookingCount, 0);
  if (!rows.length || total <= 0) return [];
  return rows.map((item, index) => ({
    name: displayText(item.bookingSourceName || 'Unknown'),
    count: item.bookingCount,
    share: Math.round((item.bookingCount / total) * 100),
    color: palette[index] ?? '#e8eef3',
  }));
}

function toBookings(rows: ReportRow[]): BookingRow[] {
  return rows.map(row => {
    const checkIn = rowText(row, 'checkInDate');
    const checkout = rowText(row, 'checkoutDate');
    const nights = Number(rowValue(row, 'nights')) || nightsBetween(checkIn, checkout);
    return {
      id: rowText(row, 'bookingNumber') || rowText(row, 'bookingId') || 'Booking',
      guest: rowText(row, 'guestName') || 'Guest',
      roomType: rowText(row, 'roomType') || 'Room',
      roomNumber: rowText(row, 'roomNumber') || '--',
      nights: nights || 0,
      checkIn,
      checkOut: checkout,
      status: displayStatus(rowText(row, 'bookingStatus') || 'Pending'),
    };
  });
}

function toTasks(
  frontDesk: FrontDeskDashboardResponse | null,
  housekeeping: HousekeepingDashboardSummaryResponse | null,
  maintenance: MaintenanceDashboardSummaryResponse | null,
  businessDate: string
): TaskItem[] {
  const tasks: TaskItem[] = [];
  tasks.push(...panelTasks(frontDesk?.dirtyRooms ?? [], 'Clean', 'Housekeeping', 'High', businessDate));
  tasks.push(...panelTasks(frontDesk?.maintenanceAlerts ?? [], 'Resolve', 'Maintenance', 'High', businessDate));
  tasks.push(...panelTasks(frontDesk?.pendingPayments ?? [], 'Collect balance for', 'Front Desk', 'Medium', businessDate));

  if ((housekeeping?.pendingTasks ?? 0) > 0) {
    tasks.push({
      title: `${housekeeping?.pendingTasks ?? 0} housekeeping tasks pending`,
      titleKey: 'legacyDashboard.task.housekeepingPending',
      titleParams: { count: housekeeping?.pendingTasks ?? 0 },
      date: businessDate,
      time: 'Today',
      status: 'Open',
      priority: 'Medium',
      assignee: 'Housekeeping',
    });
  }

  if ((maintenance?.urgentRequests ?? 0) > 0) {
    tasks.push({
      title: `${maintenance?.urgentRequests ?? 0} urgent maintenance requests`,
      titleKey: 'legacyDashboard.task.urgentMaintenance',
      titleParams: { count: maintenance?.urgentRequests ?? 0 },
      date: businessDate,
      time: 'Today',
      status: 'Open',
      priority: 'High',
      assignee: 'Maintenance',
    });
  }

  return tasks.slice(0, 5);
}

function toActivities(frontDesk: FrontDeskDashboardResponse | null): ActivityItem[] {
  const activities: ActivityItem[] = [];
  activities.push(...panelActivities(frontDesk?.arrivals ?? [], 'Arrival Expected', 'Guest arrival is scheduled today.', 'IN'));
  activities.push(...panelActivities(frontDesk?.departures ?? [], 'Departure Expected', 'Guest checkout is scheduled today.', 'OUT'));
  activities.push(...panelActivities(frontDesk?.inHouseGuests ?? [], 'In-house Guest', 'Guest is currently staying.', 'G'));
  return activities.slice(0, 5);
}

function panelTasks(items: DashboardPanelItem[], verb: string, assignee: string, priority: string, businessDate: string): TaskItem[] {
  return items.slice(0, 2).map(item => ({
    title: `${verb} ${displayText(item.primaryText)}${item.secondaryText ? ` - ${displayText(item.secondaryText)}` : ''}`,
    titleKey: taskTitleTranslationKey(verb),
    titleParams: {
      item: `${displayText(item.primaryText)}${item.secondaryText ? ` - ${displayText(item.secondaryText)}` : ''}`,
    },
    date: item.businessDate || businessDate,
    time: 'Today',
    status: item.status || 'Open',
    priority,
    assignee,
  }));
}

function panelActivities(items: DashboardPanelItem[], title: string, fallback: string, icon: string): ActivityItem[] {
  return items.slice(0, 2).map(item => ({
    title,
    titleKey: activityTitleTranslationKey(title),
    description: `${displayText(item.primaryText)}${item.secondaryText ? ` - ${displayText(item.secondaryText)}` : ` - ${fallback}`}`,
    descriptionKey: item.secondaryText ? 'legacyDashboard.activity.itemWithDetail' : activityDescriptionTranslationKey(title),
    descriptionParams: {
      item: displayText(item.primaryText),
      detail: displayText(item.secondaryText || fallback),
    },
    time: item.businessDate || 'Today',
    icon,
  }));
}

function roomStatuses(occupied: number, reserved: number, available: number, notReady: number): RoomStatus[] {
  const rows = [
    { labelKey: 'legacyDashboard.roomStatus.occupied', labelFallback: 'Occupied', value: occupied, color: '#0f5f94' },
    { labelKey: 'legacyDashboard.roomStatus.reserved', labelFallback: 'Reserved', value: reserved, color: '#d9a441' },
    { labelKey: 'legacyDashboard.roomStatus.available', labelFallback: 'Available', value: available, color: '#78a6c7' },
    { labelKey: 'legacyDashboard.roomStatus.notReady', labelFallback: 'Not Ready', value: notReady, color: '#b98422' },
  ];
  const total = rows.reduce((sum, item) => sum + item.value, 0);
  return rows.map(item => ({
    ...item,
    percent: total > 0 ? (item.value / total) * 100 : 0,
  }));
}

function statusTranslationKey(status: string) {
  const compact = status.toLowerCase().replace(/[^a-z0-9]+/g, '');
  const keys: Record<string, string> = {
    checkedin: 'status.booking.checkedIn',
    checkedout: 'status.booking.checkedOut',
    noshow: 'status.booking.noShow',
    cancelled: 'status.booking.cancelled',
    confirmed: 'status.booking.confirmed',
    pending: 'legacyDashboard.status.pending',
  };
  return keys[compact] ?? `legacyDashboard.status.${compact}`;
}

function taskTitleTranslationKey(verb: string) {
  const keys: Record<string, string> = {
    Clean: 'legacyDashboard.task.clean',
    Resolve: 'legacyDashboard.task.resolve',
    'Collect balance for': 'legacyDashboard.task.collectBalance',
  };
  return keys[verb] ?? 'legacyDashboard.task.generic';
}

function activityTitleTranslationKey(title: string) {
  const keys: Record<string, string> = {
    'Arrival Expected': 'legacyDashboard.activity.arrivalExpected',
    'Departure Expected': 'legacyDashboard.activity.departureExpected',
    'In-house Guest': 'legacyDashboard.activity.inHouseGuest',
  };
  return keys[title] ?? 'legacyDashboard.activity.generic';
}

function activityDescriptionTranslationKey(title: string) {
  const keys: Record<string, string> = {
    'Arrival Expected': 'legacyDashboard.activity.arrivalDescription',
    'Departure Expected': 'legacyDashboard.activity.departureDescription',
    'In-house Guest': 'legacyDashboard.activity.inHouseDescription',
  };
  return keys[title] ?? 'legacyDashboard.activity.itemWithDetail';
}

function taskStatusTranslationKey(status: string) {
  const compact = status.toLowerCase().replace(/[^a-z0-9]+/g, '');
  return `legacyDashboard.taskStatus.${compact || 'open'}`;
}

function taskPriorityTranslationKey(priority: string) {
  const compact = priority.toLowerCase().replace(/[^a-z0-9]+/g, '');
  return `legacyDashboard.priority.${compact || 'medium'}`;
}

function taskAssigneeTranslationKey(assignee: string) {
  const compact = assignee.toLowerCase().replace(/[^a-z0-9]+/g, '');
  return `legacyDashboard.assignee.${compact || 'staff'}`;
}

function displayStatus(value: string) {
  const normalized = value.replace(/([a-z])([A-Z])/g, '$1 $2').replace(/[_-]/g, ' ').trim();
  const compact = normalized.toLowerCase().replace(/\s+/g, '');
  if (compact === 'checkedin') return 'Checked-In';
  if (compact === 'checkedout') return 'Checked-Out';
  if (compact === 'noshow') return 'No-Show';
  return normalized || 'Pending';
}

function rowValue(row: ReportRow, key: string) {
  return row[key];
}

function rowText(row: ReportRow, key: string) {
  const value = rowValue(row, key);
  return value === null || value === undefined ? '' : displayText(value);
}

function displayText(value: unknown) {
  return repairMojibakeText(String(value ?? ''));
}

function scaleHeight(value: number, max: number, min: number, maxHeight: number) {
  if (value <= 0) return 0;
  return Math.max(min, Math.round((value / max) * maxHeight));
}

function clampPercent(value: number) {
  return Math.max(0, Math.min(100, Math.round(value)));
}

function nightsBetween(checkIn: string, checkout: string) {
  const start = Date.parse(`${checkIn}T00:00:00`);
  const end = Date.parse(`${checkout}T00:00:00`);
  if (Number.isNaN(start) || Number.isNaN(end) || end <= start) return 0;
  return Math.round((end - start) / 86_400_000);
}

function formatDate(value: string, locale = 'en-IN') {
  if (!value) return '--';
  const date = new Date(`${value.slice(0, 10)}T00:00:00`);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat(locale, { day: '2-digit', month: 'short', year: 'numeric' }).format(date);
}

function shortDate(value: string, locale = 'en-IN') {
  if (!value) return 'Today';
  const date = new Date(`${value.slice(0, 10)}T00:00:00`);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat(locale, { day: '2-digit', month: 'short' }).format(date);
}

function money(value: number, locale = 'en-IN') {
  return new Intl.NumberFormat(locale, { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(value || 0);
}

function number(value: number, locale = 'en-IN') {
  return new Intl.NumberFormat(locale, { maximumFractionDigits: 0 }).format(value || 0);
}

function today() {
  return toIsoDate(new Date());
}

function firstDayOfMonth() {
  const date = new Date();
  return toIsoDate(new Date(date.getFullYear(), date.getMonth(), 1));
}

function toIsoDate(date: Date) {
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60_000);
  return local.toISOString().slice(0, 10);
}
