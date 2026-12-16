import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';

/**
 * Editable 1-5 star rating. Each star is a real button (Tab/Enter/Space), clicking the
 * current value clears it. Controlled: it only shows `value` and emits `valueChange`
 * (so `[(value)]` works and a parent can roll back a failed save).
 */
@Component({
  selector: 'nl-star-rating-input',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="group" role="group" [attr.aria-label]="label()" (mouseleave)="hover.set(null)">
      @for (star of stars; track star) {
        <button
          type="button"
          class="star"
          [class.on]="star <= display()"
          [attr.aria-label]="star === 1 ? '1 estrela' : star + ' estrelas'"
          [attr.aria-pressed]="value() === star"
          [disabled]="disabled()"
          (mouseenter)="hover.set(star)"
          (focus)="hover.set(star)"
          (blur)="hover.set(null)"
          (click)="select(star)"
        >
          <span class="material-symbols-rounded" aria-hidden="true">star</span>
        </button>
      }
      @if (value() && !disabled()) {
        <button type="button" class="clear" (click)="valueChange.emit(null)">Limpar</button>
      }
    </div>
  `,
  styles: `
    .group {
      display: inline-flex;
      align-items: center;
      gap: 2px;
    }
    .star {
      border: 0;
      background: none;
      padding: 2px;
      cursor: pointer;
      color: rgb(255 255 255 / 25%);
      border-radius: 6px;
      line-height: 0;
      transition:
        transform 0.15s var(--nl-ease),
        color 0.15s;
      span {
        font-size: var(--nl-star-size, 28px);
        font-variation-settings: 'FILL' 1;
      }
      &.on {
        color: var(--nl-star);
      }
      &:hover:not(:disabled) {
        transform: scale(1.12);
      }
      &:disabled {
        cursor: default;
      }
    }
    .clear {
      margin-left: 8px;
      border: 0;
      background: none;
      color: var(--nl-muted);
      cursor: pointer;
      font: inherit;
      font-size: 0.85rem;
      text-decoration: underline;
    }
  `,
})
export class StarRatingInput {
  readonly value = input<number | null>(null);
  readonly valueChange = output<number | null>();
  readonly disabled = input(false);
  readonly label = input('Sua nota');

  protected readonly stars = [1, 2, 3, 4, 5];
  protected readonly hover = signal<number | null>(null);
  protected readonly display = computed(() => this.hover() ?? this.value() ?? 0);

  protected select(star: number): void {
    this.valueChange.emit(this.value() === star ? null : star);
  }
}
