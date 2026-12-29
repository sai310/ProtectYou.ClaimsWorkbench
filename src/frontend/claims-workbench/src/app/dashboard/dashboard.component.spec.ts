import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { DashboardComponent } from './dashboard.component';

describe('DashboardComponent', () => {
  let fixture: ComponentFixture<DashboardComponent>;
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [DashboardComponent], providers: [provideHttpClient(), provideHttpClientTesting()] }).compileComponents();
    fixture = TestBed.createComponent(DashboardComponent);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('shows a loading indicator then renders API counts and grouped exposure', () => {
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Loading dashboard');
    http.expectOne('http://localhost:5267/api/v1/dashboard').flush({
      openCount: 1, inReviewCount: 2, closedCount: 1,
      exposureByCurrency: [{ currencyCode: 'USD', amount: 23000 }, { currencyCode: 'INR', amount: 185000 }]
    });
    fixture.detectChanges();
    expect(fixture.componentInstance.totalClaims).toBe(4);
    expect(fixture.nativeElement.textContent).toContain('USD exposure');
    expect(fixture.nativeElement.textContent).toContain('INR exposure');
  });

  it('shows an actionable error state when the API fails', () => {
    fixture.detectChanges();
    http.expectOne('http://localhost:5267/api/v1/dashboard').flush({}, { status: 503, statusText: 'Unavailable' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Dashboard unavailable');
    expect(fixture.nativeElement.querySelector('button')?.textContent).toContain('Try again');
  });
});
