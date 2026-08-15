import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { DistributionStatus, TrackStatus } from '../core/api.types';
import { IconComponent, IconName } from './icon.component';

type AnyStatus = TrackStatus | DistributionStatus;

interface Style {
  color: string;
  icon: IconName;
}

/**
 * The pill used for both a track's lifecycle status and a single delivery's
 * status. They share a vocabulary of colours deliberately: "Distributed" and
 * "Live" mean the same kind of good news at two different scopes.
 *
 * Every badge carries an icon and a word, never colour alone — the palette puts
 * amber and emerald next to each other in the same table, which is exactly the
 * pairing that disappears for a red-green colourblind reader.
 */
@Component({
  selector: 'app-status-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IconComponent],
  template: `
    <span class="badge" [style.--c]="style().color">
      <app-icon [name]="style().icon" [size]="13" />
      <span>{{ status() }}</span>
    </span>
  `,
  styles: [
    `
      .badge {
        display: inline-flex;
        align-items: center;
        gap: 5px;
        padding: 3px 9px 3px 7px;
        border-radius: var(--r-badge);
        background: color-mix(in srgb, var(--c) 12%, transparent);
        border: 1px solid color-mix(in srgb, var(--c) 25%, transparent);
        color: var(--c);
        font-size: 11px;
        line-height: 14px;
        font-weight: 600;
        letter-spacing: 0.03em;
        white-space: nowrap;
      }
    `,
  ],
})
export class StatusBadgeComponent {
  readonly status = input.required<AnyStatus>();

  protected readonly style = computed<Style>(() => STYLES[this.status()] ?? FALLBACK);
}

const FALLBACK: Style = { color: 'var(--status-draft)', icon: 'info' };

const STYLES: Record<AnyStatus, Style> = {
  Draft: { color: 'var(--status-draft)', icon: 'note' },
  Submitted: { color: 'var(--status-pending)', icon: 'clock' },
  Distributed: { color: 'var(--status-live)', icon: 'check-circle' },
  Pending: { color: 'var(--status-pending)', icon: 'clock' },
  Live: { color: 'var(--status-live)', icon: 'check-circle' },
  Rejected: { color: 'var(--status-rejected)', icon: 'x-circle' },
};
