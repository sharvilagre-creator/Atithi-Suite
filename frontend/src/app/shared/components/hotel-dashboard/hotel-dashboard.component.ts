import { Component } from '@angular/core';

interface SummaryCard {
  title: string;
  value: string;
  delta: string;
  period: string;
  icon: string;
  tone: 'up' | 'down';
}

interface BookingRow {
  id: string;
  guest: string;
  roomType: string;
  roomNumber: string;
  duration: string;
  checkIn: string;
  checkOut: string;
  status: 'Checked-In' | 'Pending' | 'Checked-Out' | 'Cancelled' | 'Confirmed';
}

interface TaskItem {
  title: string;
  date: string;
  time: string;
  status: string;
  priority: string;
  assignee: string;
}

@Component({
  selector: 'app-hotel-dashboard',
  standalone: true,
  styles: [
    `
      :host {
        display: contents;
      }

      .hotel-dashboard {
        --dash-bg: #f4f6f8;
        --dash-card: #fff;
        --dash-text: var(--atithi-navy, #062c55);
        --dash-muted: #6f7c8b;
        --dash-line: #dde5ec;
        --dash-accent: var(--atithi-gold, #d9a441);
        --dash-accent-dark: var(--atithi-gold-dark, #b98422);
        --dash-info: #0f5f94;
        --dash-soft-blue: #e9f2f8;
        --dash-soft-gold: #fff3d6;
        --dash-soft-green: #e8f5ef;
        color: var(--dash-text);
        background: var(--dash-bg);
        font-family: Inter, Raleway, Arial, sans-serif;
        width: 100%;
      }

      .dashboard-shell {
        display: grid;
        grid-template-columns: minmax(0, 1fr) minmax(290px, 320px);
        gap: 18px;
        width: 100%;
      }

      .dashboard-topbar {
        display: grid;
        grid-template-columns: minmax(180px, 1fr) minmax(280px, 34%) auto auto auto;
        gap: 12px;
        align-items: center;
        margin-bottom: 18px;
      }

      .dashboard-title {
        margin: 0;
        font-size: 28px;
        font-weight: 800;
        letter-spacing: 0;
      }

      .dashboard-search,
      .booking-search,
      .dashboard-select {
        width: 100%;
        height: 38px;
        border: 1px solid var(--dash-line);
        border-radius: 8px;
        background: #fff;
        color: var(--dash-text);
        font-size: 13px;
        outline: 0;
      }

      .dashboard-search,
      .booking-search {
        padding: 0 14px;
      }

      .dashboard-select {
        padding: 0 10px;
      }

      .profile-chip {
        display: grid;
        grid-template-columns: 36px max-content;
        gap: 10px;
        align-items: center;
        min-width: 165px;
        padding: 2px 8px;
        border-radius: 8px;
        background: #fff;
        border: 1px solid var(--dash-line);
      }

      .avatar {
        display: grid;
        place-items: center;
        width: 36px;
        height: 36px;
        border-radius: 50%;
        background: var(--dash-accent);
        color: var(--dash-text);
        font-weight: 800;
      }

      .profile-name {
        display: block;
        color: var(--dash-text);
        font-size: 12px;
        font-weight: 800;
      }

      .profile-role {
        display: block;
        color: var(--dash-muted);
        font-size: 11px;
      }

      .icon-button {
        display: grid;
        place-items: center;
        width: 38px;
        height: 38px;
        border: 0;
        border-radius: 8px;
        background: #fff;
        color: var(--dash-text);
        cursor: pointer;
        font-size: 17px;
        border: 1px solid var(--dash-line);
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
        box-shadow: 0 10px 24px rgba(6, 44, 85, 0.05);
      }

      .metric-card {
        min-height: 116px;
        padding: 18px;
      }

      .metric-card.featured {
        background: linear-gradient(180deg, #fff8e8 0%, var(--dash-soft-gold) 100%);
        border-color: rgba(217, 164, 65, 0.45);
      }

      .metric-head {
        display: flex;
        justify-content: space-between;
        gap: 12px;
        color: var(--dash-muted);
        font-size: 12px;
      }

      .metric-icon {
        display: grid;
        place-items: center;
        width: 32px;
        height: 32px;
        border-radius: 7px;
        background: var(--dash-soft-blue);
        color: var(--dash-info);
        font-size: 16px;
      }

      .metric-value {
        margin: 0 0 14px;
        color: var(--dash-text);
        font-size: 27px;
        font-weight: 900;
      }

      .metric-delta {
        display: inline-flex;
        align-items: center;
        gap: 4px;
        padding: 3px 8px;
        border-radius: 999px;
        background: var(--dash-accent);
        color: #062c55;
        font-size: 11px;
        font-weight: 800;
      }

      .metric-delta.down {
        background: #ffd8da;
        color: #a73737;
      }

      .metric-period {
        margin-left: 6px;
        color: var(--dash-muted);
        font-size: 11px;
      }

      .dashboard-grid {
        display: grid;
        grid-template-columns: minmax(270px, 0.52fr) minmax(0, 1fr);
        gap: 18px;
        width: 100%;
      }

      .dashboard-card {
        padding: 18px;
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
        font-weight: 800;
      }

      .muted-button {
        border: 0;
        border-radius: 7px;
        background: var(--dash-accent);
        color: var(--dash-text);
        cursor: pointer;
        font-size: 12px;
        font-weight: 800;
        height: 34px;
        padding: 0 12px;
      }

      .availability-bar {
        display: flex;
        height: 62px;
        overflow: hidden;
        border-radius: 8px;
        background: #edf2f6;
      }

      .availability-bar span {
        display: block;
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
        grid-template-columns: 5px minmax(0, 1fr);
        gap: 10px;
        align-items: start;
      }

      .availability-mark {
        width: 5px;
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
        font-size: 27px;
        font-weight: 900;
      }

      .chart-frame {
        width: 100%;
      }

      .revenue-chart {
        width: 100%;
        height: 238px;
      }

      .reservation-chart {
        display: flex;
        align-items: end;
        gap: 18px;
        height: 180px;
        padding-top: 10px;
        border-bottom: 1px solid var(--dash-line);
      }

      .reservation-bar {
        display: grid;
        align-items: end;
        width: 34px;
        height: 150px;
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
        gap: 18px;
        margin-top: 8px;
        color: var(--dash-muted);
        font-size: 11px;
      }

      .platform-layout {
        display: grid;
        grid-template-columns: 190px 1fr;
        gap: 22px;
        align-items: center;
      }

      .donut {
        position: relative;
        width: 180px;
        aspect-ratio: 1;
        border-radius: 50%;
        background: conic-gradient(#0f5f94 0 61%, #5f91b5 61% 73%, #d9a441 73% 84%, #f0cf80 84% 93%, #ffe7ae 93% 98%, #e8eef3 98% 100%);
      }

      .donut::after {
        content: "";
        position: absolute;
        inset: 45px;
        border-radius: 50%;
        background: #fff;
      }

      .platform-list {
        display: grid;
        gap: 10px;
        color: var(--dash-muted);
        font-size: 12px;
      }

      .platform-row {
        display: grid;
        grid-template-columns: 10px 42px minmax(0, 1fr);
        gap: 8px;
        align-items: center;
      }

      .platform-dot {
        width: 8px;
        height: 8px;
        border-radius: 50%;
      }

      .booking-toolbar {
        display: grid;
        grid-template-columns: minmax(0, 1fr) 140px;
        gap: 12px;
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
        padding: 14px 12px;
        text-align: left;
        border-bottom: 1px solid var(--dash-line);
      }

      .booking-table th {
        background: var(--dash-soft-blue);
        color: var(--dash-muted);
        font-size: 11px;
        font-weight: 800;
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
        font-weight: 800;
      }

      .pill {
        display: inline-flex;
        align-items: center;
        border-radius: 999px;
        padding: 4px 9px;
        font-size: 11px;
        font-weight: 800;
        white-space: nowrap;
      }

      .room-pill,
      .status-checked-in,
      .status-confirmed {
        background: var(--dash-soft-gold);
        color: var(--dash-text);
      }

      .status-pending {
        background: #fff1b8;
        color: #7b5a00;
      }

      .status-checked-out {
        background: #e6f4ff;
        color: #1b638f;
      }

      .status-cancelled {
        background: #ffd8da;
        color: #a73737;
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
        border-radius: 999px;
        background: #edf2f6;
        overflow: hidden;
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
        background: var(--dash-soft-blue);
      }

      .task:nth-child(2) {
        background: var(--dash-soft-gold);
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
        font-size: 12px;
        font-weight: 800;
      }

      .activity {
        display: grid;
        grid-template-columns: 30px minmax(0, 1fr);
        gap: 10px;
      }

      .activity-icon {
        display: grid;
        place-items: center;
        width: 28px;
        height: 28px;
        border-radius: 50%;
        background: var(--dash-soft-gold);
        color: var(--dash-text);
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

      @media (max-width: 1080px) {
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

      @media (max-width: 760px) {
        .dashboard-topbar,
        .summary-grid,
        .dashboard-side,
        .booking-toolbar,
        .platform-layout {
          grid-template-columns: 1fr;
        }

        .dashboard-title {
          font-size: 24px;
        }

        .reservation-chart,
        .reservation-labels {
          gap: 9px;
        }

        .reservation-bar {
          width: 28px;
        }
      }
    `,
  ],
  template: `
    <section class="mainTable-right hotel-dashboard">
      <section class="dashboard-topbar">
        <h1 class="dashboard-title">Dashboard</h1>
        <input class="dashboard-search" type="search" placeholder="Search room, guest, booking" />
        <section class="profile-chip" aria-label="Logged in user">
          <span class="avatar">JD</span>
          <span>
            <span class="profile-name">Jaylon Dorwart</span>
            <span class="profile-role">Admin</span>
          </span>
        </section>
        <button type="button" class="icon-button" aria-label="Settings">S</button>
        <button type="button" class="icon-button" aria-label="Notifications">N</button>
      </section>

      <section class="dashboard-shell">
        <section class="dashboard-main">
          <section class="summary-grid">
            @for (card of summaryCards; track card.title; let first = $first) {
              <article class="metric-card" [class.featured]="first">
                <section class="metric-head">
                  <span>{{ card.title }}</span>
                  <span class="metric-icon">{{ card.icon }}</span>
                </section>
                <p class="metric-value">{{ card.value }}</p>
                <span class="metric-delta" [class.down]="card.tone === 'down'">{{ card.delta }}</span>
                <span class="metric-period">{{ card.period }}</span>
              </article>
            }
          </section>

          <section class="dashboard-grid">
            <article class="dashboard-card">
              <section class="card-title-row">
                <h2 class="card-title">Room Availability</h2>
                <span>...</span>
              </section>
              <section class="availability-bar" aria-label="Room status distribution">
                @for (status of roomAvailability; track status.label) {
                  <span [style.width.%]="status.percent" [style.background]="status.color"></span>
                }
              </section>
              <section class="availability-stats">
                @for (status of roomAvailability; track status.label) {
                  <section class="availability-stat">
                    <span class="availability-mark" [style.background]="status.color"></span>
                    <span>
                      <span class="stat-label">{{ status.label }}</span>
                      <span class="stat-value">{{ status.value }}</span>
                    </span>
                  </section>
                }
              </section>
            </article>

            <article class="dashboard-card">
              <section class="card-title-row">
                <h2 class="card-title">Revenue</h2>
                <select class="dashboard-select" value="Last 6 Months">
                  <option>Last 7 Days</option>
                  <option>Last 30 Days</option>
                  <option>Last 6 Months</option>
                  <option>Custom Range</option>
                </select>
              </section>
              <section class="chart-frame">
                <svg class="revenue-chart" viewBox="0 0 640 238" role="img" aria-label="Revenue trend line chart">
                  <defs>
                    <linearGradient id="revenueFill" x1="0" x2="0" y1="0" y2="1">
                      <stop offset="0%" stop-color="#d9a441" stop-opacity="0.35" />
                      <stop offset="100%" stop-color="#0f5f94" stop-opacity="0.08" />
                    </linearGradient>
                  </defs>
                  <path d="M24 190 H620 M24 146 H620 M24 102 H620 M24 58 H620" stroke="#dde5ec" />
                  <path d="M34 139 C92 95 132 123 173 150 C222 182 259 116 311 84 C364 52 398 137 455 128 C510 119 505 40 561 59 C598 71 606 122 620 106 L620 198 L34 198 Z" fill="url(#revenueFill)" />
                  <path d="M34 139 C92 95 132 123 173 150 C222 182 259 116 311 84 C364 52 398 137 455 128 C510 119 505 40 561 59 C598 71 606 122 620 106" fill="none" stroke="#d9a441" stroke-width="3" />
                  <path d="M330 32 V198" stroke="#d9a441" stroke-dasharray="4 4" />
                  <circle cx="330" cy="84" r="7" fill="#fff" stroke="#d9a441" stroke-width="3" />
                  <rect x="300" y="20" width="78" height="42" rx="7" fill="#fff3d6" />
                  <text x="310" y="36" fill="#062c55" font-size="10" font-weight="700">Total Revenue</text>
                  <text x="310" y="51" fill="#062c55" font-size="12" font-weight="900">$315,060</text>
                  <text x="30" y="201" fill="#6f7c8b" font-size="11">Dec 2027</text>
                  <text x="170" y="201" fill="#6f7c8b" font-size="11">Jan 2028</text>
                  <text x="310" y="201" fill="#6f7c8b" font-size="11">Feb 2028</text>
                  <text x="450" y="201" fill="#6f7c8b" font-size="11">Mar 2028</text>
                  <text x="560" y="201" fill="#6f7c8b" font-size="11">May 2028</text>
                </svg>
              </section>
            </article>

            <article class="dashboard-card">
              <section class="card-title-row">
                <h2 class="card-title">Reservations</h2>
                <button type="button" class="muted-button">Last 7 Days</button>
              </section>
              <section class="reservation-chart" aria-label="Booked and cancelled reservations">
                @for (bar of reservationBars; track bar.day) {
                  <section class="reservation-bar">
                    <span [style.height.px]="bar.cancelled"></span>
                    <span [style.height.px]="bar.booked"></span>
                  </section>
                }
              </section>
              <section class="reservation-labels">
                @for (bar of reservationBars; track bar.day) {
                  <span>{{ bar.day }}</span>
                }
              </section>
            </article>

            <article class="dashboard-card">
              <section class="card-title-row">
                <h2 class="card-title">Booking by Platform</h2>
                <span>...</span>
              </section>
              <section class="platform-layout">
                <section class="donut" aria-label="Booking by platform donut chart"></section>
                <section class="platform-list">
                  @for (platform of platforms; track platform.name) {
                    <section class="platform-row">
                      <span class="platform-dot" [style.background]="platform.color"></span>
                      <strong>{{ platform.share }}%</strong>
                      <span>{{ platform.name }}</span>
                    </section>
                  }
                </section>
              </section>
            </article>

            <article class="dashboard-card wide-card">
              <section class="card-title-row">
                <h2 class="card-title">Booking List</h2>
                <section class="booking-toolbar">
                  <input
                    class="booking-search"
                    type="search"
                    placeholder="Search guest, status, booking"
                  />
                  <select class="dashboard-select" value="All Status">
                    <option>All Status</option>
                    @for (status of bookingStatuses; track status) {
                      <option>{{ status }}</option>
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
                            {{ column.label }} <span>^</span>
                          </button>
                        </th>
                      }
                    </tr>
                  </thead>
                  <tbody>
                    @for (row of bookings; track row.id) {
                      <tr>
                        <td>{{ row.id }}</td>
                        <td>{{ row.guest }}</td>
                        <td><span class="pill room-pill">{{ row.roomType }}</span></td>
                        <td>{{ row.roomNumber }}</td>
                        <td>{{ row.duration }}</td>
                        <td>{{ row.checkIn }} - {{ row.checkOut }}</td>
                        <td><span class="pill {{ statusClass(row.status) }}">{{ row.status }}</span></td>
                      </tr>
                    } @empty {
                      <tr>
                        <td class="empty-row" colspan="7">No bookings match the selected search or status.</td>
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
              <h2 class="card-title">Overall Rating</h2>
              <span>...</span>
            </section>
            <section class="rating-head">
              <span class="rating-score">4.6</span>
              <span>
                <span class="rating-label">Impressive</span>
                <span class="rating-count">from 254 reviews</span>
              </span>
            </section>
            @for (rating of ratings; track rating.label) {
              <section class="rating-row">
                <span>{{ rating.label }}</span>
                <span class="rating-line"><span [style.width.%]="rating.value * 20"></span></span>
                <strong>{{ rating.value }}</strong>
              </section>
            }
          </article>

          <article class="dashboard-card">
            <section class="card-title-row">
              <h2 class="card-title">Tasks</h2>
              <button type="button" class="muted-button" aria-label="Add new task">+</button>
            </section>
            <section class="task-list">
              @for (task of tasks; track task.title) {
                <section class="task">
                  <span class="task-check" aria-hidden="true"></span>
                  <span>
                    <span class="task-date">{{ task.date }} - {{ task.time }}</span>
                    <p class="task-title">{{ task.title }}</p>
                    <span class="task-meta">{{ task.status }} - {{ task.priority }} - {{ task.assignee }}</span>
                  </span>
                </section>
              }
            </section>
          </article>

          <article class="dashboard-card">
            <section class="card-title-row">
              <h2 class="card-title">Recent Activities</h2>
              <span>...</span>
            </section>
            <section class="activity-list">
              @for (activity of activities; track activity.title) {
                <section class="activity">
                  <span class="activity-icon">{{ activity.icon }}</span>
                  <span>
                    <span class="activity-time">{{ activity.time }}</span>
                    <p class="activity-title">{{ activity.title }}</p>
                    <span class="activity-desc">{{ activity.description }}</span>
                  </span>
                </section>
              }
            </section>
          </article>
        </aside>
      </section>
    </section>
  `,
})
export class HotelDashboardComponent {
  readonly summaryCards: SummaryCard[] = [
    { title: 'New Bookings', value: '840', delta: '+8.70%', period: 'from last week', icon: 'B', tone: 'up' },
    { title: 'Check-In', value: '231', delta: '+3.56%', period: 'from last week', icon: 'IN', tone: 'up' },
    { title: 'Check-Out', value: '124', delta: '-1.06%', period: 'from last week', icon: 'OUT', tone: 'down' },
    { title: 'Total Revenue', value: '$123,980', delta: '+5.70%', period: 'from last week', icon: '$', tone: 'up' },
  ];

