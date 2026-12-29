import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { ClaimsApiService } from '../core/claims-api.service';
import { ClaimListItemDto, ClaimStatus, ClaimType } from '../core/claims.models';

@Component({
  standalone: true,
  selector: 'app-claims-list',
  imports: [CurrencyPipe, DatePipe, ReactiveFormsModule, RouterLink, MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule, MatPaginatorModule, MatProgressSpinnerModule, MatSelectModule, MatTableModule],
  templateUrl: './claims-list.component.html',
  styleUrl: './claims-list.component.scss'
})
export class ClaimsListComponent implements OnInit {
  private readonly api = inject(ClaimsApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly search = new FormControl('', { nonNullable: true });
  readonly status = new FormControl<ClaimStatus | ''>('');
  readonly type = new FormControl<ClaimType | ''>('');
  readonly statuses: ClaimStatus[] = ['Open', 'InReview', 'Closed'];
  readonly types: ClaimType[] = ['Motor', 'Property'];
  readonly columns = ['reference', 'type', 'claimant', 'status', 'reportedAt', 'liability'];
  items: ClaimListItemDto[] = [];
  totalCount = 0;
  page = 1;
  pageSize = 10;
  loading = true;
  error = false;
  hasSearched = false;

  ngOnInit(): void {
    this.search.valueChanges.pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.page = 1;
      this.load();
    });
    this.status.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.page = 1; this.load(); });
    this.type.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.page = 1; this.load(); });
    this.load();
  }

  load(): void {
    this.loading = true;
    this.error = false;
    this.hasSearched = true;
    this.api.searchClaims({
      q: this.search.value,
      status: this.status.value || undefined,
      type: this.type.value || undefined,
      page: this.page,
      pageSize: this.pageSize
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: result => {
        this.items = result.items;
        this.totalCount = result.totalCount;
        this.page = result.page;
        this.pageSize = result.pageSize;
        this.loading = false;
      },
      error: () => { this.error = true; this.loading = false; }
    });
  }

  changePage(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  clearFilters(): void {
    this.search.setValue('', { emitEvent: false });
    this.status.setValue('', { emitEvent: false });
    this.type.setValue('', { emitEvent: false });
    this.page = 1;
    this.load();
  }
}
