import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideRouter } from '@angular/router';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { SourceChannelsShellComponent } from './source-channels-shell.component';
import { SourceChannelUnsavedChangesService } from './source-channel-unsaved-changes.service';

@Component({
  standalone: true,
  template: '',
})
class BlankRouteComponent {}

describe('SourceChannelsShellComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SourceChannelsShellComponent],
      providers: [
        provideRouter([
          { path: 'admin/property/source-channels/booking-sources', component: BlankRouteComponent },
          { path: 'admin/property/source-channels/travel-agents-ota', component: BlankRouteComponent },
        ]),
      ],
    }).compileComponents();
  });

  it('renders the required tab sequence', () => {
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    const fixture = TestBed.createComponent(SourceChannelsShellComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.room-setup-tabs')).toBeNull();

    const labels = shellTabStrip.tabs().map(item => item.label);

    expect(labels).toEqual([
      '1. Booking Source Master',
      '2. Travel Agent / OTA Master',
    ]);
  });

  it('uses the active Source & Channels menu item as the page title', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(SourceChannelsShellComponent);

    await fixture.ngZone?.run(() => router.navigateByUrl('/admin/property/source-channels/booking-sources'));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.room-setup-title-row h3').textContent.trim()).toBe('Booking Sources');
  });

  it('warns before tab navigation when a child form has unsaved changes', () => {
    const fixture = TestBed.createComponent(SourceChannelsShellComponent);
    const unsaved = TestBed.inject(SourceChannelUnsavedChangesService);
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const event = new MouseEvent('click', { cancelable: true });
    const preventDefault = vi.spyOn(event, 'preventDefault');
    const stopPropagation = vi.spyOn(event, 'stopPropagation');

    unsaved.setDirty(true);
    fixture.componentInstance.confirmTabNavigation(event);

    expect(confirmSpy).toHaveBeenCalledWith('Discard unsaved source/channel changes?');
    expect(preventDefault).toHaveBeenCalled();
    expect(stopPropagation).toHaveBeenCalled();
  });
});
