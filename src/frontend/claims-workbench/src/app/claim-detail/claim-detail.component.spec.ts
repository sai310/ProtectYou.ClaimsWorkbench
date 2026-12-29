import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpEventType } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ClaimDetailDto, MAX_DOCUMENT_SIZE_BYTES } from '../core/claims.models';
import { ClaimDetailComponent } from './claim-detail.component';

describe('ClaimDetailComponent', () => {
  let fixture: ComponentFixture<ClaimDetailComponent>;
  let http: HttpTestingController;

  const claimDetail = (overrides: Partial<ClaimDetailDto> = {}): ClaimDetailDto => ({
    id: 'claim-1', claimReference: 'CLM-1001', type: 'Motor', status: 'InReview',
    summary: 'Rear-end collision assessment.', reportedAt: '2026-05-20T10:00:00Z', assignedAdjuster: 'Jordan Lee',
    claimant: { id: 'claimant-1', fullName: 'Avery Morgan', email: 'avery@example.test', phone: '555-0101' },
    policy: { id: 'policy-1', policyReference: 'POL-9001' },
    outstandingLiabilityAmount: 12500, currencyCode: 'USD', version: 7,
    notes: [], activity: [], documents: [],
    ...overrides
  });

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ClaimDetailComponent],
      providers: [
        provideHttpClient(), provideHttpClientTesting(), provideNoopAnimations(), provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ claimId: 'claim-1' }) } } }
      ]
    }).compileComponents();
    fixture = TestBed.createComponent(ClaimDetailComponent);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function loadClaim(detail = claimDetail(), activity: unknown[] = []): void {
    fixture.detectChanges();
    http.expectOne('http://localhost:5267/api/v1/claims/claim-1').flush(detail);
    http.expectOne('http://localhost:5267/api/v1/claims/claim-1/activity').flush(activity);
    fixture.detectChanges();
  }

  it('renders claim, claimant and policy details, and orders activity chronologically', () => {
    loadClaim(claimDetail({ notes: [{ id: 'n1', claimId: 'claim-1', body: 'Check repair estimate.', authorDisplayName: 'Jordan Lee', createdAt: '2026-05-21T10:00:00Z' }] }), [
      { id: 'new', claimId: 'claim-1', type: 'DocumentAdded', summary: 'Document added: estimate.pdf.', actorDisplayName: 'Jordan Lee', occurredAt: '2026-05-22T10:00:00Z' },
      { id: 'old', claimId: 'claim-1', type: 'StatusChanged', summary: 'Status changed from Open to InReview.', actorDisplayName: 'Jordan Lee', occurredAt: '2026-05-20T11:00:00Z' }
    ]);
    const text = fixture.nativeElement.textContent;
    expect(text).toContain('CLM-1001');
    expect(text).toContain('Avery Morgan');
    expect(text).toContain('POL-9001');
    expect(text).toContain('USD');
    const entries = fixture.nativeElement.querySelectorAll('.timeline li');
    expect(entries.length).toBe(2);
    expect(entries[0].textContent).toContain('Status changed');
    expect(entries[1].textContent).toContain('Document added');
  });

  it('shows a not-found state for a missing claim', () => {
    fixture.detectChanges();
    http.expectOne('http://localhost:5267/api/v1/claims/claim-1').flush({}, { status: 404, statusText: 'Not Found' });
    http.expectOne('http://localhost:5267/api/v1/claims/claim-1/activity').flush({}, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Claim not found');
    expect(fixture.nativeElement.querySelector('a.back-link')?.getAttribute('href')).toBe('/claims');
  });

  it('confirms closing and sends the current version before refreshing detail and activity', () => {
    loadClaim();
    fixture.componentInstance.targetStatus = 'Closed';
    fixture.componentInstance.requestStatusUpdate();
    expect(fixture.componentInstance.confirmClosing).toBeTrue();
    http.expectNone('http://localhost:5267/api/v1/claims/claim-1/status');

    fixture.componentInstance.confirmClose();
    const update = http.expectOne('http://localhost:5267/api/v1/claims/claim-1/status');
    expect(update.request.method).toBe('PATCH');
    expect(update.request.body).toEqual({ status: 'Closed', version: 7 });
    update.flush(claimDetail({ status: 'Closed', version: 8 }));
    http.expectOne('http://localhost:5267/api/v1/claims/claim-1').flush(claimDetail({ status: 'Closed', version: 8 }));
    http.expectOne('http://localhost:5267/api/v1/claims/claim-1/activity').flush([]);
    fixture.detectChanges();
    expect(fixture.componentInstance.claim?.status).toBe('Closed');
    expect(fixture.nativeElement.textContent).toContain('Claim status updated to Closed');
  });

  it('surfaces a 409 transition or concurrency conflict from the API', () => {
    loadClaim();
    fixture.componentInstance.targetStatus = 'Open';
    fixture.componentInstance.requestStatusUpdate();
    const update = http.expectOne('http://localhost:5267/api/v1/claims/claim-1/status');
    update.flush({ status: 409, title: 'Request conflict', detail: 'This transition is not allowed.' }, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('The claim may have changed or this status transition is not allowed');
  });

  it('rejects whitespace-only notes and reloads the claim and activity after a valid note', () => {
    loadClaim();
    fixture.componentInstance.note.setValue('  \n  ');
    fixture.componentInstance.submitNote();
    http.expectNone('http://localhost:5267/api/v1/claims/claim-1/notes');

    fixture.componentInstance.note.setValue('  Inspection scheduled.  ');
    fixture.componentInstance.submitNote();
    const request = http.expectOne('http://localhost:5267/api/v1/claims/claim-1/notes');
    expect(request.request.body).toEqual({ body: 'Inspection scheduled.' });
    request.flush({ id: 'note-1', claimId: 'claim-1', body: 'Inspection scheduled.', authorDisplayName: 'Jordan Lee', createdAt: '2026-06-02T10:00:00Z' }, { status: 201, statusText: 'Created' });
    http.expectOne('http://localhost:5267/api/v1/claims/claim-1').flush(claimDetail());
    http.expectOne('http://localhost:5267/api/v1/claims/claim-1/activity').flush([]);
    fixture.detectChanges();
    expect(fixture.componentInstance.note.value).toBe('');
    expect(fixture.nativeElement.textContent).toContain('Note added to the claim.');
  });

  it('rejects oversized files before making an upload request', () => {
    loadClaim();
    const oversized = new File([new Uint8Array(MAX_DOCUMENT_SIZE_BYTES + 1)], 'large.pdf', { type: 'application/pdf' });
    fixture.componentInstance.uploadFile(oversized);
    expect(fixture.componentInstance.uploadFeedback?.message).toContain('10 MiB');
    http.expectNone('http://localhost:5267/api/v1/claims/claim-1/documents');
  });

  it('tracks upload progress and refreshes detail after a successful upload', () => {
    loadClaim();
    const file = new File(['estimate bytes'], 'estimate.pdf', { type: 'application/pdf' });
    fixture.componentInstance.uploadFile(file);
    const request = http.expectOne('http://localhost:5267/api/v1/claims/claim-1/documents');
    expect(request.request.body instanceof FormData).toBeTrue();
    request.event({ type: HttpEventType.UploadProgress, loaded: 5, total: 10 });
    expect(fixture.componentInstance.uploadProgress).toBe(50);
    request.flush({ id: 'document-1', claimId: 'claim-1', originalFilename: 'estimate.pdf', contentType: 'application/pdf', sizeBytes: 14, createdAt: '2026-06-02T10:00:00Z' }, { status: 201, statusText: 'Created' });
    http.expectOne('http://localhost:5267/api/v1/claims/claim-1').flush(claimDetail());
    http.expectOne('http://localhost:5267/api/v1/claims/claim-1/activity').flush([]);
    fixture.detectChanges();
    expect(fixture.componentInstance.uploadFeedback?.message).toContain('estimate.pdf uploaded');
    expect(fixture.componentInstance.uploading).toBeFalse();
  });
});
