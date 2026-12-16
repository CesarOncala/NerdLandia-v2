import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatTabsModule } from '@angular/material/tabs';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { CatalogService } from '../../core/api/catalog.service';
import type { CatalogDetails, Company } from '../../core/models/api.models';
import { errorStatus } from '../../core/http/problem-details';
import { formatRuntime } from '../../core/util/format';
import {
  companyRoleLabel,
  isMediaType,
  releaseStatusLabel,
  typeIcon,
  typeLabel,
} from '../../core/util/labels';
import { formatScore, toFiveStars } from '../../core/util/rating';
import { formatPrice, hasDiscount } from '../../core/util/steam';
import { AddToListButton } from '../../shared/components/add-to-list/add-to-list-button';
import { EmptyState } from '../../shared/components/empty-state/empty-state';
import { ErrorState } from '../../shared/components/error-state/error-state';
import { MediaRail } from '../../shared/components/media-rail/media-rail';
import { RatingStars } from '../../shared/components/rating-stars/rating-stars';
import { Skeleton } from '../../shared/components/skeleton/skeleton';
import { ImgFallbackDirective } from '../../shared/directives/img-fallback.directive';
import { LightboxDialog, LightboxData } from './lightbox-dialog';
import { SteamCard } from './steam-card';
import { TrailerPlayer } from './trailer-player';

type GalleryKind = 'backdrops' | 'screenshots' | 'posters';

interface GalleryTab {
  kind: GalleryKind;
  label: string;
  images: string[];
}

interface InfoRow {
  label: string;
  value: string;
}

/** `/titulo/:type/:sourceId` */
@Component({
  selector: 'nl-details-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    MatButtonModule,
    MatTabsModule,
    ImgFallbackDirective,
    AddToListButton,
    RatingStars,
    MediaRail,
    Skeleton,
    EmptyState,
    ErrorState,
    TrailerPlayer,
    SteamCard,
  ],
  providers: [DatePipe],
  templateUrl: './details-page.html',
  styleUrl: './details-page.scss',
})
export class DetailsPage {
  /** Route params (`withComponentInputBinding`). */
  readonly type = input.required<string>();
  readonly sourceId = input.required<string>();

  private readonly catalog = inject(CatalogService);
  private readonly dialog = inject(MatDialog);
  private readonly title = inject(Title);
  private readonly datePipe = inject(DatePipe);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly params = computed(() => {
    const type = this.type();
    const sourceId = Number(this.sourceId());
    return isMediaType(type) && Number.isInteger(sourceId) && sourceId > 0
      ? { type, sourceId }
      : null;
  });

  protected readonly details = rxResource({
    params: () => this.params() ?? undefined,
    stream: ({ params }) => this.catalog.details(params.type, params.sourceId),
  });

  protected readonly item = computed(() => (this.details.hasValue() ? this.details.value() : null));
  protected readonly notFound = computed(() => {
    if (!this.params()) return true;
    return errorStatus(this.details.error()) === 404;
  });

  protected readonly typeLabel = typeLabel;
  protected readonly typeIcon = typeIcon;
  protected readonly roleLabel = companyRoleLabel;
  protected readonly formatScore = formatScore;
  protected readonly synopsisExpanded = signal(false);

  /** In-page jump. A plain href="#trailers" would resolve against <base href="/"> and go home. */
  protected scrollToTrailers(): void {
    const section = this.host.nativeElement.querySelector<HTMLElement>('#trailers');
    if (!section) return;
    const reduce = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
    section.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth', block: 'start' });
    section.querySelector<HTMLElement>('button')?.focus({ preventScroll: true });
  }

  /** Hero chip shown only while the game is on sale on Steam. */
  protected readonly steamDeal = computed(() => {
    const steam = this.item()?.steam;
    if (!steam?.price || !hasDiscount(steam)) return null;
    const { final, currency, discountPercent } = steam.price;
    return { discount: `-${Math.round(discountPercent)}%`, price: formatPrice(final, currency) };
  });

  protected readonly stars = computed(() => toFiveStars(this.item()?.rating));
  protected readonly status = computed(() => releaseStatusLabel(this.item()?.status));
  protected readonly runtime = computed(() => formatRuntime(this.item()?.runtimeMinutes));

  protected readonly metaLine = computed(() => {
    const item = this.item();
    if (!item) return [];
    const parts: string[] = [];
    if (item.releaseYear) parts.push(String(item.releaseYear));
    if (item.type === 'tv') {
      if (item.seasons)
        parts.push(item.seasons === 1 ? '1 temporada' : `${item.seasons} temporadas`);
    } else if (this.runtime()) {
      parts.push(this.runtime() as string);
    }
    if (this.status()) parts.push(this.status() as string);
    return parts;
  });

  protected readonly infoRows = computed<InfoRow[]>(() => {
    const item = this.item();
    if (!item) return [];
    const rows: InfoRow[] = [];
    const released = item.releaseDate
      ? this.datePipe.transform(item.releaseDate, 'longDate', 'UTC')
      : null;
    if (released)
      rows.push({ label: item.type === 'tv' ? 'Estreia' : 'Lançamento', value: released });
    if (item.type === 'tv') {
      if (item.seasons) rows.push({ label: 'Temporadas', value: String(item.seasons) });
      if (item.episodes) rows.push({ label: 'Episódios', value: String(item.episodes) });
      if (this.runtime())
        rows.push({ label: 'Duração do episódio', value: this.runtime() as string });
    } else if (this.runtime()) {
      rows.push({ label: 'Duração', value: this.runtime() as string });
    }
    if (this.status()) rows.push({ label: 'Situação', value: this.status() as string });
    rows.push({ label: 'Fonte', value: item.source === 'igdb' ? 'IGDB' : 'TMDb' });
    return rows;
  });

  protected readonly companiesByRole = computed(() => {
    const groups = new Map<string, Company[]>();
    for (const company of this.item()?.companies ?? []) {
      const label = companyRoleLabel(company.role);
      groups.set(label, [...(groups.get(label) ?? []), company]);
    }
    return [...groups.entries()].map(([label, companies]) => ({ label, companies }));
  });

  protected readonly galleryTabs = computed<GalleryTab[]>(() => {
    const images = this.item()?.images;
    if (!images) return [];
    const tabs: GalleryTab[] = [
      { kind: 'screenshots', label: 'Capturas de tela', images: images.screenshots },
      { kind: 'backdrops', label: 'Banners', images: images.backdrops },
      { kind: 'posters', label: 'Capas', images: images.posters },
    ];
    return tabs.filter((tab) => tab.images.length > 0);
  });

  constructor() {
    effect(() => {
      const item = this.item();
      if (item) this.title.setTitle(`${item.title} · NerdLândia`);
    });
  }

  protected openImage(tab: GalleryTab, index: number, item: CatalogDetails): void {
    this.dialog.open<LightboxDialog, LightboxData>(LightboxDialog, {
      data: { images: tab.images, index, title: item.title },
      panelClass: 'nl-lightbox-panel',
      backdropClass: 'nl-lightbox-backdrop',
      maxWidth: '100vw',
      ariaLabel: `Galeria de ${item.title}`,
    });
  }

  protected initials(name: string): string {
    return name
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part[0])
      .join('')
      .toUpperCase();
  }
}
