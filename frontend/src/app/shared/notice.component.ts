import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ApiError } from '../core/problem';
import { IconComponent } from './icon.component';

/**
 * How a failed request looks.
 *
 * The API's problem+json carries a title, a detail sentence and a traceId. The
 * traceId is shown but de-emphasised: it is worthless to the person reading the
 * screen and essential to whoever reads the logs, so it belongs on the page in
 * small type rather than in a console the user will never open.
 */
@Component({
  selector: 'app-error-notice',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IconComponent],
  template: `
    @if (error(); as e) {
      <div class="notice" role="alert">
        <app-icon name="alert" [size]="18" />

        <div class="body">
          <p class="title">{{ e.title }}</p>
          <p class="detail">{{ e.detail }}</p>

          @if (e.fieldErrors) {
            <ul class="fields">
              @for (entry of fieldList(e); track entry.field) {
                <li><strong>{{ entry.field }}</strong> {{ entry.messages.join(' ') }}</li>
              }
            </ul>
          }

          @if (e.traceId) {
            <p class="trace mono">trace {{ e.traceId }}</p>
          }
        </div>
      </div>
    }
  `,
  styles: [
    `
      .notice {
        display: flex;
        gap: 12px;
        padding: 14px 16px;
        border-radius: var(--r-card);
        background: color-mix(in srgb, var(--danger) 8%, var(--surface));
        border: 1px solid color-mix(in srgb, var(--danger) 30%, transparent);
        color: var(--danger);
      }

      .body {
        display: flex;
        flex-direction: column;
        gap: 4px;
        min-width: 0;
      }

      .title {
        font-weight: 600;
        font-size: 14px;
        line-height: 20px;
      }

      .detail {
        color: var(--text-variant);
        font-size: 13px;
        line-height: 19px;
      }

      .fields {
        margin: 2px 0 0;
        padding-left: 16px;
        color: var(--text-variant);
        font-size: 13px;
        line-height: 19px;
      }

      .fields strong {
        color: var(--danger);
        font-weight: 600;
      }

      .trace {
        color: var(--text-muted);
        margin-top: 2px;
        overflow-wrap: anywhere;
      }
    `,
  ],
})
export class ErrorNoticeComponent {
  readonly error = input<ApiError | null>(null);

  protected fieldList(e: ApiError) {
    return Object.entries(e.fieldErrors ?? {}).map(([field, messages]) => ({
      field,
      messages,
    }));
  }
}

/** Centred message for "nothing here", per DESIGN.md: thin icon, muted text. */
@Component({
  selector: 'app-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IconComponent],
  template: `
    <div class="empty">
      <app-icon [name]="icon()" [size]="30" />
      <p class="title">{{ title() }}</p>
      @if (hint()) {
        <p class="hint">{{ hint() }}</p>
      }
      <ng-content />
    </div>
  `,
  styles: [
    `
      .empty {
        display: flex;
        flex-direction: column;
        align-items: center;
        gap: 8px;
        padding: 56px 24px;
        color: var(--text-muted);
        text-align: center;
      }

      .title {
        color: var(--text-variant);
        font-size: 15px;
        font-weight: 500;
      }

      .hint {
        font-size: 13px;
        max-width: 46ch;
        line-height: 19px;
      }
    `,
  ],
})
export class EmptyStateComponent {
  readonly title = input.required<string>();
  readonly hint = input<string>('');
  readonly icon = input<'inbox' | 'search' | 'share' | 'note'>('inbox');
}
