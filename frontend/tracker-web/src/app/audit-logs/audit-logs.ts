import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { AuditLogItem, AuditLogsService } from './audit-logs.service';

type ActionFilter = 'All' | 'IssueStatusChanged' | 'UserRoleChanged' | 'LoginFailed';

@Component({
  selector: 'app-audit-logs',
  imports: [DatePipe],
  templateUrl: './audit-logs.html',
  styleUrl: './audit-logs.scss',
})
export class AuditLogs implements OnInit {
  private readonly auditLogsService = inject(AuditLogsService);

  protected readonly actionFilters: readonly ActionFilter[] = [
    'All',
    'IssueStatusChanged',
    'UserRoleChanged',
    'LoginFailed',
  ];

  protected readonly logs = signal<AuditLogItem[]>([]);
  protected readonly activeAction = signal<ActionFilter>('All');
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly filteredLogs = computed(() => {
    const action = this.activeAction();
    const all = this.logs();
    return action === 'All' ? all : all.filter((log) => log.action === action);
  });

  ngOnInit(): void {
    this.loadLogs();
  }

  protected loadLogs(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.auditLogsService.list(1, 100).subscribe({
      next: (rows) => {
        this.logs.set(rows);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        this.errorMessage.set(
          err.status === 403
            ? 'Admin role is required to view audit logs.'
            : err.status === 429
              ? 'Rate limit reached (429). Please wait before refreshing.'
              : err.error?.detail || 'Failed to load audit logs.'
        );
      },
    });
  }

  protected setActionFilter(action: ActionFilter): void {
    this.activeAction.set(action);
  }
}
