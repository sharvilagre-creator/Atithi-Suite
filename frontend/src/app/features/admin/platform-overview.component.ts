import { Component } from '@angular/core';
import { LegacyDashboardComponent } from '../../shared/components/legacy-dashboard/legacy-dashboard.component';

@Component({
  selector: 'app-platform-overview',
  standalone: true,
  imports: [LegacyDashboardComponent],
  styles: [':host { display: contents; }'],
  template: `<app-legacy-dashboard />`,
})
export class PlatformOverviewComponent {}
