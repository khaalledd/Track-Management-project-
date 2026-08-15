import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ApiService } from '../../core/api.service';
import { Dsp } from '../../core/api.types';
import { ApiError, toApiError } from '../../core/problem';
import { DspMarkComponent } from '../../shared/dsp-mark.component';
import { EmptyStateComponent, ErrorNoticeComponent } from '../../shared/notice.component';

/**
 * The delivery targets.
 *
 * GET /api/dsps returns id and name only — there is no per-DSP detail, no
 * status, and no delivery counts — so this page stays a reference list rather
 * than pretending to be a dashboard.
 */
@Component({
  selector: 'app-dsp-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DspMarkComponent, ErrorNoticeComponent, EmptyStateComponent],
  template: `
    <header class="page-head">
      <h1 class="headline-md">DSPs</h1>
      <p class="muted">Digital service providers a track can be delivered to.</p>
    </header>

    <app-error-notice [error]="error()" />

    @if (loading()) {
      <div class="grid">
        @for (n of [1, 2, 3]; track n) {
          <div class="card card-pad">
            <div class="skeleton" style="height: 40px; width: 40px; border-radius: 50%"></div>
            <div class="skeleton" style="height: 14px; width: 60%; margin-top: 14px"></div>
          </div>
        }
      </div>
    } @else if (dsps().length === 0 && !error()) {
      <div class="card">
        <app-empty-state icon="share" title="No DSPs configured" />
      </div>
    } @else {
      <div class="grid">
        @for (dsp of dsps(); track dsp.id) {
          <div class="card card-pad dsp">
            <app-dsp-mark [name]="dsp.name" [size]="40" />
            <div>
              <p class="name">{{ dsp.name }}</p>
              <p class="muted id">Delivery target #{{ dsp.id }}</p>
            </div>
          </div>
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
        grid-template-columns: repeat(auto-fill, minmax(240px, 1fr));
        gap: var(--md);
      }

      .dsp {
        display: flex;
        align-items: center;
        gap: 16px;
      }

      .name {
        font-size: 15px;
        font-weight: 600;
      }

      .id {
        font-size: 12px;
        margin-top: 2px;
      }
    `,
  ],
})
export class DspListComponent {
  private readonly api = inject(ApiService);

  protected readonly dsps = signal<Dsp[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<ApiError | null>(null);

  constructor() {
    this.api.listDsps().subscribe({
      next: (dsps) => {
        this.dsps.set(dsps);
        this.loading.set(false);
      },
      error: (failure: unknown) => {
        this.error.set(toApiError(failure));
        this.loading.set(false);
      },
    });
  }
}
