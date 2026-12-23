import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Login } from './login';

describe('Login', () => {
  let httpMock: HttpTestingController;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  it('quick-fills credentials when clicking a Demo Account button', () => {
    const fixture = TestBed.createComponent(Login);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const demoButtons = Array.from(el.querySelectorAll<HTMLButtonElement>('button.demo-btn'));
    expect(demoButtons.length).toBeGreaterThanOrEqual(3);

    demoButtons[0].click();
    fixture.detectChanges();

    const tenantInput = el.querySelector<HTMLInputElement>('#tenantId')!;
    const emailInput = el.querySelector<HTMLInputElement>('#email')!;
    expect(tenantInput.value).toBe('11111111-1111-1111-1111-111111111111');
    expect(emailInput.value).toBe('admin@acme.test');
  });

  it('shows inline 401 and 429 error banners on failed login', () => {
    const fixture = TestBed.createComponent(Login);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    el.querySelector<HTMLButtonElement>('button.demo-btn')!.click();
    fixture.detectChanges();

    el.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    const req401 = httpMock.expectOne('/api/auth/login');
    req401.flush({}, { status: 401, statusText: 'Unauthorized' });
    fixture.detectChanges();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Invalid credentials');

    el.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    const req429 = httpMock.expectOne('/api/auth/login');
    req429.flush({}, { status: 429, statusText: 'Too Many Requests' });
    fixture.detectChanges();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('429');
  });
});
