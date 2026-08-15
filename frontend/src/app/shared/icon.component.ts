import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type IconName =
  | 'disc'
  | 'users'
  | 'globe'
  | 'profile'
  | 'plus'
  | 'search'
  | 'arrow-left'
  | 'info'
  | 'share'
  | 'check-circle'
  | 'clock'
  | 'x-circle'
  | 'alert'
  | 'note'
  | 'inbox'
  | 'logout'
  | 'chevron-left'
  | 'chevron-right'
  | 'close';

/**
 * Inline SVG icon set.
 *
 * The reference design pulls Material Symbols from a Google Fonts stylesheet.
 * These are hand-rolled equivalents so the app renders correctly offline with
 * no icon font to load, at DESIGN.md's 1.75px stroke with rounded caps.
 *
 * The shapes live in the template rather than in a string map bound through
 * innerHTML: Angular's HTML sanitiser strips SVG child elements, so the map
 * approach renders an empty box.
 */
@Component({
  selector: 'app-icon',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg
      [attr.width]="size()"
      [attr.height]="size()"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      stroke-width="1.75"
      stroke-linecap="round"
      stroke-linejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      @switch (name()) {
        @case ('disc') {
          <circle cx="12" cy="12" r="9" />
          <circle cx="12" cy="12" r="3" />
        }
        @case ('users') {
          <path d="M16 19v-1.5a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4V19" />
          <circle cx="9" cy="7" r="3.2" />
          <path d="M22 19v-1.5a4 4 0 0 0-3-3.87" />
          <path d="M16 4.13a4 4 0 0 1 0 7.75" />
        }
        @case ('globe') {
          <circle cx="12" cy="12" r="9" />
          <path d="M3 12h18" />
          <path d="M12 3a14 14 0 0 1 0 18a14 14 0 0 1 0-18z" />
        }
        @case ('profile') {
          <circle cx="12" cy="12" r="9" />
          <circle cx="12" cy="10" r="3" />
          <path d="M6.2 18.8a6.6 6.6 0 0 1 11.6 0" />
        }
        @case ('plus') {
          <path d="M12 5v14M5 12h14" />
        }
        @case ('search') {
          <circle cx="11" cy="11" r="7" />
          <path d="m20 20-3.5-3.5" />
        }
        @case ('arrow-left') {
          <path d="M19 12H5" />
          <path d="m12 19-7-7 7-7" />
        }
        @case ('info') {
          <circle cx="12" cy="12" r="9" />
          <path d="M12 16v-4" />
          <path d="M12 8h.01" />
        }
        @case ('share') {
          <circle cx="18" cy="5" r="2.5" />
          <circle cx="6" cy="12" r="2.5" />
          <circle cx="18" cy="19" r="2.5" />
          <path d="m8.2 10.8 7.6-4.4" />
          <path d="m8.2 13.2 7.6 4.4" />
        }
        @case ('check-circle') {
          <circle cx="12" cy="12" r="9" />
          <path d="m8.5 12 2.5 2.5 4.5-5" />
        }
        @case ('clock') {
          <circle cx="12" cy="12" r="9" />
          <path d="M12 7v5.2l3 1.8" />
        }
        @case ('x-circle') {
          <circle cx="12" cy="12" r="9" />
          <path d="m9.5 9.5 5 5" />
          <path d="m14.5 9.5-5 5" />
        }
        @case ('alert') {
          <path d="M12 4.5 2.8 20h18.4L12 4.5z" />
          <path d="M12 10v4" />
          <path d="M12 17h.01" />
        }
        @case ('note') {
          <path d="M9 18V5l10-2v13" />
          <circle cx="6.4" cy="18" r="2.6" />
          <circle cx="16.4" cy="16" r="2.6" />
        }
        @case ('inbox') {
          <path d="M3 12h5l1.5 3h5L16 12h5" />
          <path
            d="M4.6 6.4 3 12v6a1.5 1.5 0 0 0 1.5 1.5h15A1.5 1.5 0 0 0 21 18v-6l-1.6-5.6A1.5 1.5 0 0 0 18 5.4H6a1.5 1.5 0 0 0-1.4 1z"
          />
        }
        @case ('logout') {
          <path d="M15 17v2a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h7a2 2 0 0 1 2 2v2" />
          <path d="M20 12H9" />
          <path d="m17 9 3 3-3 3" />
        }
        @case ('chevron-left') {
          <path d="m14 6-6 6 6 6" />
        }
        @case ('chevron-right') {
          <path d="m10 6 6 6-6 6" />
        }
        @case ('close') {
          <path d="M6 6 18 18" />
          <path d="M18 6 6 18" />
        }
      }
    </svg>
  `,
  styles: [
    `
      :host {
        display: inline-flex;
        flex-shrink: 0;
      }
    `,
  ],
})
export class IconComponent {
  readonly name = input.required<IconName>();
  readonly size = input(20);
}
