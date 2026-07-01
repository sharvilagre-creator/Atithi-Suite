import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { CommunicationShellComponent } from './communication-shell.component';

@Component({
  standalone: true,
  template: '',
})
class BlankRouteComponent {}

describe('CommunicationShellComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CommunicationShellComponent],
      providers: [
        provideRouter([
          { path: 'admin/property/communication/dashboard', component: BlankRouteComponent },
          { path: 'admin/property/communication/inbox', component: BlankRouteComponent },
          { path: 'admin/property/communication/templates', component: BlankRouteComponent },
          { path: 'admin/property/communication/reminders', component: BlankRouteComponent },
          { path: 'admin/property/communication/in-app-notifications', component: BlankRouteComponent },
          { path: 'admin/property/communication/queue', component: BlankRouteComponent },
          { path: 'admin/property/communication/logs', component: BlankRouteComponent },
          { path: 'admin/property/communication/manual-send', component: BlankRouteComponent },
          { path: 'admin/property/communication/provider-settings', component: BlankRouteComponent },
          { path: 'admin/property/communication/push-devices', component: BlankRouteComponent },
          { path: 'admin/property/communication/rules', component: BlankRouteComponent },
        ]),
      ],
    }).compileComponents();
  });

  it('projects communication navigation into the shared shell tab strip', async () => {
    const router = TestBed.inject(Router);
    const shellTabStrip = TestBed.inject(ShellTabStripService);

    await router.navigateByUrl('/admin/property/communication/inbox');

    const fixture = TestBed.createComponent(CommunicationShellComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.communication-tabs')).toBeNull();
    expect(shellTabStrip.tabs().map(tab => tab.label)).toEqual([
      'Dashboard',
      'Inbox',
      'Templates',
      'Reminders',
      'In-app Notifications',
      'Queue',
      'Logs',
      'Manual Send',
      'Provider Settings',
      'Push Devices',
      'Rules',
    ]);
    expect(shellTabStrip.tabs().find(tab => tab.label === 'Inbox')?.active).toBe(true);
  });
});
