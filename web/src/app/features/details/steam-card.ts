import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import type { SteamInfo } from '../../core/models/api.models';
import {
  formatCompact,
  formatCount,
  formatPrice,
  hasDiscount,
  steamReviewTone,
} from '../../core/util/steam';

/** Steam store box on the details page. Every part hides on its own when the API sends null. */
@Component({
  selector: 'nl-steam-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [MatButtonModule],
  templateUrl: './steam-card.html',
  styleUrl: './steam-card.scss',
})
export class SteamCard {
  readonly steam = input.required<SteamInfo>();

  protected readonly discounted = computed(() => hasDiscount(this.steam()));

  protected readonly price = computed(() => {
    const steam = this.steam();
    if (steam.isFree || !steam.price) return null;
    const { initial, final, currency, discountPercent } = steam.price;
    return {
      final: formatPrice(final, currency),
      initial: formatPrice(initial, currency),
      discount: `-${Math.round(discountPercent)}%`,
    };
  });

  protected readonly reviews = computed(() => {
    const reviews = this.steam().reviews;
    if (!reviews) return null;
    const percent = Math.round(reviews.positivePercent);
    return {
      summary: reviews.summary,
      tone: steamReviewTone(percent),
      percent,
      detail:
        reviews.total === 1
          ? `${percent}% de 1 análise positiva`
          : `${percent}% de ${formatCount(reviews.total)} análises positivas`,
    };
  });

  protected readonly players = computed(() => {
    const players = this.steam().currentPlayers;
    return players == null ? null : formatCompact(players);
  });
}
