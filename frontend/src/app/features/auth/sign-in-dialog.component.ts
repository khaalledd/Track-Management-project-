import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { AuthStore } from '../../core/auth.store';
import { ApiError, toApiError } from '../../core/problem';
import { DialogComponent } from '../../shared/dialog.component';
import { ErrorNoticeComponent } from '../../shared/notice.component';

/**
 * Sign-in.
 *
 * The two seeded accounts are printed on the form. That is a deliberate choice
 * for a demo application whose whole point is showing that the Admin policy is
 * enforced — a reviewer needs the Viewer credentials to see the 403 path, and
 * hunting through DatabaseSeeder.cs for them is friction with no security
 * benefit, since the seed file is in the same repository.
 */
@Component({
  selector: 'app-sign-in-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, DialogComponent, ErrorNoticeComponent],
  template: `
    <app-dialog heading="Sign in" (closed)="closed.emit()">
      <form (ngSubmit)="submit()">
        <div class="stack">
          <label class="field">
            <span class="label-sm">Email</span>
            <input
              class="input"
              type="email"
              name="email"
              autocomplete="username"
              required
              [(ngModel)]="email"
              [disabled]="busy()"
            />
          </label>

          <label class="field">
            <span class="label-sm">Password</span>
            <input
              class="input"
              type="password"
              name="password"
              autocomplete="current-password"
              required
              [(ngModel)]="password"
              [disabled]="busy()"
            />
          </label>

          <app-error-notice [error]="error()" />

          <button type="submit" class="btn btn-primary" [disabled]="busy()">
            {{ busy() ? 'Signing in…' : 'Sign in' }}
          </button>
        </div>
      </form>

      <div class="demo">
        <p class="label-sm">Seeded accounts</p>

        <button type="button" class="account" (click)="use('admin@musicdistribution.local', 'Admin#2026')">
          <span class="who">Admin</span>
          <span class="muted mono">admin&#64;musicdistribution.local / Admin#2026</span>
          <span class="muted note">Can create, distribute and change status.</span>
        </button>

        <button type="button" class="account" (click)="use('viewer@musicdistribution.local', 'Viewer#2026')">
          <span class="who">Viewer</span>
          <span class="muted mono">viewer&#64;musicdistribution.local / Viewer#2026</span>
          <span class="muted note">Reads fine, refused every write with a 403.</span>
        </button>
      </div>
    </app-dialog>
  `,
  styles: [
    `
      .stack {
        display: flex;
        flex-direction: column;
        gap: 16px;
      }

      .demo {
        margin-top: 24px;
        padding-top: 20px;
        border-top: 1px solid var(--border);
        display: flex;
        flex-direction: column;
        gap: 8px;
      }

      .account {
        display: grid;
        gap: 3px;
        text-align: left;
        padding: 10px 12px;
        background: var(--bg);
        border: 1px solid var(--border);
        border-radius: var(--r-input);
        color: var(--text);
        font-family: inherit;
        cursor: pointer;
        transition: border-color 0.15s ease;
      }

      .account:hover {
        border-color: var(--primary);
      }

      .who {
        font-size: 13px;
        font-weight: 600;
      }

      .note {
        font-size: 12px;
        line-height: 16px;
      }
    `,
  ],
})
export class SignInDialogComponent {
  readonly closed = output<void>();

  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthStore);

  protected email = '';
  protected password = '';
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected use(email: string, password: string): void {
    this.email = email;
    this.password = password;
  }

  protected submit(): void {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);

    this.api.login(this.email.trim(), this.password).subscribe({
      next: (response) => {
        this.auth.signIn(response);
        this.busy.set(false);
        this.closed.emit();
      },
      error: (failure: unknown) => {
        this.error.set(toApiError(failure));
        this.busy.set(false);
      },
    });
  }
}
