import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/**
 * A small brand mark per DSP.
 *
 * Drawn rather than fetched, for the same reason as the artwork: no network
 * dependency. Brand colours are the ones the reference design used. Any DSP the
 * seed data does not cover falls back to a neutral disc, so adding a DSP
 * server-side does not leave a hole in the UI.
 */
@Component({
  selector: 'app-dsp-mark',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="mark" [style.--c]="brand().color" [style.--s.px]="size()">
      <svg viewBox="0 0 24 24" [attr.width]="size()" [attr.height]="size()" aria-hidden="true">
        @switch (brand().shape) {
          @case ('spotify') {
            <circle cx="12" cy="12" r="11" fill="currentColor" />
            <g fill="none" stroke="#0a0a0a" stroke-width="1.9" stroke-linecap="round">
              <path d="M6.6 9.1c3.6-1 7.4-.7 10.7.9" />
              <path d="M7.4 12.6c2.9-.8 6-.5 8.7.8" />
              <path d="M8.2 16c2.3-.6 4.7-.4 6.8.7" />
            </g>
          }
          @case ('apple') {
            <circle cx="12" cy="12" r="11" fill="currentColor" />
            <path
              d="M14.8 6.4 10 7.5v6.9a2 2 0 1 0 1.5 1.9V9.4l3.3-.8z"
              fill="#0a0a0a"
            />
          }
          @case ('youtube') {
            <rect x="1" y="4.5" width="22" height="15" rx="4.2" fill="currentColor" />
            <path d="M10 8.8v6.4l5.4-3.2z" fill="#0a0a0a" />
          }
          @default {
            <circle cx="12" cy="12" r="11" fill="currentColor" />
            <circle cx="12" cy="12" r="3" fill="#0a0a0a" />
          }
        }
      </svg>
    </span>
  `,
  styles: [
    `
      .mark {
        display: inline-flex;
        color: var(--c);
        width: var(--s);
        height: var(--s);
      }
    `,
  ],
})
export class DspMarkComponent {
  readonly name = input.required<string>();
  readonly size = input(20);

  protected readonly brand = computed(() => {
    const key = this.name().toLowerCase();

    if (key.includes('spotify')) {
      return { shape: 'spotify' as const, color: '#1DB954' };
    }

    if (key.includes('apple')) {
      return { shape: 'apple' as const, color: '#FA243C' };
    }

    if (key.includes('youtube')) {
      return { shape: 'youtube' as const, color: '#FF0000' };
    }

    return { shape: 'generic' as const, color: 'var(--text-muted)' };
  });
}
