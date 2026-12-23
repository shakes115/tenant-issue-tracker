import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let auth: AuthService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    auth = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  it('stores session signals and sessionStorage on login and clears on logout', () => {
    const expiresAtUtc = new Date(Date.now() + 3600_000).toISOString();

    auth
      .login({
        tenantId: '11111111-1111-1111-1111-111111111111',
        email: 'admin@acme.test',
        password: 'DemoPass123!',
      })
      .subscribe();

    const req = httpMock.expectOne('/api/auth/login');
    expect(req.request.method).toBe('POST');
    req.flush({
      accessToken: 'signed.jwt.token',
      expiresAtUtc,
      userId: '11111111-aaaa-3333-1111-111111111111',
      tenantId: '11111111-1111-1111-1111-111111111111',
      email: 'admin@acme.test',
      role: 'Admin',
    });

    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.token()).toBe('signed.jwt.token');
    expect(auth.role()).toBe('Admin');
    expect(auth.isAdmin()).toBe(true);
    expect(auth.canUpdateIssueStatus()).toBe(true);
    expect(sessionStorage.getItem('tracker_auth_session')).toContain('signed.jwt.token');

    auth.logout();

    expect(auth.isAuthenticated()).toBe(false);
    expect(auth.token()).toBeNull();
    expect(sessionStorage.getItem('tracker_auth_session')).toBeNull();
  });

  it('discards expired sessions from sessionStorage on startup', () => {
    sessionStorage.setItem(
      'tracker_auth_session',
      JSON.stringify({
        token: 'expired.token',
        expiresAtUtc: new Date(Date.now() - 60_000).toISOString(),
        userId: 'u1',
        tenantId: 't1',
        email: 'a@b.test',
        role: 'Reporter',
      })
    );

    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const freshAuth = TestBed.inject(AuthService);

    expect(freshAuth.isAuthenticated()).toBe(false);
    expect(freshAuth.token()).toBeNull();
    expect(sessionStorage.getItem('tracker_auth_session')).toBeNull();
  });
});
