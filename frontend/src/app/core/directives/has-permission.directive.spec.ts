import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AuthService } from '../auth/auth.service';
import { HasPermissionDirective } from './has-permission.directive';

@Component({
  standalone: true,
  imports: [HasPermissionDirective],
  template: `<button *appHasPermission="'payment.refund'">Refund</button>`,
})
class HostComponent {}

describe('HasPermissionDirective', () => {
  let fixture: ComponentFixture<HostComponent>;
  let auth: { hasAnyPermission: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    auth = { hasAnyPermission: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [{ provide: AuthService, useValue: auth }],
    }).compileComponents();
  });

  it('renders content when permission is granted', () => {
    auth.hasAnyPermission.mockReturnValue(true);
    fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Refund');
  });

  it('hides content when permission is missing', () => {
    auth.hasAnyPermission.mockReturnValue(false);
    fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Refund');
  });
});
