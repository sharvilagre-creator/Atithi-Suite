import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { HelpCenterPageComponent } from './help-center-page.component';

@Component({
  standalone: true,
  template: '',
})
class TestRouteComponent {}

describe('HelpCenterPageComponent', () => {
  let fixture: ComponentFixture<HelpCenterPageComponent>;
  let component: HelpCenterPageComponent;
  let allowPermission: boolean;

  beforeEach(async () => {
    allowPermission = true;

    await TestBed.configureTestingModule({
      imports: [HelpCenterPageComponent],
      providers: [
        provideRouter([
          { path: 'admin/help', component: TestRouteComponent },
          { path: 'admin/availability-search', component: TestRouteComponent },
          { path: 'admin/front-office/bookings/new', component: TestRouteComponent },
          { path: 'admin/property/rooms/rooms', component: TestRouteComponent },
          { path: 'owner/property/rooms/rooms', component: TestRouteComponent },
        ]),
        {
          provide: AuthService,
          useValue: {
            hasAnyPermission: () => allowPermission,
            hasPermission: () => allowPermission,
          },
        },
      ],
    }).compileComponents();

    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/help');

    fixture = TestBed.createComponent(HelpCenterPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('renders the help center purpose, common roles, and workflow sections', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Help Center');
    expect(text).toContain('AtithiSuite PMS');
    expect(text).toContain('Front Desk Staff');
    expect(text).toContain('Reservation to Checkout');
  });

  it('filters help topics by module text and selects the first matching result', () => {
    component.updateSearch('ARI sync');
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;

    expect(component.selectedTopic()?.title).toBe('Room & Rate Mapping / ARI Sync');
    expect(text).toContain('Room & Rate Mapping / ARI Sync');
    expect(text).toContain('Room & Rate Mapping');
    expect(text).not.toContain('Masters / Setup stores the base hotel configuration');
  });

  it('ranks topic title matches above incidental role mentions while searching', () => {
    component.updateSearch('OTA');
    fixture.detectChanges();

    expect(component.filteredTopics()[0].title).toBe('OTA / Distribution');
    expect(component.selectedTopic()?.title).toBe('OTA / Distribution');
  });

  it('searches detailed screen-level topics from the end-user help file', () => {
    component.updateSearch('Room Setup');
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;

    expect(component.selectedTopic()?.title).toBe('Room Setup');
    expect(text).toContain('Before You Start');
    expect(text).toContain('Room types');
    expect(text).toContain('/admin/property/rooms/rooms');
  });

  it('shows a clear main no-result state when search has no matches', () => {
    component.updateSearch('zzzz no module here');
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;

    expect(component.selectedTopic()).toBeNull();
    expect(component.filteredTopics()).toEqual([]);
    expect(text).toContain('No matching help topic');
    expect(text).toContain('Try another search');
    expect(text).toContain('Clear search');
    expect(component.resultAnnouncement()).toBe('0 help topics found for zzzz no module here.');
  });

  it('shows permission-aware screen links for accessible topics', () => {
    component.selectTopic('availability-search');
    fixture.detectChanges();

    const link = fixture.nativeElement.querySelector('.help-topic-actions a') as HTMLAnchorElement;

    expect(component.availableLinks()).toEqual([{ label: 'Open screen', route: '/admin/availability-search' }]);
    expect(link.textContent).toContain('/admin/availability-search');
    expect(link.getAttribute('href')).toBe('/admin/availability-search');
  });

  it('hides screen links when the current user does not have route permission', () => {
    allowPermission = false;

    component.selectTopic('availability-search');
    fixture.detectChanges();

    expect(component.availableLinks()).toEqual([]);
    expect(fixture.nativeElement.querySelector('.help-topic-actions a')).toBeNull();
  });

  it('shows button and status meanings on the common controls topic', () => {
    component.selectTopic('common-controls');
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Common Buttons');
    expect(text).toContain('Submit / Post');
    expect(text).toContain('Common Status Meanings');
    expect(text).toContain('NeedsReview');
  });

  it('opens role-wise quick starts from the topic navigation', () => {
    const button = Array.from(fixture.nativeElement.querySelectorAll('.help-nav-group button'))
      .find(item => (item as HTMLElement).textContent?.includes('Role-wise Quick Starts')) as HTMLButtonElement;

    button.click();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(component.selectedTopic()?.title).toBe('Role-wise Quick Starts');
    expect(text).toContain('Housekeeping');
    expect(text).toContain('Mark room ready');
  });

  it('marks the selected topic and moves focus to its heading', async () => {
    const button = Array.from(fixture.nativeElement.querySelectorAll('.help-nav-group button'))
      .find(item => (item as HTMLElement).textContent?.includes('Availability & Quote')) as HTMLButtonElement;

    button.click();
    fixture.detectChanges();
    await new Promise(resolve => setTimeout(resolve));
    fixture.detectChanges();

    const activeButton = Array.from(fixture.nativeElement.querySelectorAll('.help-nav-group button'))
      .find(item => (item as HTMLElement).textContent?.includes('Availability & Quote')) as HTMLButtonElement;
    const heading = fixture.nativeElement.querySelector('.help-topic h1') as HTMLHeadingElement;

    expect(activeButton.getAttribute('aria-current')).toBe('page');
    expect(heading.textContent).toContain('Availability & Quote');
    expect(heading.getAttribute('tabindex')).toBe('-1');
    expect(document.activeElement).toBe(heading);
  });
});
