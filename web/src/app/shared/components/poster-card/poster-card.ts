import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { CatalogItem } from '../../../core/models/api.models';
import { detailsLink } from '../../../core/util/format';
import { typeIcon, typeLabel } from '../../../core/util/labels';
import { formatScore } from '../../../core/util/rating';
import { ImgFallbackDirective } from '../../directives/img-fallback.directive';

export type PosterCardItem = Pick<
  CatalogItem,
  'type' | 'sourceId' | 'title' | 'posterUrl' | 'releaseYear'
> & { rating?: number | null };

@Component({
  selector: 'nl-poster-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, ImgFallbackDirective],
  templateUrl: './poster-card.html',
  styleUrl: './poster-card.scss',
})
export class PosterCard {
  readonly item = input.required<PosterCardItem>();
  readonly eager = input(false);

  protected readonly link = computed(() => detailsLink(this.item()));
  protected readonly typeName = computed(() => typeLabel(this.item().type));
  protected readonly typeIcon = computed(() => typeIcon(this.item().type));
  protected readonly score = computed(() => {
    const rating = this.item().rating;
    return rating == null || rating === 0 ? null : formatScore(rating);
  });
  protected readonly ariaLabel = computed(() => {
    const item = this.item();
    const parts = [item.title, this.typeName()];
    if (item.releaseYear) parts.push(String(item.releaseYear));
    if (this.score()) parts.push(`nota ${this.score()}`);
    return parts.join(', ');
  });
}
