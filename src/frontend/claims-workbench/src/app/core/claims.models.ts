export type ClaimStatus = 'Open' | 'InReview' | 'Closed';
export type ClaimType = 'Motor' | 'Property';
export type ClaimActivityType = 'StatusChanged' | 'NoteAdded' | 'DocumentAdded';

export interface ExposureByCurrencyDto {
  currencyCode: string;
  amount: number;
}

export interface DashboardDto {
  openCount: number;
  inReviewCount: number;
  closedCount: number;
  exposureByCurrency: ExposureByCurrencyDto[];
}

export interface ClaimListItemDto {
  id: string;
  claimReference: string;
  type: ClaimType;
  status: ClaimStatus;
  claimantName: string;
  reportedAt: string;
  outstandingLiabilityAmount: number;
  currencyCode: string;
  version: number;
}

export interface ClaimantDto {
  id: string;
  fullName: string;
  email: string | null;
  phone: string | null;
}

export interface PolicyDto {
  id: string;
  policyReference: string;
}

export interface ClaimNoteDto {
  id: string;
  claimId: string;
  body: string;
  authorDisplayName: string;
  createdAt: string;
}

export interface ClaimActivityDto {
  id: string;
  claimId: string;
  type: ClaimActivityType;
  summary: string;
  actorDisplayName: string;
  occurredAt: string;
}

export interface ClaimDocumentDto {
  id: string;
  claimId: string;
  originalFilename: string;
  contentType: string;
  sizeBytes: number;
  createdAt: string;
}

export interface ClaimDetailDto {
  id: string;
  claimReference: string;
  type: ClaimType;
  status: ClaimStatus;
  summary: string;
  reportedAt: string;
  assignedAdjuster: string;
  claimant: ClaimantDto;
  policy: PolicyDto | null;
  outstandingLiabilityAmount: number;
  currencyCode: string;
  version: number;
  notes: ClaimNoteDto[];
  activity: ClaimActivityDto[];
  documents: ClaimDocumentDto[];
}

export interface UpdateClaimStatusRequest {
  status: ClaimStatus;
  version: number;
}

export interface AddClaimNoteRequest {
  body: string;
}

export const MAX_DOCUMENT_SIZE_BYTES = 10 * 1024 * 1024;

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface ClaimSearchParams {
  q?: string;
  status?: ClaimStatus;
  type?: ClaimType;
  page: number;
  pageSize: number;
}
