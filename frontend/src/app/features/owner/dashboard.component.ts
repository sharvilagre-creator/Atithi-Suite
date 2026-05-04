import { Component } from '@angular/core';
import { LegacyDashboardComponent } from '../../shared/components/legacy-dashboard/legacy-dashboard.component';

@Component({
  selector: 'app-owner-dashboard',
  standalone: true,
  imports: [LegacyDashboardComponent],
  styles: [':host { display: contents; }'],
  template: `<app-legacy-dashboard />`,
})
export class OwnerDashboardComponent {}
