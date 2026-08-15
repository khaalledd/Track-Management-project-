import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { artworkGradient } from '../core/format';
import { IconComponent } from './icon.component';

/**
 * Stand-in cover art.
 *
 * The domain has no artwork — no image column, no upload, nothing. Rather than
 * point at a placeholder service (which would make the app depend on the
 * network to look finished) each track gets a gradient derived from its ISRC,
 * so the same track always renders the same square and a list of them reads as
 * a set of distinct records.
 */
@Component({
  selector: 'app-artwork',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IconComponent],
  template: `
    <div class="art" [style.background]="gradient()" [style.--s.px]="size()">
      <app-icon name="note" [size]="iconSize()" />
    </div>
  `,
  styles: [
    `
      .art {
        width: var(--s);
        height: var(--s);
        border-radius: 6px;
        display: grid;
        place-items: center;
        color: rgb(255 255 255 / 0.55);
        box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.08);
        flex-shrink: 0;
      }
    `,
  ],
})
export class ArtworkComponent {
  /** Anything stable and unique per track. The ISRC is both. */
  readonly seed = input.required<string>();
  readonly size = input(40);

  protected readonly gradient = computed(() => artworkGradient(this.seed()));

  protected readonly iconSize = computed(() => Math.max(12, Math.round(this.size() * 0.3)));
}
