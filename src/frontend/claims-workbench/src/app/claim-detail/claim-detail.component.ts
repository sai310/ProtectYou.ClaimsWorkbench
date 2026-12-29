import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse, HttpEventType } from '@angular/common/http';
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { ClaimsApiService } from '../core/claims-api.service';
import { ClaimActivityDto, ClaimDetailDto, ClaimStatus, MAX_DOCUMENT_SIZE_BYTES } from '../core/claims.models';

@Component({
  standalone: true,
  selector: 'app-claim-detail',
  imports: [CurrencyPipe, DatePipe, DecimalPipe, ReactiveFormsModule, RouterLink, MatButtonModule, MatCardModule, MatFormFieldModule, MatIconModule, MatInputModule, MatProgressBarModule, MatProgressSpinnerModule, MatSelectModule],
  templateUrl: './claim-detail.component.html',
  styleUrl: './claim-detail.component.scss'
})
export class ClaimDetailComponent implements OnInit {
  private readonly api = inject(ClaimsApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  readonly statuses: ClaimStatus[] = ['Open', 'InReview', 'Closed'];
  readonly note = new FormControl('', { nonNullable: true, validators: [Validators.required] });
  readonly maxDocumentSizeBytes = MAX_DOCUMENT_SIZE_BYTES;
  claimId = '';
  claim: ClaimDetailDto | null = null;
  activity: ClaimActivityDto[] = [];
  loading = true;
  notFound = false;
  loadError = false;
  activityLoading = true;
  activityError = false;
  targetStatus: ClaimStatus = 'Open';
  updatingStatus = false;
  confirmClosing = false;
  statusFeedback: { kind: 'success' | 'error'; message: string } | null = null;
  addingNote = false;
  noteFeedback: { kind: 'success' | 'error'; message: string } | null = null;
  uploading = false;
  uploadProgress: number | null = null;
  uploadFeedback: { kind: 'success' | 'error'; message: string } | null = null;
  downloadingDocumentId: string | null = null;

  ngOnInit(): void {
    this.claimId = this.route.snapshot.paramMap.get('claimId') ?? '';
    this.loadClaim();
    this.loadActivity();
  }

  loadClaim(): void {
    this.loading = true;
    this.notFound = false;
    this.loadError = false;
    this.api.getClaim(this.claimId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: claim => {
        this.claim = claim;
        this.targetStatus = claim.status;
        this.loading = false;
      },
      error: error => {
        this.loading = false;
        this.notFound = error instanceof HttpErrorResponse && error.status === 404;
        this.loadError = !this.notFound;
      }
    });
  }

  loadActivity(): void {
    this.activityLoading = true;
    this.activityError = false;
    this.api.getClaimActivity(this.claimId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: entries => {
        this.activity = [...entries].sort((left, right) => new Date(left.occurredAt).getTime() - new Date(right.occurredAt).getTime());
        this.activityLoading = false;
      },
      error: () => { this.activityLoading = false; this.activityError = true; }
    });
  }

  requestStatusUpdate(): void {
    if (!this.claim || this.updatingStatus || this.targetStatus === this.claim.status) return;
    if (this.targetStatus === 'Closed') {
      this.confirmClosing = true;
      return;
    }
    this.updateStatus();
  }

  confirmClose(): void {
    this.confirmClosing = false;
    this.updateStatus();
  }

  cancelClose(): void {
    this.confirmClosing = false;
    this.targetStatus = this.claim?.status ?? this.targetStatus;
  }

  private updateStatus(): void {
    if (!this.claim || this.updatingStatus) return;
    const requestedStatus = this.targetStatus;
    this.updatingStatus = true;
    this.statusFeedback = null;
    this.api.updateClaimStatus(this.claim.id, { status: requestedStatus, version: this.claim.version })
      .pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => {
          this.updatingStatus = false;
          this.statusFeedback = { kind: 'success', message: `Claim status updated to ${this.statusLabel(requestedStatus)}.` };
          this.loadClaim();
          this.loadActivity();
        },
        error: error => {
          this.updatingStatus = false;
          this.statusFeedback = {
            kind: 'error',
            message: error instanceof HttpErrorResponse && error.status === 409
              ? 'The claim may have changed or this status transition is not allowed. Reload the claim and try again.'
              : this.problemDetail(error, 'The status could not be updated. Try again.')
          };
        }
      });
  }

  submitNote(): void {
    const body = this.note.value.trim();
    if (!this.claim || !body || this.addingNote) return;
    this.addingNote = true;
    this.noteFeedback = null;
    this.api.addClaimNote(this.claim.id, { body }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.addingNote = false;
        this.note.reset('');
        this.noteFeedback = { kind: 'success', message: 'Note added to the claim.' };
        this.loadClaim();
        this.loadActivity();
      },
      error: error => {
        this.addingNote = false;
        this.noteFeedback = { kind: 'error', message: this.problemDetail(error, 'The note could not be added. Try again.') };
      }
    });
  }

  uploadSelectedFile(input: HTMLInputElement): void {
    const file = input.files?.item(0) ?? null;
    input.value = '';
    this.uploadFile(file);
  }

  uploadFile(file: File | null): void {
    if (!file || !this.claim || this.uploading) return;
    if (file.size > this.maxDocumentSizeBytes) {
      this.uploadFeedback = { kind: 'error', message: 'This file exceeds the 10 MiB upload limit.' };
      return;
    }

    this.uploading = true;
    this.uploadProgress = 0;
    this.uploadFeedback = null;
    this.api.uploadClaimDocument(this.claim.id, file).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: event => {
        if (event.type === HttpEventType.UploadProgress) {
          this.uploadProgress = event.total ? Math.round(event.loaded * 100 / event.total) : null;
        } else if (event.type === HttpEventType.Response) {
          this.uploading = false;
          this.uploadProgress = null;
          this.uploadFeedback = { kind: 'success', message: `${file.name} uploaded.` };
          this.loadClaim();
          this.loadActivity();
        }
      },
      error: error => {
        this.uploading = false;
        this.uploadProgress = null;
        this.uploadFeedback = {
          kind: 'error',
          message: error instanceof HttpErrorResponse && error.status === 413
            ? 'This file exceeds the 10 MiB upload limit.'
            : this.problemDetail(error, 'The document could not be uploaded. Try again.')
        };
      }
    });
  }

  downloadDocument(documentId: string, filename: string): void {
    if (this.downloadingDocumentId) return;
    this.downloadingDocumentId = documentId;
    this.uploadFeedback = null;
    this.api.downloadClaimDocument(this.claimId, documentId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: content => {
        const url = URL.createObjectURL(content);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = filename;
        anchor.click();
        URL.revokeObjectURL(url);
        this.downloadingDocumentId = null;
      },
      error: error => {
        this.downloadingDocumentId = null;
        this.uploadFeedback = { kind: 'error', message: this.problemDetail(error, 'The document could not be downloaded.') };
      }
    });
  }

  statusLabel(status: ClaimStatus): string { return status === 'InReview' ? 'In review' : status; }

  activityLabel(type: ClaimActivityDto['type']): string {
    return type === 'StatusChanged' ? 'Status changed' : type === 'NoteAdded' ? 'Note added' : 'Document added';
  }

  private problemDetail(error: unknown, fallback: string): string {
    if (error instanceof HttpErrorResponse && typeof error.error?.detail === 'string') return error.error.detail;
    return fallback;
  }
}