  readonly roomAvailability = [
    { label: 'Occupied', value: 286, percent: 68, color: '#0f5f94' },
    { label: 'Reserved', value: 87, percent: 20, color: '#d9a441' },
    { label: 'Available', value: 32, percent: 8, color: '#78a6c7' },
    { label: 'Not Ready', value: 13, percent: 4, color: '#b98422' },
  ];

  readonly reservationBars = [
    { day: '12 Jun', booked: 78, cancelled: 22 },
    { day: '13 Jun', booked: 86, cancelled: 18 },
    { day: '14 Jun', booked: 78, cancelled: 30 },
    { day: '15 Jun', booked: 88, cancelled: 20 },
    { day: '16 Jun', booked: 96, cancelled: 25 },
    { day: '17 Jun', booked: 82, cancelled: 19 },
    { day: '18 Jun', booked: 66, cancelled: 48 },
  ];

  readonly platforms = [
    { name: 'Direct Booking', share: 61, color: '#0f5f94' },
    { name: 'Booking.com', share: 12, color: '#5f91b5' },
    { name: 'Agoda', share: 11, color: '#d9a441' },
    { name: 'Airbnb', share: 9, color: '#f0cf80' },
    { name: 'Hotels.com', share: 5, color: '#ffe7ae' },
    { name: 'Others', share: 2, color: '#e8eef3' },
  ];

