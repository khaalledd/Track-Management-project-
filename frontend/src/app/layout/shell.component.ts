import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthStore } from '../core/auth.store';
import { SignInDialogComponent } from '../features/auth/sign-in-dialog.component';
import { IconComponent } from '../shared/icon.component';

/**
 * The application frame: a fixed 240px rail and the routed content beside it.
 *
 * Below 900px the rail becomes a horizontal bar above the content rather than a
 * drawer. There are only three destinations, so a drawer would add a tap and a
 * focus trap to save nothing.
 */
@Component({
  selector: 'app-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    IconComponent,
    SignInDialogComponent,
  ],
  template: `
    <a class="skip" href="#main">Skip to content</a>

    <nav class="rail" aria-label="Main">
      <div class="brand">
        <span class="logo" aria-hidden="true"><app-icon name="disc" [size]="20" /></span>
        <span class="brand-text">
          <span class="brand-name">Music Distribution</span>
          <span class="brand-sub">MANAGEMENT SUITE</span>
        </span>
      </div>

      <ul class="nav">
        <li>
          <a routerLink="/tracks" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: false }">
            <app-icon name="disc" [size]="19" /> Tracks
          </a>
        </li>
        <li>
          <a routerLink="/artists" routerLinkActive="active">
            <app-icon name="users" [size]="19" /> Artists
          </a>
        </li>
        <li>
          <a routerLink="/dsps" routerLinkActive="active">
            <app-icon name="globe" [size]="19" /> DSPs
          </a>
        </li>
      </ul>

      <div class="foot">
        @if (auth.session(); as session) {
          <div class="me">
            <app-icon name="profile" [size]="22" />
            <span class="me-text">
              <span class="me-email">{{ session.email }}</span>
              <span class="me-role" [class.admin]="auth.isAdmin()">{{ session.role }}</span>
            </span>
          </div>
          <button type="button" class="btn btn-secondary btn-sm sign-out" (click)="auth.signOut()">
            <app-icon name="logout" [size]="16" /> Sign out
          </button>
        } @else {
          <button type="button" class="signin" (click)="showSignIn.set(true)">
            <app-icon name="profile" [size]="22" />
            <span class="me-text">
              <span class="me-email">Sign in</span>
              <span class="me-role">Browsing anonymously</span>
            </span>
          </button>
        }
      </div>
    </nav>

    <main id="main">
      <router-outlet />
    </main>

    @if (showSignIn()) {
      <app-sign-in-dialog (closed)="showSignIn.set(false)" />
    }
  `,
  styles: [
    `
      :host {
        display: block;
        min-height: 100vh;
        padding-left: var(--sidebar-w);
      }

      .skip {
        position: absolute;
        left: -9999px;
        top: 8px;
        z-index: 100;
        padding: 8px 14px;
        background: var(--primary);
        color: var(--on-primary);
        border-radius: var(--r-badge);
      }

      .skip:focus {
        left: 8px;
      }

      .rail {
        position: fixed;
        left: 0;
        top: 0;
        bottom: 0;
        width: var(--sidebar-w);
        background: var(--sidebar);
        border-right: 1px solid var(--outline-variant);
        display: flex;
        flex-direction: column;
        padding: var(--lg) 0;
        z-index: 20;
      }

      .brand {
        display: flex;
        align-items: center;
        gap: 12px;
        padding: 0 var(--md) var(--lg);
      }

      .logo {
        display: grid;
        place-items: center;
        width: 34px;
        height: 34px;
        border-radius: 8px;
        background: color-mix(in srgb, var(--primary) 22%, transparent);
        color: var(--primary-tint);
        flex-shrink: 0;
      }

      .brand-text {
        display: flex;
        flex-direction: column;
        min-width: 0;
      }

      .brand-name {
        font-size: 15px;
        font-weight: 700;
        line-height: 19px;
        letter-spacing: -0.01em;
      }

      .brand-sub {
        font-size: 9px;
        font-weight: 600;
        letter-spacing: 0.12em;
        color: var(--text-muted);
      }

      .nav {
        list-style: none;
        margin: 0;
        padding: 0 12px;
        display: flex;
        flex-direction: column;
        gap: 2px;
      }

      .nav a {
        display: flex;
        align-items: center;
        gap: 12px;
        padding: 10px 12px;
        border-radius: var(--r-badge);
        color: var(--text-variant);
        font-size: 14px;
        font-weight: 500;
        border-left: 2px solid transparent;
        transition:
          background-color 0.15s ease,
          color 0.15s ease;
      }

      .nav a:hover {
        background: color-mix(in srgb, white 4%, transparent);
        color: var(--text);
      }

      /* Active state per DESIGN.md: violet left border plus a low-opacity tint. */
      .nav a.active {
        background: color-mix(in srgb, var(--primary) 14%, transparent);
        border-left-color: var(--primary);
        color: #fff;
      }

      .foot {
        margin-top: auto;
        padding: var(--md) 12px 0;
        border-top: 1px solid var(--outline-variant);
        display: flex;
        flex-direction: column;
        gap: 10px;
      }

      .me,
      .signin {
        display: flex;
        align-items: center;
        gap: 10px;
        width: 100%;
        padding: 8px 10px;
        border-radius: var(--r-badge);
        color: var(--text-variant);
        background: transparent;
        border: none;
        font-family: inherit;
        text-align: left;
      }

      .signin {
        cursor: pointer;
      }

      .signin:hover {
        background: color-mix(in srgb, white 5%, transparent);
        color: var(--text);
      }

      .me-text {
        display: flex;
        flex-direction: column;
        min-width: 0;
      }

      .me-email {
        font-size: 13px;
        font-weight: 500;
        color: var(--text);
        overflow: hidden;
        text-overflow: ellipsis;
        white-space: nowrap;
      }

      .me-role {
        font-size: 11px;
        color: var(--text-muted);
      }

      .me-role.admin {
        color: var(--primary-tint);
        font-weight: 600;
      }

      .sign-out {
        justify-content: center;
      }

      main {
        padding: var(--gutter);
        max-width: 1400px;
        margin: 0 auto;
      }

      @media (max-width: 900px) {
        :host {
          padding-left: 0;
        }

        .rail {
          position: static;
          width: auto;
          flex-direction: row;
          align-items: center;
          flex-wrap: wrap;
          gap: 8px;
          padding: 12px var(--md);
          border-right: none;
          border-bottom: 1px solid var(--outline-variant);
        }

        .brand {
          padding: 0;
          margin-right: auto;
        }

        .nav {
          flex-direction: row;
          padding: 0;
        }

        .nav a {
          border-left: none;
          border-bottom: 2px solid transparent;
        }

        .nav a.active {
          border-left-color: transparent;
          border-bottom-color: var(--primary);
        }

        .foot {
          margin-top: 0;
          border-top: none;
          padding: 0;
          flex-direction: row;
          align-items: center;
          width: 100%;
        }

        .me,
        .signin {
          width: auto;
        }

        main {
          padding: var(--md);
        }
      }
    `,
  ],
})
export class ShellComponent {
  protected readonly auth = inject(AuthStore);
  protected readonly showSignIn = signal(false);
}
