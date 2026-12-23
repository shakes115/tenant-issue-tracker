import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './auth/auth.guards';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./login/login').then((m) => m.Login),
  },
  {
    path: 'issues',
    canActivate: [authGuard],
    loadComponent: () => import('./issues/issues').then((m) => m.Issues),
  },
  {
    path: 'audit-logs',
    canActivate: [authGuard, adminGuard],
    loadComponent: () => import('./audit-logs/audit-logs').then((m) => m.AuditLogs),
  },
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'issues',
  },
  {
    path: '**',
    redirectTo: 'issues',
  },
];
