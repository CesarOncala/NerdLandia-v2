import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { formatScore, starFills } from '../../../core/util/rating';

/** Read-only stars. `value` is 0-5 (halves allowed). */
@Component({
  selector: 'nl-rating-stars',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="stars" role="img" [attr.aria-label]="label()">
      @for (fill of fills(); track $index) {
        <span class="material-symbols-rounded star" [class]="fill" aria-hidden="true">{{
          fill === 'half' ? 'star_half' : 'star'
        }}</span>
      }
    </span>
  `,
  styles: `
    :host {
      display: inline-flex;
      --nl-star-size: 18px;
    }
    .stars {
      display: inline-flex;
      gap: 1px;
    }
    .star {
      font-size: var(--nl-star-size);
      color: var(--nl-star);
      font-variation-settings: 'FILL' 1;
    }
    .star.empty {
      color: rgb(255 255 255 / 22%);
    }
  `,
})
export class RatingStars {
  readonly value = input<number | null>(null);
  readonly max = input(5);

  protected readonly fills = computed(() => starFills(this.value(), this.max()));
  protected readonly label = computed(() => {
    const value = this.value();
    return value == null || value === 0
      ? 'Sem nota'
      : `Nota ${formatScore(value).replace(',0', '')} de ${this.max()} estrelas`;
  });
}
