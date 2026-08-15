import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { Artist } from '../../core/api.types';
import { ApiError, toApiError } from '../../core/problem';
import { EmptyStateComponent, ErrorNoticeComponent } from '../../shared/notice.component';

/**
 * The roster.
 *
 * Each artist links through to the catalogue filtered to them, which is the
 * only navigation the API supports from here — there is no per-artist endpoint
 * beyond the record itself, and GET /api/tracks already takes an artistId.
 */
@Component({
  selector: 'app-artist-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, ErrorNoticeComponent, EmptyStateComponent],
  template: `
    <header class="page-head">
      <h1 class="headline-md">Artists</h1>
      <p class="muted">Everyone with a track in the catalogue.</p>
    </header>

    <app-error-notice [error]="error()" />

    @if (loading()) {
      <div class="grid">
        @for (n of [1, 2, 3, 4]; track n) {
          <div class="card card-pad">
            <div class="skeleton" style="height: 18px; width: 55%"></div>
            <div class="skeleton" style="height: 12px; width: 75%; margin-top: 12px"></div>
          </div>
        }
      </div>
    } @else if (artists().length === 0 && !error()) {
      <div class="card">
        <app-empty-state title="No artists yet" hint="Create one through the API to see it here." />
      </div>
    } @else {
      <div class="grid">
        @for (artist of artists(); track artist.id) {
          <a class="card card-pad artist" [routerLink]="['/tracks']" [queryParams]="{ artistId: artist.id }">
            <span class="avatar" aria-hidden="true">{{ initials(artist.name) }}</span>
            <span class="who">
              <span class="name">{{ artist.name }}</span>
              <span class="muted email">{{ artist.email }}</span>
              <span class="country">{{ artist.country }}</span>
            </span>
          </a>
        }
      </div>
    }
  `,
  styles: [
    `
      .page-head {
        margin-bottom: var(--lg);
        display: flex;
        flex-direction: column;
        gap: 4px;
      }

      .grid {
        display: grid;
        grid-template-columns: repeat(auto-fill, minmax(260px, 1fr));
        gap: var(--md);
      }

      .artist {
        display: flex;
        align-items: center;
        gap: 14px;
        transition:
          background-color 0.15s ease,
          border-color 0.15s ease;
      }

      .artist:hover {
        background: var(--surface-hover);
        border-color: var(--border-strong);
      }

      .avatar {
        display: grid;
        place-items: center;
        width: 44px;
        height: 44px;
        border-radius: var(--r-full);
        background: color-mix(in srgb, var(--primary) 20%, transparent);
        color: var(--primary-tint);
        font-size: 14px;
        font-weight: 600;
        flex-shrink: 0;
      }

      .who {
        display: flex;
        flex-direction: column;
        gap: 3px;
        min-width: 0;
      }

      .name {
        font-size: 15px;
        font-weight: 600;
      }

      .email {
        font-size: 12px;
        overflow: hidden;
        text-overflow: ellipsis;
      }

      .country {
        font-size: 11px;
        font-weight: 600;
        letter-spacing: 0.05em;
        text-transform: uppercase;
        color: var(--text-muted);
      }
    `,
  ],
})
export class ArtistListComponent {
  private readonly api = inject(ApiService);

  protected readonly artists = signal<Artist[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<ApiError | null>(null);

  constructor() {
    this.api.listArtists(1, 100).subscribe({
      next: (page) => {
        this.artists.set(page.items);
        this.loading.set(false);
      },
      error: (failure: unknown) => {
        this.error.set(toApiError(failure));
        this.loading.set(false);
      },
    });
  }

  protected initials(name: string): string {
    return name
      .split(/\s+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? '')
      .join('');
  }
}
