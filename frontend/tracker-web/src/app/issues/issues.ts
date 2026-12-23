import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../auth/auth.service';
import { IssueItem, IssuesService, IssueStatus } from './issues.service';

type StatusFilter = 'All' | IssueStatus;

@Component({
  selector: 'app-issues',
  imports: [ReactiveFormsModule, DatePipe],
  templateUrl: './issues.html',
  styleUrl: './issues.scss',
})
export class Issues implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly issuesService = inject(IssuesService);
  protected readonly auth = inject(AuthService);

  protected readonly statuses: readonly IssueStatus[] = ['Open', 'InProgress', 'Closed'];
  protected readonly filterOptions: readonly StatusFilter[] = ['All', 'Open', 'InProgress', 'Closed'];

  protected readonly issues = signal<IssueItem[]>([]);
  protected readonly activeFilter = signal<StatusFilter>('All');
  protected readonly loading = signal(true);
  protected readonly creating = signal(false);
  protected readonly updatingId = signal<string | null>(null);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly formError = signal<string | null>(null);

  protected readonly filteredIssues = computed(() => {
    const filter = this.activeFilter();
    const list = this.issues();
    return filter === 'All' ? list : list.filter((issue) => issue.status === filter);
  });

  protected readonly counts = computed(() => {
    const list = this.issues();
    return {
      All: list.length,
      Open: list.filter((i) => i.status === 'Open').length,
      InProgress: list.filter((i) => i.status === 'InProgress').length,
      Closed: list.filter((i) => i.status === 'Closed').length,
    };
  });

  protected readonly newIssueForm = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(120)]],
    description: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(2000)]],
  });

  ngOnInit(): void {
    this.loadIssues();
  }

  protected loadIssues(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.issuesService.list().subscribe({
      next: (items) => {
        this.issues.set(items);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        this.errorMessage.set(
          err.status === 429
            ? 'Rate limit reached (429). Please wait a moment before refreshing.'
            : err.error?.detail || 'Failed to load issues.'
        );
      },
    });
  }

  protected setFilter(filter: StatusFilter): void {
    this.activeFilter.set(filter);
  }

  protected createIssue(): void {
    if (this.newIssueForm.invalid || this.creating()) {
      this.newIssueForm.markAllAsTouched();
      return;
    }

    const raw = this.newIssueForm.getRawValue();
    const title = raw.title.trim();
    const description = raw.description.trim();

    if (title.length < 3 || description.length < 5) {
      this.formError.set('Title needs at least 3 characters and description needs at least 5 characters.');
      return;
    }

    this.creating.set(true);
    this.formError.set(null);

    this.issuesService.create({ title, description }).subscribe({
      next: (created) => {
        this.issues.update((list) => [created, ...list]);
        this.newIssueForm.reset({ title: '', description: '' });
        this.creating.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.creating.set(false);
        if (err.status === 429) {
          this.formError.set('Rate limit reached (429). Please wait before creating another issue.');
        } else {
          this.formError.set(err.error?.detail || 'Could not create issue. Check field lengths.');
        }
      },
    });
  }

  protected onStatusChange(issue: IssueItem, event: Event): void {
    const select = event.target as HTMLSelectElement;
    const nextStatus = select.value as IssueStatus;
    if (nextStatus === issue.status) {
      return;
    }

    this.updatingId.set(issue.id);
    this.errorMessage.set(null);

    this.issuesService.updateStatus(issue.id, nextStatus).subscribe({
      next: (updated) => {
        this.issues.update((list) => list.map((item) => (item.id === updated.id ? updated : item)));
        this.updatingId.set(null);
      },
      error: (err: HttpErrorResponse) => {
        select.value = issue.status;
        this.updatingId.set(null);
        this.errorMessage.set(
          err.status === 403
            ? 'You do not have permission to update issue status.'
            : err.error?.detail || 'Failed to update issue status.'
        );
      },
    });
  }

  protected formatStatusLabel(status: StatusFilter): string {
    return status === 'InProgress' ? 'In Progress' : status;
  }
}
