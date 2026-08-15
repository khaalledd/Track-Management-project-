/**
 * Wire types for the Music Distribution API.
 *
 * The API serialises enums with JsonStringEnumConverter and no naming policy,
 * so the values arrive PascalCase ("Distributed", not "distributed"). Property
 * names are camelCase because that is ASP.NET Core's default. Getting either
 * of those wrong fails silently at runtime, so both are pinned here.
 */

export type TrackStatus = 'Draft' | 'Submitted' | 'Distributed';

export type DistributionStatus = 'Pending' | 'Live' | 'Rejected';

export type Role = 'Admin' | 'Viewer';

export const TRACK_STATUSES: readonly TrackStatus[] = [
  'Draft',
  'Submitted',
  'Distributed',
];

/** Mirrors Application.Common.PagedResult<T>. */
export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

/**
 * The list shape. Note it carries only a count of deliveries, not the rows —
 * so the list cannot show how many DSPs went live. That detail exists only on
 * TrackDetail, and the UI must not pretend otherwise.
 */
export interface TrackListItem {
  id: number;
  title: string;
  artistId: number;
  artistName: string;
  isrc: string;
  releaseDate: string;
  genre: string;
  status: TrackStatus;
  distributionCount: number;
}

export interface TrackDistribution {
  dspId: number;
  dspName: string;
  submittedAt: string;
  status: DistributionStatus;
}

export interface TrackDetail {
  id: number;
  title: string;
  artistId: number;
  artistName: string;
  isrc: string;
  releaseDate: string;
  genre: string;
  status: TrackStatus;
  distributions: TrackDistribution[];
}

export interface Artist {
  id: number;
  name: string;
  email: string;
  country: string;
}

export interface Dsp {
  id: number;
  name: string;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  email: string;
  role: string;
}

export interface CreateTrackRequest {
  title: string;
  artistId: number;
  isrc: string;
  releaseDate: string;
  genre: string;
}

export interface TrackFilters {
  artistId?: number | null;
  genre?: string | null;
  status?: TrackStatus | null;
  page?: number;
  pageSize?: number;
}