  readonly ratings = [
    { label: 'Facilities', value: 4.4 },
    { label: 'Cleanliness', value: 4.7 },
    { label: 'Services', value: 4.6 },
    { label: 'Comfort', value: 4.8 },
    { label: 'Location', value: 4.5 },
  ];

  readonly bookingStatuses: BookingRow['status'][] = ['Checked-In', 'Pending', 'Checked-Out', 'Cancelled', 'Confirmed'];

  readonly bookingColumns: { key: keyof BookingRow; label: string }[] = [
    { key: 'id', label: 'Booking ID' },
    { key: 'guest', label: 'Guest Name' },
    { key: 'roomType', label: 'Room Type' },
    { key: 'roomNumber', label: 'Room Number' },
    { key: 'duration', label: 'Duration' },
    { key: 'checkIn', label: 'Check-In & Check-Out' },
    { key: 'status', label: 'Status' },
  ];

  readonly bookings: BookingRow[] = [
    { id: 'LG-B00108', guest: 'Angus Copper', roomType: 'Deluxe', roomNumber: 'Room 101', duration: '3 nights', checkIn: 'June 19, 2028', checkOut: 'June 22, 2028', status: 'Checked-In' },
    { id: 'LG-B00109', guest: 'Catherine Loop', roomType: 'Standard', roomNumber: 'Room 202', duration: '2 nights', checkIn: 'June 19, 2028', checkOut: 'June 21, 2028', status: 'Checked-In' },
    { id: 'LG-B00110', guest: 'Frederick Lane', roomType: 'Suite', roomNumber: 'Room 209', duration: '5 nights', checkIn: 'June 20, 2028', checkOut: 'June 25, 2028', status: 'Pending' },
    { id: 'LG-B00111', guest: 'Maribel Strong', roomType: 'Family', roomNumber: 'Room 304', duration: '1 night', checkIn: 'June 20, 2028', checkOut: 'June 21, 2028', status: 'Confirmed' },
    { id: 'LG-B00112', guest: 'Noah Patel', roomType: 'Executive', roomNumber: 'Room 406', duration: '4 nights', checkIn: 'June 18, 2028', checkOut: 'June 22, 2028', status: 'Checked-Out' },
  ];

