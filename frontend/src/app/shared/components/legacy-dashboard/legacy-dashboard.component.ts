import { Component } from '@angular/core';

interface LegacyDashboardTile {
  title: string;
  panelClass: string;
  iconClass: string;
}

@Component({
  selector: 'app-legacy-dashboard',
  standalone: true,
  styles: [':host { display: contents; }'],
  template: `
    <section class="mainTable-right legacy-dashboard-content" style="padding:5px; padding-bottom:60px;">
      @for (tile of tiles; track tile.title) {
        <section class="dashCol-small">
          <section class="dashBox">
            <section class="dashInner-box" [class]="tile.panelClass">
              <b [class]="tile.iconClass"></b>
              <p>{{ tile.title }}</p>
              <span class="dashReadmore"></span>
            </section>
          </section>
        </section>
      }
    </section>
  `,
})
export class LegacyDashboardComponent {
  readonly tiles: LegacyDashboardTile[] = [
    { title: 'Customer', panelClass: 'dashClient', iconClass: 'dashClient-icon' },
    { title: 'Booking', panelClass: 'dashAccount', iconClass: 'dashAccount-icon' },
    { title: 'Reports', panelClass: 'dashMeal-plans', iconClass: 'dashMeal-icon' },
    { title: 'Master', panelClass: 'dashReports', iconClass: 'dashReports-icon' },
    { title: 'Vendors', panelClass: 'dashPayroll', iconClass: 'dashpayroll-icon' },
    { title: 'Help', panelClass: 'dashHelp', iconClass: 'dashHelp-icon' },
  ];
}
