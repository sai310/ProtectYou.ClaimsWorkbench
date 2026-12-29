import { HttpClient, HttpEvent, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { AddClaimNoteRequest, ClaimActivityDto, ClaimDetailDto, ClaimDocumentDto, ClaimListItemDto, ClaimNoteDto, ClaimSearchParams, DashboardDto, PagedResult, UpdateClaimStatusRequest } from './claims.models';

@Injectable({ providedIn: 'root' })
export class ClaimsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/api/v1`;

  getDashboard(): Observable<DashboardDto> {
    return this.http.get<DashboardDto>(`${this.baseUrl}/dashboard`);
  }

  searchClaims(query: ClaimSearchParams): Observable<PagedResult<ClaimListItemDto>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.q?.trim()) params = params.set('q', query.q.trim());
    if (query.status) params = params.set('status', query.status);
    if (query.type) params = params.set('type', query.type);
    return this.http.get<PagedResult<ClaimListItemDto>>(`${this.baseUrl}/claims`, { params });
  }

  getClaim(claimId: string): Observable<ClaimDetailDto> {
    return this.http.get<ClaimDetailDto>(`${this.baseUrl}/claims/${encodeURIComponent(claimId)}`);
  }

  updateClaimStatus(claimId: string, request: UpdateClaimStatusRequest): Observable<ClaimDetailDto> {
    return this.http.patch<ClaimDetailDto>(`${this.baseUrl}/claims/${encodeURIComponent(claimId)}/status`, request);
  }

  addClaimNote(claimId: string, request: AddClaimNoteRequest): Observable<ClaimNoteDto> {
    return this.http.post<ClaimNoteDto>(`${this.baseUrl}/claims/${encodeURIComponent(claimId)}/notes`, request);
  }

  getClaimActivity(claimId: string): Observable<ClaimActivityDto[]> {
    return this.http.get<ClaimActivityDto[]>(`${this.baseUrl}/claims/${encodeURIComponent(claimId)}/activity`);
  }

  uploadClaimDocument(claimId: string, file: File): Observable<HttpEvent<ClaimDocumentDto>> {
    const body = new FormData();
    body.append('file', file, file.name);
    return this.http.post<ClaimDocumentDto>(`${this.baseUrl}/claims/${encodeURIComponent(claimId)}/documents`, body, {
      observe: 'events',
      reportProgress: true
    });
  }

  downloadClaimDocument(claimId: string, documentId: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/claims/${encodeURIComponent(claimId)}/documents/${encodeURIComponent(documentId)}`, {
      responseType: 'blob'
    });
  }
}
