import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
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
});
