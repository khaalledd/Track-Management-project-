import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { Dsp, TrackDetail, TrackStatus } from '../../core/api.types';
import { AuthStore } from '../../core/auth.store';
import { formatDate, formatIsrc } from '../../core/format';
import { ApiError, toApiError } from '../../core/problem';
import { ArtworkComponent } from '../../shared/artwork.component';
import { DspMarkComponent } from '../../shared/dsp-mark.component';
import { IconComponent } from '../../shared/icon.component';
import { EmptyStateComponent, ErrorNoticeComponent } from '../../shared/notice.component';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

/** A status the domain will accept from here, with the label to put on the button. */
interface Transition {
  to: TrackStatus;
  label: string;
}

@Component({
  selector: 'app-track-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    ArtworkComponent,
    StatusBadgeComponent,
    DspMarkComponent,
    IconComponent,
    ErrorNoticeComponent,
    EmptyStateComponent,
  ],
  templateUrl: './track-detail.component.html',
  styleUrl: './track-detail.component.css',
})
export class TrackDetailComponent {
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);

  protected readonly auth = inject(AuthStore);

  protected readonly track = signal<TrackDetail | null>(null);
  protected readonly dsps = signal<Dsp[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly actionError = signal<ApiError | null>(null);
  protected readonly busy = signal(false);
  protected readonly selected = signal<Set<number>>(new Set());

  protected readonly formatDate = formatDate;
  protected readonly formatIsrc = formatIsrc;

  /** Deliveries that count as "reached somebody" — the same test the domain uses. */
  protected readonly liveCount = computed(
    () => this.track()?.distributions.filter((d) => d.status === 'Live').length ?? 0,
  );

  protected readonly deliveredDspIds = computed(
    () => new Set(this.track()?.distributions.map((d) => d.dspId) ?? []),
  );

  /** A DSP can only be delivered to once, so the ones already sent are removed. */
  protected readonly availableDsps = computed(() =>
    this.dsps().filter((dsp) => !this.deliveredDspIds().has(dsp.id)),
  );

  /**
   * What the domain will actually accept, mirroring Track.UpdateStatus.
   *
   * Offering a transition the server is going to refuse is worse than not
   * offering it: the user learns the rule only by tripping over a 409. The
   * server stays the authority — its DomainException still renders — but the
   * button is only shown when it should work.
   */
  protected readonly transitions = computed<Transition[]>(() => {
    const track = this.track();

    if (!track) {
      return [];
    }

    switch (track.status) {
      case 'Draft':
        // Draft cannot jump straight to Distributed.
        return [{ to: 'Submitted', label: 'Mark as submitted' }];

      case 'Submitted':
        return this.hasDeliverableDistribution()
          ? [{ to: 'Distributed', label: 'Mark as distributed' }]
          : [];

      // Distributed is terminal: the domain refuses to move off it.
      case 'Distributed':
      default:
        return [];
    }
  });

  /** Why the status panel is empty, when it is. */
  protected readonly statusHint = computed(() => {
    const track = this.track();

    if (!track) {
      return '';
    }

    if (track.status === 'Distributed') {
      return 'Distributed is final — the domain does not allow a track to move off it.';
    }

    if (track.status === 'Submitted' && !this.hasDeliverableDistribution()) {
      return (
        'This track needs at least one pending or live delivery before it can be ' +
        'marked as distributed. Send it to a DSP first.'
      );
    }

    return '';
  });

  constructor() {
    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      const id = Number(params.get('id'));

      this.load(id);
    });

    this.api.listDsps().subscribe({
      next: (dsps) => this.dsps.set(dsps),
      error: () => this.dsps.set([]),
    });
  }

  protected toggleDsp(id: number): void {
    const next = new Set(this.selected());

    if (next.has(id)) {
      next.delete(id);
    } else {
      next.add(id);
    }

    this.selected.set(next);
  }

  protected distribute(): void {
    const track = this.track();
    const ids = [...this.selected()];

    if (!track || ids.length === 0) {
      return;
    }

    this.run(this.api.distribute(track.id, ids));
  }

  protected changeStatus(status: TrackStatus): void {
    const track = this.track();

    if (!track) {
      return;
    }

    this.run(this.api.updateStatus(track.id, status));
  }

  private hasDeliverableDistribution(): boolean {
    return (
      this.track()?.distributions.some((d) => d.status === 'Pending' || d.status === 'Live') ?? false
    );
  }

  private load(id: number): void {
    this.loading.set(true);
    this.error.set(null);
    this.actionError.set(null);

    this.api.getTrack(id).subscribe({
      next: (track) => {
        this.track.set(track);
        this.selected.set(new Set());
        this.loading.set(false);
      },
      error: (failure: unknown) => {
        this.error.set(toApiError(failure));
        this.track.set(null);
        this.loading.set(false);
      },
    });
  }

  /** Every write returns the refreshed track, so the screen never guesses the new state. */
  private run(request: Observable<TrackDetail>): void {
    this.busy.set(true);
    this.actionError.set(null);

    request.subscribe({
      next: (track: TrackDetail) => {
        this.track.set(track);
        this.selected.set(new Set());
        this.busy.set(false);
      },
      error: (failure: unknown) => {
        this.actionError.set(toApiError(failure));
        this.busy.set(false);
      },
    });
  }
}
