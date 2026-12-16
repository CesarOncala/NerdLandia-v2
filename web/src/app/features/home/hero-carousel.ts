import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  PLATFORM_ID,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import type { CatalogItem } from '../../core/models/api.models';
import { detailsLink, excerpt } from '../../core/util/format';
import { typeIcon, typeLabel } from '../../core/util/labels';
import { formatScore } from '../../core/util/rating';
import { AddToListButton } from '../../shared/components/add-to-list/add-to-list-button';
import { ImgFallbackDirective } from '../../shared/directives/img-fallback.directive';

const AUTOPLAY_MS = 8000;

/**
 * Featured titles with big backdrops. Rotates automatically (paused on hover/focus, when the
 * user presses pause, or when reduced motion is requested). Navigation is done with buttons
 * only; there are no global keyboard listeners.
 */
@Component({
  selector: 'nl-hero-carousel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, MatButtonModule, ImgFallbackDirective, AddToListButton],
  templateUrl: './hero-carousel.html',
  styleUrl: './hero-carousel.scss',
  host: {
    '(mouseenter)': 'hovering.set(true)',
    '(mouseleave)': 'hovering.set(false)',
    '(focusin)': 'focused.set(true)',
    '(focusout)': 'focused.set(false)',
  },
})
export class HeroCarousel {
  readonly items = input<CatalogItem[]>([]);

  protected readonly index = signal(0);
  protected readonly paused = signal(false);
  protected readonly hovering = signal(false);
  protected readonly focused = signal(false);

  protected readonly current = computed(() => this.items()[this.index()] ?? null);
  protected readonly typeLabel = typeLabel;
  protected readonly typeIcon = typeIcon;
  protected readonly formatScore = formatScore;
  protected readonly detailsLink = detailsLink;
  protected readonly excerpt = excerpt;

  private readonly reducedMotion =
    isPlatformBrowser(inject(PLATFORM_ID)) &&
    typeof matchMedia === 'function' &&
    matchMedia('(prefers-reduced-motion: reduce)').matches;

  constructor() {
    if (this.reducedMotion) this.paused.set(true);

    effect((onCleanup) => {
      const running =
        this.items().length > 1 && !this.paused() && !this.hovering() && !this.focused();
      // Track the index so the timer restarts after manual navigation.
      this.index();
      if (!running) return;
      const timer = setTimeout(() => this.next(), AUTOPLAY_MS);
      onCleanup(() => clearTimeout(timer));
    });

    // Reset when the list changes size (e.g. after a reload).
    effect(() => {
      if (this.index() >= this.items().length) this.index.set(0);
    });

    inject(DestroyRef).onDestroy(() => this.paused.set(true));
  }

  protected next(): void {
    const count = this.items().length;
    if (count) this.index.update((value) => (value + 1) % count);
  }

  protected previous(): void {
    const count = this.items().length;
    if (count) this.index.update((value) => (value - 1 + count) % count);
  }

  protected goTo(position: number): void {
    this.index.set(position);
  }

  protected togglePause(): void {
    this.paused.update((value) => !value);
  }
}
