import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { Artist } from '../../core/api.types';
import { ApiError, toApiError } from '../../core/problem';
import { DialogComponent } from '../../shared/dialog.component';
import { ErrorNoticeComponent } from '../../shared/notice.component';

/**
 * Create a track (POST /api/tracks, Admin only).
 *
 * The validators here mirror CreateTrackRequestValidator exactly, including the
 * ISRC pattern. That duplication is intentional: the server stays the authority
 * and its 400 is rendered if these ever drift, but catching a malformed ISRC
 * before the round trip is the difference between a form that feels responsive
 * and one that feels broken.
 */
@Component({
  selector: 'app-add-track-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, DialogComponent, ErrorNoticeComponent],
  template: `
    <app-dialog heading="Add track" (closed)="closed.emit()">
      <form [formGroup]="form" (ngSubmit)="submit()" class="stack">
        <label class="field">
          <span class="label-sm">Title</span>
          <input class="input" formControlName="title" [class.invalid]="invalid('title')" />
          @if (invalid('title')) {
            <span class="field-error">A title is required, up to 200 characters.</span>
          }
        </label>

        <label class="field">
          <span class="label-sm">Artist</span>
          <select class="select" formControlName="artistId" [class.invalid]="invalid('artistId')">
            <option value="">Select an artist…</option>
            @for (artist of artists(); track artist.id) {
              <option [value]="artist.id">{{ artist.name }}</option>
            }
          </select>
          @if (invalid('artistId')) {
            <span class="field-error">Choose the artist this track belongs to.</span>
          }
        </label>

        <label class="field">
          <span class="label-sm">ISRC</span>
          <input
            class="input mono-input"
            formControlName="isrc"
            placeholder="USABC1234501"
            maxlength="12"
            [class.invalid]="invalid('isrc')"
          />
          @if (invalid('isrc')) {
            <span class="field-error">
              Twelve characters: two-letter country, three-character registrant, then seven
              alphanumerics. Letters must be upper case.
            </span>
          }
        </label>

        <div class="row">
          <label class="field">
            <span class="label-sm">Release date</span>
            <input
              class="input"
              type="date"
              formControlName="releaseDate"
              [class.invalid]="invalid('releaseDate')"
            />
            @if (invalid('releaseDate')) {
              <span class="field-error">A release date is required.</span>
            }
          </label>

          <label class="field">
            <span class="label-sm">Genre</span>
            <input
              class="input"
              formControlName="genre"
              list="genre-options"
              [class.invalid]="invalid('genre')"
            />
            <datalist id="genre-options">
              @for (option of genres(); track option) {
                <option [value]="option"></option>
              }
            </datalist>
            @if (invalid('genre')) {
              <span class="field-error">A genre is required.</span>
            }
          </label>
        </div>

        <app-error-notice [error]="error()" />

        <div class="actions">
          <button type="button" class="btn btn-secondary" (click)="closed.emit()" [disabled]="busy()">
            Cancel
          </button>
          <button type="submit" class="btn btn-primary" [disabled]="busy()">
            {{ busy() ? 'Creating…' : 'Create track' }}
          </button>
        </div>
      </form>
    </app-dialog>
  `,
  styles: [
    `
      .stack {
        display: flex;
        flex-direction: column;
        gap: 16px;
      }

      .row {
        display: grid;
        grid-template-columns: 1fr 1fr;
        gap: 16px;
      }

      .mono-input {
        font-family: var(--mono);
        letter-spacing: 0.06em;
        text-transform: uppercase;
      }

      .actions {
        display: flex;
        justify-content: flex-end;
        gap: 8px;
        margin-top: 4px;
      }

      @media (max-width: 480px) {
        .row {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class AddTrackDialogComponent {
  readonly closed = output<void>();
  readonly created = output<void>();

  private readonly api = inject(ApiService);
  private readonly fb = inject(FormBuilder);

  protected readonly artists = signal<Artist[]>([]);
  protected readonly genres = signal<string[]>([]);
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    artistId: ['', [Validators.required]],
    isrc: [
      '',
      [Validators.required, Validators.pattern(/^[A-Z]{2}[A-Z0-9]{3}[A-Z0-9]{7}$/)],
    ],
    releaseDate: ['', [Validators.required]],
    genre: ['', [Validators.required, Validators.maxLength(100)]],
  });

  constructor() {
    this.api.listArtists(1, 100).subscribe({
      next: (page) => this.artists.set(page.items),
      error: () => this.artists.set([]),
    });

    this.api.listTracks({ page: 1, pageSize: 100 }).subscribe({
      next: (page) =>
        this.genres.set([...new Set(page.items.map((t) => t.genre))].sort((a, b) => a.localeCompare(b))),
      error: () => this.genres.set([]),
    });
  }

  protected invalid(control: keyof typeof this.form.controls): boolean {
    const field = this.form.controls[control];

    return field.invalid && (field.touched || field.dirty);
  }

  protected submit(): void {
    // Uppercase first: the pattern requires capitals and typing an ISRC in
    // lower case is the obvious mistake, not a reason to reject the form.
    const isrc = this.form.controls.isrc.value.trim().toUpperCase();
    this.form.controls.isrc.setValue(isrc);

    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set(true);
    this.error.set(null);

    const value = this.form.getRawValue();

    this.api
      .createTrack({
        title: value.title.trim(),
        artistId: Number(value.artistId),
        isrc,
        // Sent with an explicit midnight so the value is unambiguous; the
        // date input gives back "2026-01-15" and nothing about a zone.
        releaseDate: `${value.releaseDate}T00:00:00`,
        genre: value.genre.trim(),
      })
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.created.emit();
        },
        error: (failure: unknown) => {
          this.error.set(toApiError(failure));
          this.busy.set(false);
        },
      });
  }
}
