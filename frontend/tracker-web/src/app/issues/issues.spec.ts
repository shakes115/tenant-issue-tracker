import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { UserRole } from '../auth/auth.service';
import { Issues } from './issues';

describe('Issues', () => {
  const sampleIssues = [
    {
      id: 'aaaaaaaa-1111-1111-1111-111111111111',
      tenantId: '11111111-1111-1111-1111-111111111111',
      title: 'Safari button issue',
      description: 'Clicking login does nothing on Safari.',
      status: 'Open',
      createdByUserId: '11111111-aaaa-1111-1111-111111111111',
      createdAtUtc: '2026-12-23T15:00:00Z',
    },
    {
      id: 'aaaaaaaa-2222-2222-2222-222222222222',
      tenantId: '11111111-1111-1111-1111-111111111111',
      title: 'Closed export bug',
      description: 'Already resolved issue.',
      status: 'Closed',
      createdByUserId: '11111111-aaaa-1111-1111-111111111111',
      createdAtUtc: '2026-12-23T14:00:00Z',
    },
  ];

  function setup(role: UserRole) {
    sessionStorage.clear();
    sessionStorage.setItem(
      'tracker_auth_session',
      JSON.stringify({
        token: 'jwt-token',
        expiresAtUtc: new Date(Date.now() + 3600_000).toISOString(),
        userId: 'u1',
        tenantId: '11111111-1111-1111-1111-111111111111',
        email: `${role.toLowerCase()}@acme.test`,
        role,
      })
    );

    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      imports: [Issues],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Issues);
    fixture.detectChanges();

    httpMock.expectOne('/api/issues').flush(sampleIssues);
    fixture.detectChanges();

    return { fixture, httpMock };
  }

  afterEach(() => sessionStorage.clear());

  it('renders read-only status pills without dropdowns for Reporter', () => {
    const { fixture, httpMock } = setup('Reporter');
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelectorAll('select.status-select').length).toBe(0);
    expect(el.querySelectorAll('span.status-pill').length).toBe(2);
    httpMock.verify();
  });

  it('renders status dropdowns for Maintainer and filters by status', () => {
    const { fixture, httpMock } = setup('Maintainer');
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelectorAll('select.status-select').length).toBe(2);

    const closedTab = Array.from(el.querySelectorAll<HTMLButtonElement>('button.filter-pill')).find(
      (btn) => btn.textContent?.includes('Closed')
    )!;
    closedTab.click();
    fixture.detectChanges();

    expect(el.querySelectorAll('article.issue-card').length).toBe(1);
    expect(el.textContent).toContain('Closed export bug');
    httpMock.verify();
  });
});
