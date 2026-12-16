import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import type { CatalogItem } from '../../../core/models/api.models';
import { PosterCard } from '../poster-card/poster-card';
import { Skeleton } from '../skeleton/skeleton';

/**
 * Horizontal, scroll-snapping row of posters. Keyboard users Tab through the cards
 * (the browser scrolls them into view); the arrow buttons are for pointer users.
 */
@Component({
  selector: 'nl-media-rail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [PosterCard, Skeleton, RouterLink, MatButtonModule],
  templateUrl: './media-rail.html',
  styleUrl: './media-rail.scss',
})
export class MediaRail {
  readonly heading = input.required<string>();
  readonly items = input<CatalogItem[]>([]);
  readonly loading = input(false);
  readonly moreLink = input<string | null>(null);
  readonly moreQueryParams = input<Record<string, string> | null>(null);

  private readonly track = viewChild<ElementRef<HTMLElement>>('track');
  protected readonly canPrev = signal(false);
  protected readonly canNext = signal(true);
  protected readonly placeholders = Array.from({ length: 8 }, (_, index) => index);
  protected readonly headingId = `rail-${Math.random().toString(36).slice(2, 9)}`;

  protected scroll(direction: 1 | -1): void {
    const element = this.track()?.nativeElement;
    if (!element) return;
    element.scrollBy({ left: direction * element.clientWidth * 0.85, behavior: 'smooth' });
  }

  protected updateArrows(): void {
    const element = this.track()?.nativeElement;
    if (!element) return;
    this.canPrev.set(element.scrollLeft > 8);
    this.canNext.set(element.scrollLeft + element.clientWidth < element.scrollWidth - 8);
  }
}
