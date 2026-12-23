import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService, UserRole } from '../auth/auth.service';

interface DemoAccount {
  label: string;
  company: string;
  role: UserRole;
  tenantId: string;
  email: string;
  password: string;
}

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly demoAccounts: readonly DemoAccount[] = [
    {
      label: 'Tenant A — Admin',
      company: 'Acme Corp',
      role: 'Admin',
      tenantId: '11111111-1111-1111-1111-111111111111',
      email: 'admin@acme.test',
      password: 'DemoPass123!',
    },
    {
      label: 'Tenant A — Maintainer',
      company: 'Acme Corp',
      role: 'Maintainer',
      tenantId: '11111111-1111-1111-1111-111111111111',
      email: 'maintainer@acme.test',
      password: 'DemoPass123!',
    },
    {
      label: 'Tenant A — Reporter',
      company: 'Acme Corp',
      role: 'Reporter',
      tenantId: '11111111-1111-1111-1111-111111111111',
      email: 'reporter@acme.test',
      password: 'DemoPass123!',
    },
    {
      label: 'Tenant B — Admin',
      company: 'Globex Inc',
      role: 'Admin',
      tenantId: '22222222-2222-2222-2222-222222222222',
      email: 'admin@globex.test',
      password: 'DemoPass123!',
    },
  ];

  protected readonly form = this.fb.nonNullable.group({
    tenantId: ['', [Validators.required]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });

  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly errorKind = signal<'auth' | 'rate-limit' | 'generic' | null>(null);

  protected fillDemoAccount(account: DemoAccount): void {
    this.form.setValue({
      tenantId: account.tenantId,
      email: account.email,
      password: account.password,
    });
    this.errorMessage.set(null);
    this.errorKind.set(null);
  }

  protected onSubmit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);
    this.errorKind.set(null);

    const { tenantId, email, password } = this.form.getRawValue();

    this.auth
      .login({
        tenantId: tenantId.trim(),
        email: email.trim(),
        password,
      })
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.router.navigate(['/issues']);
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          if (err.status === 401) {
            this.errorKind.set('auth');
            this.errorMessage.set('Invalid credentials. Check your Tenant ID, email, and password.');
          } else if (err.status === 429) {
            this.errorKind.set('rate-limit');
            this.errorMessage.set(
              'Too many login attempts (429 Too Many Requests). Please wait a minute before trying again.'
            );
          } else if (err.status === 0) {
            this.errorKind.set('generic');
            this.errorMessage.set(
              'Unable to reach the Tracker API. Verify the ASP.NET Core backend is running.'
            );
          } else {
            this.errorKind.set('generic');
            this.errorMessage.set(
              err.error?.detail || 'Sign-in failed. Please check your input and try again.'
            );
          }
        },
      });
  }
}
