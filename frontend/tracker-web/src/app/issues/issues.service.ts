import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export type IssueStatus = 'Open' | 'InProgress' | 'Closed';

export interface IssueItem {
  id: string;
  tenantId: string;
  title: string;
  description: string;
  status: IssueStatus;
  createdByUserId: string;
  createdAtUtc: string;
}

export interface CreateIssuePayload {
  title: string;
  description: string;
}

@Injectable({ providedIn: 'root' })
export class IssuesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/issues';

  list(): Observable<IssueItem[]> {
    return this.http.get<IssueItem[]>(this.baseUrl);
  }

  create(payload: CreateIssuePayload): Observable<IssueItem> {
    return this.http.post<IssueItem>(this.baseUrl, payload);
  }

  updateStatus(id: string, status: IssueStatus): Observable<IssueItem> {
    return this.http.patch<IssueItem>(`${this.baseUrl}/${id}/status`, { status });
  }
}
