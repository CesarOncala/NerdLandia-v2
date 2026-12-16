import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { CatalogService } from '../../core/api/catalog.service';
import type { CatalogItem, MediaType } from '../../core/models/api.models';
import { ErrorState } from '../../shared/components/error-state/error-state';
import { MediaRail } from '../../shared/components/media-rail/media-rail';
import { Skeleton } from '../../shared/components/skeleton/skeleton';
import { HeroCarousel } from './hero-carousel';

const HERO_SIZE = 6;

@Component({
  selector: 'nl-home-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [HeroCarousel, MediaRail, Skeleton, ErrorState],
  templateUrl: './home-page.html',
  styleUrl: './home-page.scss',
})
export class HomePage {
  private readonly catalog = inject(CatalogService);

  /** One request: `type=all` already brings up to 20 trending items per type. */
  protected readonly trending = rxResource({
    stream: () => this.catalog.trending('all'),
    defaultValue: [],
  });

  protected readonly hero = computed(() => pickHero(this.trending.value()));
  protected readonly movies = computed(() => ofType(this.trending.value(), 'movie'));
  protected readonly series = computed(() => ofType(this.trending.value(), 'tv'));
  protected readonly games = computed(() => ofType(this.trending.value(), 'game'));
}

function ofType(items: CatalogItem[], type: MediaType): CatalogItem[] {
  return items.filter((item) => item.type === type);
}

/** Featured slides: items with a banner, alternating types (the API already interleaves). */
export function pickHero(items: CatalogItem[], size = HERO_SIZE): CatalogItem[] {
  return items.filter((item) => !!item.backdropUrl).slice(0, size);
}
