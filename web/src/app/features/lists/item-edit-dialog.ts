import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import type { ListItem, ListItemStatus, UpdateListItemRequest } from '../../core/models/api.models';
import { LIST_ITEM_STATUSES, progressLabel, statusLabel } from '../../core/util/labels';
import { StarRatingInput } from '../../shared/components/star-rating-input/star-rating-input';

export interface ItemEditDialogData {
  item: ListItem;
}

/** Edits status, rating, progress and review of a list item. Closes with the PATCH body. */
@Component({
  selector: 'nl-item-edit-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    StarRatingInput,
  ],
  template: `
    <h2 mat-dialog-title>{{ data.item.title }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content class="nl-form">
        <mat-form-field>
          <mat-label>Status</mat-label>
          <mat-select formControlName="status">
            @for (status of statuses; track status) {
              <mat-option [value]="status">{{ label(status) }}</mat-option>
            }
          </mat-select>
        </mat-form-field>

        <div class="rating">
          <span id="nota-label">Sua nota</span>
          <nl-star-rating-input
            [value]="form.controls.rating.value"
            (valueChange)="form.controls.rating.setValue($event); form.markAsDirty()"
            label="Sua nota de 1 a 5 estrelas"
          />
        </div>

        @if (progressText) {
          <mat-form-field>
            <mat-label>{{ progressText }}</mat-label>
            <input
              matInput
              type="number"
              min="0"
              step="1"
              formControlName="progress"
              inputmode="numeric"
            />
            @if (form.controls.progress.hasError('min')) {
              <mat-error>O progresso não pode ser negativo.</mat-error>
            }
          </mat-form-field>
        }

        <mat-form-field>
          <mat-label>Resenha</mat-label>
          <textarea
            matInput
            formControlName="review"
            rows="5"
            maxlength="2000"
            placeholder="O que você achou?"
          ></textarea>
          <mat-hint align="end">{{ form.controls.review.value.length }}/2000</mat-hint>
          @if (form.controls.review.hasError('maxlength')) {
            <mat-error>A resenha pode ter até 2000 caracteres.</mat-error>
          }
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancelar</button>
        <button mat-flat-button type="submit">Salvar</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    form {
      min-width: min(460px, 82vw);
    }
    .rating {
      display: flex;
      align-items: center;
      justify-content: space-between;
      flex-wrap: wrap;
      gap: 8px;
      margin: 0 0 20px;
      color: var(--nl-muted);
    }
  `,
})
export class ItemEditDialog {
  protected readonly data = inject<ItemEditDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef =
    inject<MatDialogRef<ItemEditDialog, UpdateListItemRequest>>(MatDialogRef);

  protected readonly statuses = LIST_ITEM_STATUSES;
  protected readonly progressText = progressLabel(this.data.item.type);

  private readonly fb = inject(NonNullableFormBuilder);
  protected readonly form = this.fb.group({
    status: [this.data.item.status as ListItemStatus, Validators.required],
    rating: this.fb.control<number | null>(this.data.item.rating),
    progress: this.fb.control<number | null>(this.data.item.progress, Validators.min(0)),
    review: [this.data.item.review ?? '', Validators.maxLength(2000)],
  });

  protected label(status: ListItemStatus): string {
    return statusLabel(status, this.data.item.type);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const body: UpdateListItemRequest = {
      status: value.status,
      rating: value.rating,
      review: value.review.trim() || null,
    };
    if (this.progressText) {
      body.progress =
        value.progress == null || Number.isNaN(value.progress) ? null : Math.floor(value.progress);
    }
    this.dialogRef.close(body);
  }
}
