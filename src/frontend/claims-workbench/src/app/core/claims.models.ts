export type ClaimStatus = 'Open' | 'InReview' | 'Closed';
export type ClaimType = 'Motor' | 'Property';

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
