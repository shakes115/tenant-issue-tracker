import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { UserRole } from './auth/auth.service';

describe('App', () => {
  function setupWithRole(role: UserRole | null) {
    sessionStorage.clear();
    if (role) {
      sessionStorage.setItem(
        'tracker_auth_session',
        JSON.stringify({
          token: 'test-jwt',
          expiresAtUtc: new Date(Date.now() + 3600_000).toISOString(),
          userId: '11111111-aaaa-1111-1111-111111111111',
          tenantId: '11111111-1111-1111-1111-111111111111',
          email: `${role.toLowerCase()}@acme.test`,
          role,
        })
      );
    }

    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient()],
    });

    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    return fixture;
  }

  afterEach(() => sessionStorage.clear());

  it('hides the top bar when signed out', () => {
    const fixture = setupWithRole(null);
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('header.topbar')).toBeNull();
  });

  it('shows Tenant ID and Role badge for Reporter but hides Audit Logs nav link', () => {
    const fixture = setupWithRole('Reporter');
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('header.topbar')).not.toBeNull();
    expect(el.textContent).toContain('11111111-1111-1111-1111-111111111111');
    expect(el.textContent).toContain('Reporter');
    expect(el.textContent).not.toContain('Audit Logs');
  });

  it('shows Audit Logs nav link for Admin', () => {
    const fixture = setupWithRole('Admin');
    const el = fixture.nativeElement as HTMLElement;

    expect(el.textContent).toContain('Audit Logs');
    expect(el.textContent).toContain('Admin');
  });
});