  readonly tasks: TaskItem[] = [
    { title: 'Set Up Conference Room B for 10 AM Meeting', date: 'June 19, 2028', time: '08:00', status: 'In Progress', priority: 'High', assignee: 'Meera S.' },
    { title: 'Restock Housekeeping Supplies on 3rd Floor', date: 'June 19, 2028', time: '12:30', status: 'Pending', priority: 'Medium', assignee: 'Rohan K.' },
    { title: 'Inspect and Clean the Pool Area', date: 'June 20, 2028', time: '09:00', status: 'Open', priority: 'Medium', assignee: 'Anita P.' },
    { title: 'Check-In Assistance During Peak Hours', date: 'June 20, 2028', time: '16:00', status: 'Scheduled', priority: 'High', assignee: 'Front Desk' },
  ];

  readonly activities = [
    { title: 'Conference Room Setup', description: 'Events team set up Conference Room B for 10 AM meeting.', time: '12:00 PM', icon: 'C' },
    { title: 'Guest Check-Out', description: 'Sarah Johnson completed check-out and settled room charges.', time: '11:30 AM', icon: 'O' },
    { title: 'Room Cleaning Completed', description: 'Maria Gonzalez cleaned and prepared Room 204 for new guests.', time: '11:00 AM', icon: 'R' },
    { title: 'Payment Received', description: 'Advance deposit captured for booking LG-B00111.', time: '10:20 AM', icon: '$' },
  ];

  statusClass(status: BookingRow['status']) {
    return `status-${status.toLowerCase().replaceAll(' ', '-')}`;
  }
}
