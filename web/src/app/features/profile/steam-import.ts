import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { RouterLink } from '@angular/router';
import { SteamService } from '../../core/api/steam.service';
import {
  applyProblemToForm,
  errorStatus,
  problemMessage,
  toProblemDetails,
} from '../../core/http/problem-details';
import type { SteamImportResult } from '../../core/models/api.models';

/** Remembers the last imported account so re-importing is one click. */
export const LAST_STEAM_PROFILE_KEY = 'nl.steam-profile';

export type SteamImportProblem =
  { kind: 'private' } | { kind: 'unavailable' } | { kind: 'other'; message: string };

const NOT_FOUND_MESSAGE = 'Não encontramos esse perfil na Steam. Confira o link, o nome ou o ID.';

/** Maps an import error to what the form shows. Field errors (400/404) go on the input. */
export function describeImportError(error: unknown): SteamImportProblem | null {
  const status = errorStatus(error);
  const problem = toProblemDetails(error);
  if (status === 409 && problem.code === 'steam_profile_private') return { kind: 'private' };
  if (status === 503) return { kind: 'unavailable' };
  if (status === 400 || status === 404) return null;
  return { kind: 'other', message: problemMessage(error) };
}

@Component({
  selector: 'nl-steam-import',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './steam-import.html',
  styleUrl: './steam-import.scss',
})
export class SteamImport {
  private readonly steam = inject(SteamService);

  /** Emits after a successful import so the page can refresh its stats. */
  readonly imported = output<SteamImportResult>();

  protected readonly form = inject(NonNullableFormBuilder).group({
    profile: [readLastProfile(), [Validators.required, Validators.maxLength(200)]],
  });
  protected readonly loading = signal(false);
  protected readonly result = signal<SteamImportResult | null>(null);
  protected readonly problem = signal<SteamImportProblem | null>(null);

  protected submit(): void {
    const control = this.form.controls.profile;
    const profile = control.value.trim();
    control.setValue(profile);
    if (this.form.invalid || this.loading()) {
      this.form.markAllAsTouched();
      return;
    }
    this.loading.set(true);
    this.problem.set(null);
    this.result.set(null);
    this.steam.importLibrary(profile).subscribe({
      next: (result) => {
        this.loading.set(false);
        this.result.set(result);
        rememberProfile(result.steamId);
        control.setValue(result.steamId);
        this.imported.emit(result);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        const described = describeImportError(error);
        if (described) {
          this.problem.set(described);
          return;
        }
        const unmatched = applyProblemToForm(this.form, error);
        if (unmatched.length || control.valid) {
          control.setErrors({
            server: errorStatus(error) === 404 ? NOT_FOUND_MESSAGE : problemMessage(error),
          });
          control.markAsTouched();
        }
      },
    });
  }
}

function readLastProfile(): string {
  try {
    return globalThis.localStorage?.getItem(LAST_STEAM_PROFILE_KEY) ?? '';
  } catch {
    return '';
  }
}

function rememberProfile(steamId: string): void {
  try {
    globalThis.localStorage?.setItem(LAST_STEAM_PROFILE_KEY, steamId);
  } catch {
    // storage may be unavailable (private mode); remembering is optional
  }
}
