import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { Artist, PagedResult, TRACK_STATUSES, TrackListItem, TrackStatus } from '../../core/api.types';
import { AuthStore } from '../../core/auth.store';
import { formatDate, formatIsrc, plural } from '../../core/format';
import { ApiError, toApiError } from '../../core/problem';
import { ArtworkComponent } from '../../shared/artwork.component';
import { IconComponent } from '../../shared/icon.component';
import { EmptyStateComponent, ErrorNoticeComponent } from '../../shared/notice.component';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { AddTrackDialogComponent } from './add-track-dialog.component';

const PAGE_SIZE = 20;

/**
 * The catalogue.
 *
 * Filters live in the query string, not in component state, so a filtered view
 * can be linked, bookmarked, and returned to with the back button.
 *
 * Two departures from the reference design, both forced by the API rather than
 * chosen:
 *
 * - The design has a free-text "Search track or artist" box. GET /api/tracks
 *   takes artistId, genre and status — there is no search parameter. A box that
 *   filtered only the twenty rows already on screen would look like search and
 *   behave like nothing of the kind, so it is an artist filter instead.
 *
 * - The design's Distribution column reads "3/3 Live". TrackListItemResponse
 *   carries distributionCount and no live count (deliberately — see its XML
 *   docs), so the column shows how many DSPs a track went to and leaves the
 *   verdicts to the detail page, which actually has them.
 */
@Component({
  selector: 'app-track-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    ArtworkComponent,
    StatusBadgeComponent,
    IconComponent,
    ErrorNoticeComponent,
    EmptyStateComponent,
    AddTrackDialogComponent,
  ],
  templateUrl: './track-list.component.html',
  styleUrl: './track-list.component.css',
})
export class TrackListComponent {
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly auth = inject(AuthStore);

  protected readonly result = signal<PagedResult<TrackListItem> | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly status = signal<TrackStatus | ''>('');
  protected readonly genre = signal('');
  protected readonly artistId = signal<number | null>(null);
  protected readonly page = signal(1);

  protected readonly artists = signal<Artist[]>([]);
  protected readonly genres = signal<string[]>([]);
  protected readonly showAdd = signal(false);

  protected readonly statuses = TRACK_STATUSES;
  protected readonly formatDate = formatDate;
  protected readonly formatIsrc = formatIsrc;

  protected readonly hasFilters = computed(
    () => this.status() !== '' || this.genre() !== '' || this.artistId() !== null,
  );

  /** "Showing 1 to 20 of 47" — the range actually on screen, not the page number. */
  protected readonly range = computed(() => {
    const page = this.result();

    if (!page || page.totalCount === 0) {
      return null;
    }

    const from = (page.page - 1) * page.pageSize + 1;

    return { from, to: Math.min(from + page.items.length - 1, page.totalCount), of: page.totalCount };
  });

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.status.set((params.get('status') ?? '') as TrackStatus | '');
      this.genre.set(params.get('genre') ?? '');

      const artist = Number(params.get('artistId'));
      this.artistId.set(Number.isFinite(artist) && artist > 0 ? artist : null);

      const page = Number(params.get('page') ?? '1');
      this.page.set(Number.isFinite(page) && page > 0 ? page : 1);

      this.load();
    });

    this.loadReferenceData();
  }

  protected trackCount(count: number): string {
    return count === 0 ? 'Not submitted' : plural(count, 'DSP');
  }

  /** Any filter change returns to page 1: page 4 of a different result set is a dead end. */
  protected setFilter(key: 'status' | 'genre' | 'artistId', value: string): void {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { [key]: value || null, page: null },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    this.router.navigate([], { relativeTo: this.route, queryParams: {} });
  }

  protected goToPage(page: number): void {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { page: page > 1 ? page : null },
      queryParamsHandling: 'merge',
    });
  }

  protected onCreated(): void {
    this.showAdd.set(false);
    this.load();
    this.loadReferenceData();
  }

  private load(): void {
    this.loading.set(true);
    this.error.set(null);

    this.api
      .listTracks({
        status: this.status() || null,
        genre: this.genre() || null,
        artistId: this.artistId(),
        page: this.page(),
        pageSize: PAGE_SIZE,
      })
      .subscribe({
        next: (result) => {
          this.result.set(result);
          this.loading.set(false);
        },
        error: (failure: unknown) => {
          this.error.set(toApiError(failure));
          this.result.set(null);
          this.loading.set(false);
        },
      });
  }

  /**
   * Fills the two filter dropdowns.
   *
   * Artists come from their own endpoint. Genres have none — the column is a
   * free string server-side with no controlled vocabulary exposed — so the
   * distinct values are read off a single wide page of tracks. That is honest
   * for a catalogue this size and would need a real endpoint to survive growth.
   */
  private loadReferenceData(): void {
    this.api.listArtists(1, 100).subscribe({
      next: (page) => this.artists.set(page.items),
      error: () => this.artists.set([]),
    });

    this.api.listTracks({ page: 1, pageSize: 100 }).subscribe({
      next: (page) => {
        const distinct = [...new Set(page.items.map((track) => track.genre))].sort((a, b) =>
          a.localeCompare(b),
        );

        this.genres.set(distinct);
      },
      error: () => this.genres.set([]),
    });
  }
}
