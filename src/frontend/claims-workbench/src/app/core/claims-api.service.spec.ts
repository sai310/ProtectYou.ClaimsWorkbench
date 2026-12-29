import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { HttpEventType } from '@angular/common/http';
import { ClaimsApiService } from './claims-api.service';
import { DashboardDto } from './claims.models';

describe('ClaimsApiService', () => {
  let service: ClaimsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(ClaimsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('requests the dashboard from the versioned API and preserves currency groups', () => {
    const response: DashboardDto = { openCount: 1, inReviewCount: 2, closedCount: 1, exposureByCurrency: [{ currencyCode: 'USD', amount: 23000 }] };
    service.getDashboard().subscribe(data => expect(data).toEqual(response));
    const request = http.expectOne('http://localhost:5267/api/v1/dashboard');
    expect(request.request.method).toBe('GET');
    request.flush(response);
  });

  it('sends supported filters and server-side pagination as query parameters', () => {
    service.searchClaims({ q: 'CLM-10', status: 'InReview', type: 'Motor', page: 2, pageSize: 5 }).subscribe(result => {
      expect(result.totalCount).toBe(0);
    });
    const request = http.expectOne(request => request.url === 'http://localhost:5267/api/v1/claims');
    expect(request.request.params.get('q')).toBe('CLM-10');
    expect(request.request.params.get('status')).toBe('InReview');
    expect(request.request.params.get('type')).toBe('Motor');
    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('pageSize')).toBe('5');
    request.flush({ items: [], page: 2, pageSize: 5, totalCount: 0 });
  });

  it('omits empty optional search filters', () => {
    service.searchClaims({ q: ' ', page: 1, pageSize: 10 }).subscribe();
    const request = http.expectOne(request => request.url === 'http://localhost:5267/api/v1/claims');
    expect(request.request.params.has('q')).toBeFalse();
    expect(request.request.params.has('status')).toBeFalse();
    expect(request.request.params.has('type')).toBeFalse();
    request.flush({ items: [], page: 1, pageSize: 10, totalCount: 0 });
  });

  it('loads a claim detail from the existing detail endpoint', () => {
    service.getClaim('claim-1').subscribe(claim => expect(claim.claimReference).toBe('CLM-1001'));
    const request = http.expectOne('http://localhost:5267/api/v1/claims/claim-1');
    expect(request.request.method).toBe('GET');
    request.flush({ id: 'claim-1', claimReference: 'CLM-1001' });
  });

  it('sends the current status and expected version through PATCH', () => {
    service.updateClaimStatus('claim-1', { status: 'InReview', version: 7 }).subscribe();
    const request = http.expectOne('http://localhost:5267/api/v1/claims/claim-1/status');
    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toEqual({ status: 'InReview', version: 7 });
    request.flush({});
  });

  it('posts a note using the existing notes contract', () => {
    service.addClaimNote('claim-1', { body: 'Inspection scheduled.' }).subscribe(note => expect(note.body).toBe('Inspection scheduled.'));
    const request = http.expectOne('http://localhost:5267/api/v1/claims/claim-1/notes');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ body: 'Inspection scheduled.' });
    request.flush({ id: 'note-1', claimId: 'claim-1', body: 'Inspection scheduled.', authorDisplayName: 'Adjuster', createdAt: '2026-06-02T10:00:00Z' });
  });

  it('requests claim activity from the existing activity endpoint', () => {
    service.getClaimActivity('claim-1').subscribe(activity => expect(activity.length).toBe(1));
    const request = http.expectOne('http://localhost:5267/api/v1/claims/claim-1/activity');
    expect(request.request.method).toBe('GET');
    request.flush([{ id: 'activity-1', claimId: 'claim-1', type: 'NoteAdded', summary: 'Claim note added.', actorDisplayName: 'Adjuster', occurredAt: '2026-06-02T10:00:00Z' }]);
  });

  it('uploads a file as multipart form data and reports HTTP upload events', () => {
    const file = new File(['document'], 'estimate.pdf', { type: 'application/pdf' });
    const eventTypes: number[] = [];
    service.uploadClaimDocument('claim-1', file).subscribe(event => eventTypes.push(event.type));
    const request = http.expectOne('http://localhost:5267/api/v1/claims/claim-1/documents');
    expect(request.request.method).toBe('POST');
    expect(request.request.body instanceof FormData).toBeTrue();
    expect((request.request.body as FormData).get('file')).toEqual(file);
    request.event({ type: HttpEventType.UploadProgress, loaded: 5, total: 10 });
    request.flush({ id: 'document-1', claimId: 'claim-1', originalFilename: 'estimate.pdf', contentType: 'application/pdf', sizeBytes: 8, createdAt: '2026-06-02T10:00:00Z' }, { status: 201, statusText: 'Created' });
    expect(eventTypes).toContain(HttpEventType.UploadProgress);
    expect(eventTypes).toContain(HttpEventType.Response);
  });

  it('downloads document content as a Blob rather than JSON', () => {
    service.downloadClaimDocument('claim-1', 'document-1').subscribe(content => expect(content.type).toBe('application/pdf'));
    const request = http.expectOne('http://localhost:5267/api/v1/claims/claim-1/documents/document-1');
    expect(request.request.responseType).toBe('blob');
    request.flush(new Blob(['document'], { type: 'application/pdf' }));
  });
});
