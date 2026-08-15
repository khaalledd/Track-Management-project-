import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  Artist,
  CreateTrackRequest,
  Dsp,
  LoginResponse,
  PagedResult,
  TrackDetail,
  TrackFilters,
  TrackListItem,
  TrackStatus,
} from './api.types';

/**
 * The single place that knows the API's URL shapes.
 *
 * Requests go to a relative /api path rather than http://localhost:5176. The
 * dev server proxies it (see proxy.conf.json), which keeps the browser on one
 * origin — so the API's CORS allow-list, which names ports 5173 and 3000 but
 * not Angular's 4200, never has to be edited to run this client.
 */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = '/api';

  // --- auth -----------------------------------------------------------------

  login(email: string, password: string): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.base}/auth/login`, { email, password });
  }

  // --- tracks ---------------------------------------------------------------

  listTracks(filters: TrackFilters): Observable<PagedResult<TrackListItem>> {
    let params = new HttpParams()
      .set('page', String(filters.page ?? 1))
      .set('pageSize', String(filters.pageSize ?? 20));

    // Empty filters are left off the query string entirely. Sending
    // `status=` binds as null server-side, but an absent parameter says the
    // same thing in a URL the user can read and share.
    if (filters.status) {
      params = params.set('status', filters.status);
    }

    if (filters.genre) {
      params = params.set('genre', filters.genre);
    }

    if (filters.artistId) {
      params = params.set('artistId', String(filters.artistId));
    }

    return this.http.get<PagedResult<TrackListItem>>(`${this.base}/tracks`, { params });
  }

  getTrack(id: number): Observable<TrackDetail> {
    return this.http.get<TrackDetail>(`${this.base}/tracks/${id}`);
  }

  createTrack(request: CreateTrackRequest): Observable<TrackDetail> {
    return this.http.post<TrackDetail>(`${this.base}/tracks`, request);
  }

  updateStatus(id: number, status: TrackStatus): Observable<TrackDetail> {
    return this.http.patch<TrackDetail>(`${this.base}/tracks/${id}/status`, { status });
  }

  distribute(id: number, dspIds: number[]): Observable<TrackDetail> {
    return this.http.post<TrackDetail>(`${this.base}/tracks/${id}/distribute`, { dspIds });
  }

  // --- reference data -------------------------------------------------------

  listArtists(page = 1, pageSize = 100): Observable<PagedResult<Artist>> {
    const params = new HttpParams().set('page', String(page)).set('pageSize', String(pageSize));

    return this.http.get<PagedResult<Artist>>(`${this.base}/artists`, { params });
  }

  listDsps(): Observable<Dsp[]> {
    return this.http.get<Dsp[]>(`${this.base}/dsps`);
  }
}
