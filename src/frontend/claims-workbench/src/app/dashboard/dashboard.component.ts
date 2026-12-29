import { Component, OnInit, inject } from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ClaimsApiService } from '../core/claims-api.service';
import { DashboardDto } from '../core/claims.models';

@Component({
  standalone: true,
  selector: 'app-dashboard',
  imports: [CurrencyPipe, DecimalPipe, MatCardModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(ClaimsApiService);
  data: DashboardDto | null = null;
  loading = true;
  error = false;

  get totalClaims(): number {
    return this.data ? this.data.openCount + this.data.inReviewCount + this.data.closedCount : 0;
  }

  ngOnInit(): void { this.load(); }

  load(): void {
    this.loading = true;
    this.error = false;
    this.api.getDashboard().subscribe({
      next: data => { this.data = data; this.loading = false; },
      error: () => { this.error = true; this.loading = false; }
    });
  }
}
