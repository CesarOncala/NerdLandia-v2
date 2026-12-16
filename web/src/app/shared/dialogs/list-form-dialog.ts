import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ListsService } from '../../core/api/lists.service';
import { applyProblemToForm, problemMessage } from '../../core/http/problem-details';
import type { UserListSummary } from '../../core/models/api.models';

export interface ListFormDialogData {
  list?: Pick<UserListSummary, 'id' | 'name' | 'description'>;
}

/** Create or rename a list. Closes with the saved `UserListSummary`. */
@Component({
  selector: 'nl-list-form-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    ReactiveFormsModule,
  ],
  template: `
    <h2 mat-dialog-title>{{ editing ? 'Editar lista' : 'Nova lista' }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content class="nl-form">
        <mat-form-field appearance="outline">
          <mat-label>Nome</mat-label>
          <input
            matInput
            formControlName="name"
            maxlength="60"
            cdkFocusInitial
            autocomplete="off"
          />
          <mat-hint align="end">{{ form.controls.name.value.length }}/60</mat-hint>
          @if (form.controls.name.hasError('required')) {
            <mat-error>Dê um nome para a lista.</mat-error>
          } @else if (form.controls.name.hasError('server')) {
            <mat-error>{{ form.controls.name.getError('server') }}</mat-error>
          }
        </mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Descrição (opcional)</mat-label>
          <textarea matInput formControlName="description" rows="3" maxlength="280"></textarea>
          <mat-hint align="end">{{ form.controls.description.value.length }}/280</mat-hint>
          @if (form.controls.description.hasError('server')) {
            <mat-error>{{ form.controls.description.getError('server') }}</mat-error>
          }
        </mat-form-field>
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancelar</button>
        <button mat-flat-button type="submit" [disabled]="saving()">
          {{ saving() ? 'Salvando…' : editing ? 'Salvar' : 'Criar lista' }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    form {
      min-width: min(420px, 80vw);
    }
    .error {
      color: #ff9aa6;
    }
  `,
})
export class ListFormDialog {
  private readonly data = inject<ListFormDialogData | null>(MAT_DIALOG_DATA, { optional: true });
  private readonly dialogRef = inject<MatDialogRef<ListFormDialog, UserListSummary>>(MatDialogRef);
  private readonly lists = inject(ListsService);

  protected readonly editing = !!this.data?.list;
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: [this.data?.list?.name ?? '', [Validators.required, Validators.maxLength(60)]],
    description: [this.data?.list?.description ?? '', [Validators.maxLength(280)]],
  });

  protected save(): void {
    const name = this.form.controls.name.value.trim();
    this.form.controls.name.setValue(name);
    if (this.form.invalid || !name) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.error.set(null);
    const body = { name, description: this.form.controls.description.value.trim() || null };
    const listId = this.data?.list?.id;
    const request = listId ? this.lists.update(listId, body) : this.lists.create(body);
    request.subscribe({
      next: (saved) => this.dialogRef.close(saved),
      error: (error: unknown) => {
        this.saving.set(false);
        const unmatched = applyProblemToForm(this.form, error);
        const hasFieldErrors =
          this.form.controls.name.hasError('server') ||
          this.form.controls.description.hasError('server');
        this.error.set(hasFieldErrors && unmatched.length === 0 ? null : problemMessage(error));
      },
    });
  }
}
