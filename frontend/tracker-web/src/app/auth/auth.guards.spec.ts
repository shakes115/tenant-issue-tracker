import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { adminGuard, authGuard } from './auth.guards';
import { UserRole } from './auth.service';

describe('auth guards', () => {
  const dummyRoute = {} as ActivatedRouteSnapshot;
  const dummyState = {} as RouterStateSnapshot;

  function configureWithRole(role: UserRole | null): Router {
    sessionStorage.clear();
    if (role) {
      sessionStorage.setItem(
        'tracker_auth_session',
        JSON.stringify({
          token: 'test-token',
          expiresAtUtc: new Date(Date.now() + 3600_000).toISOString(),
          userId: 'u1',
          tenantId: 't1',
          email: `${role.toLowerCase()}@acme.test`,
          role,
        })
      );
    }

    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient()],
    });
    return TestBed.inject(Router);
  }

  afterEach(() => sessionStorage.clear());

  it('authGuard redirects unauthenticated users to /login', () => {
    const router = configureWithRole(null);
    const result = TestBed.runInInjectionContext(() => authGuard(dummyRoute, dummyState));
    expect(result).toBeInstanceOf(UrlTree);
    expect(router.serializeUrl(result as UrlTree)).toBe('/login');
  });

  it('authGuard allows authenticated users', () => {
    configureWithRole('Reporter');
    const result = TestBed.runInInjectionContext(() => authGuard(dummyRoute, dummyState));
    expect(result).toBe(true);
  });

  it('adminGuard allows Admin users', () => {
    configureWithRole('Admin');
    const result = TestBed.runInInjectionContext(() => adminGuard(dummyRoute, dummyState));
    expect(result).toBe(true);
  });

  it('adminGuard redirects non-Admin authenticated users to /issues', () => {
    const router = configureWithRole('Maintainer');
    const result = TestBed.runInInjectionContext(() => adminGuard(dummyRoute, dummyState));
    expect(result).toBeInstanceOf(UrlTree);
    expect(router.serializeUrl(result as UrlTree)).toBe('/issues');
  });

  it('adminGuard redirects unauthenticated users to /login', () => {
    const router = configureWithRole(null);
    const result = TestBed.runInInjectionContext(() => adminGuard(dummyRoute, dummyState));
    expect(result).toBeInstanceOf(UrlTree);
    expect(router.serializeUrl(result as UrlTree)).toBe('/login');
  });
});
