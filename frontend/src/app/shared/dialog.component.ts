import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  inject,
  input,
  output,
} from '@angular/core';
import { IconComponent } from './icon.component';

/**
 * Modal shell: backdrop, panel, heading, close button.
 *
 * Keyboard behaviour is the part worth stating. Escape closes, focus moves into
 * the panel on open and Tab is trapped inside it — without the trap, tabbing
 * walks out of the dialog and into the page behind it, which for a screen
 * reader user means the dialog silently stops existing.
 */
@Component({
  selector: 'app-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IconComponent],
  template: `
    <div class="backdrop" (click)="closed.emit()"></div>

    <div class="panel" role="dialog" aria-modal="true" [attr.aria-label]="heading()">
      <header>
        <h2 class="headline-sm">{{ heading() }}</h2>
        <button type="button" class="btn btn-ghost" (click)="closed.emit()" aria-label="Close">
          <app-icon name="close" [size]="18" />
        </button>
      </header>

      <div class="content">
        <ng-content />
      </div>
    </div>
  `,
  styles: [
    `
      :host {
        position: fixed;
        inset: 0;
        z-index: 50;
        display: grid;
        place-items: center;
        padding: 24px;
      }

      .backdrop {
        position: absolute;
        inset: 0;
        background: rgb(0 0 0 / 0.65);
        backdrop-filter: blur(2px);
      }

      .panel {
        position: relative;
        width: min(460px, 100%);
        max-height: 100%;
        overflow-y: auto;
        background: var(--surface-hover);
        border: 1px solid var(--border-strong);
        border-radius: var(--r-card);
        box-shadow: 0 20px 50px rgb(0 0 0 / 0.5);
      }

      header {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 16px;
        padding: 18px 16px 18px 24px;
        border-bottom: 1px solid var(--border);
      }

      .content {
        padding: 24px;
      }
    `,
  ],
})
export class DialogComponent implements AfterViewInit {
  readonly heading = input.required<string>();
  readonly closed = output<void>();

  private readonly host = inject(ElementRef<HTMLElement>);

  ngAfterViewInit(): void {
    this.focusable()[0]?.focus();
  }

  @HostListener('document:keydown.escape')
  protected onEscape(): void {
    this.closed.emit();
  }

  @HostListener('keydown', ['$event'])
  protected onKeydown(event: KeyboardEvent): void {
    if (event.key !== 'Tab') {
      return;
    }

    const items = this.focusable();

    if (items.length === 0) {
      return;
    }

    const first = items[0];
    const last = items[items.length - 1];
    const active = document.activeElement;

    if (event.shiftKey && active === first) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && active === last) {
      event.preventDefault();
      first.focus();
    }
  }

  private focusable(): HTMLElement[] {
    const selector =
      'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

    return Array.from(
      (this.host.nativeElement as HTMLElement).querySelectorAll<HTMLElement>(selector),
    ).filter((element) => element.offsetParent !== null);
  }
}
