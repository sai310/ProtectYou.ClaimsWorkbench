import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ClaimsListComponent } from './claims-list.component';

describe('ClaimsListComponent', () => {
  let fixture: ComponentFixture<ClaimsListComponent>;
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [ClaimsListComponent], providers: [provideHttpClient(), provideHttpClientTesting(), provideNoopAnimations(), provideRouter([])] }).compileComponents();
    fixture = TestBed.createComponent(ClaimsListComponent);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('renders claim rows and reports an empty result clearly', () => {
    fixture.detectChanges();
    http.expectOne(request => request.url.endsWith('/claims')).flush({
      items: [{ id: 'claim-1', claimReference: 'CLM-1001', type: 'Motor', status: 'Open', claimantName: 'Avery Morgan', reportedAt: '2026-01-08T00:00:00Z', outstandingLiabilityAmount: 5000, currencyCode: 'USD', version: 1 }],
      page: 1, pageSize: 10, totalCount: 1
    });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('CLM-1001');
    expect(fixture.nativeElement.textContent).toContain('Avery Morgan');
    expect(fixture.nativeElement.querySelector('a.reference')?.getAttribute('href')).toBe('/claims/claim-1');

    fixture.componentInstance.load();
    http.expectOne(request => request.url.endsWith('/claims')).flush({ items: [], page: 1, pageSize: 10, totalCount: 0 });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No claims match your search');
  });

  it('debounces search input and sends the query to the API', fakeAsync(() => {
    fixture.detectChanges();
    http.expectOne(request => request.url.endsWith('/claims')).flush({ items: [], page: 1, pageSize: 10, totalCount: 0 });
    fixture.componentInstance.search.setValue('Avery');
    tick(299);
    http.expectNone(request => request.params.get('q') === 'Avery');
    tick(1);
    const request = http.expectOne(request => request.url.endsWith('/claims') && request.params.get('q') === 'Avery');
    expect(request.request.params.get('page')).toBe('1');
    request.flush({ items: [], page: 1, pageSize: 10, totalCount: 0 });
  }));

  it('shows a retry state when claims cannot be loaded', () => {
    fixture.detectChanges();
    http.expectOne(request => request.url.endsWith('/claims')).flush({}, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Claims could not be loaded');
  });
});
