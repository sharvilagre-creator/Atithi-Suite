import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { permissionGuard } from './permission.guard';

describe('permissionGuard', () => {
  it('allows routes when the user has any required permission', () => {
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: { hasAnyPermission: () => true, defaultAuthenticatedUrl: () => '/admin/dashboard' } },
        { provide: Router, useValue: { createUrlTree: vi.fn() } },
      ],
    });

    const result = TestBed.runInInjectionContext(() => permissionGuard(['user.view'])(null!, null!));

    expect(result).toBe(true);
  });

  it('redirects to the authenticated default route when permission is missing', () => {
    const createUrlTree = vi.fn(() => 'tree');
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: { hasAnyPermission: () => false, defaultAuthenticatedUrl: () => '/admin/dashboard' } },
        { provide: Router, useValue: { createUrlTree } },
      ],
    });

    const result = TestBed.runInInjectionContext(() => permissionGuard('payment.refund')(null!, null!));

    expect(result).toBe('tree');
    expect(createUrlTree).toHaveBeenCalledWith(['/admin/dashboard']);
  });
});
