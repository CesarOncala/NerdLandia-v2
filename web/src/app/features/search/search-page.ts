import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { rxResource, takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTabsModule } from '@angular/material/tabs';
import { Router, RouterLink } from '@angular/router';
import { Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap } from 'rxjs';
import { CatalogService } from '../../core/api/catalog.service';
import type { CatalogItem, TypeFilter } from '../../core/models/api.models';
import { EmptyState } from '../../shared/components/empty-state/empty-state';
import { ErrorState } from '../../shared/components/error-state/error-state';
import { PosterCard } from '../../shared/components/poster-card/poster-card';
import { Skeleton } from '../../shared/components/skeleton/skeleton';

export const TYPE_TABS: { value: TypeFilter; label: string }[] = [
  { value: 'all', label: 'Tudo' },
  { value: 'movie', label: 'Filmes' },
  { value: 'tv', label: 'Séries' },
  { value: 'game', label: 'Jogos' },
];

export function normalizeType(value: string | null | undefined): TypeFilter {
  return value === 'movie' || value === 'tv' || value === 'game' ? value : 'all';
}

interface PageRequest {
  q: string;
  type: TypeFilter;
  page: number;
}

/** `/buscar?q=...&tipo=movie`: debounced search with type tabs and infinite scroll. */
@Component({
  selector: 'nl-search-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatTabsModule,
    MatButtonModule,
    MatProgressSpinnerModule,
    PosterCard,
    Skeleton,
    EmptyState,
    ErrorState,
  ],
  templateUrl: './search-page.html',
  styleUrl: './search-page.scss',
})
export class SearchPage {
  /** Bound from the query string (`withComponentInputBinding`). */
  readonly q = input<string | undefined>();
  readonly tipo = input<string | undefined>();

  private readonly router = inject(Router);
  private readonly catalog = inject(CatalogService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly tabs = TYPE_TABS;
  protected readonly placeholders = Array.from({ length: 12 }, (_, index) => index);
  protected readonly queryControl = new FormControl('', { nonNullable: true });

  protected readonly term = computed(() => (this.q() ?? '').trim());
  protected readonly type = computed(() => normalizeType(this.tipo()));
  protected readonly hasQuery = computed(() => this.term().length >= 2);
  private readonly typed = toSignal(this.queryControl.valueChanges, { initialValue: '' });
  /** True while the user has typed a single character (too short to search). */
  protected readonly tooShort = computed(
    () => this.typed().trim().length === 1 || (this.typed() === '' && this.term().length === 1),
  );

  protected readonly items = signal<CatalogItem[]>([]);
  protected readonly page = signal(0);
  protected readonly hasMore = signal(false);
  protected readonly loading = signal(false);
  protected readonly error = signal<unknown>(null);

  /** Trending of the selected type, shown while there is no query. */
  protected readonly trending = rxResource({
    params: () => (this.hasQuery() ? undefined : this.type()),
    stream: ({ params }) => this.catalog.trending(params),
    defaultValue: [],
  });

  private readonly requests = new Subject<PageRequest>();
  private observer: IntersectionObserver | null = null;
  private readonly sentinel = viewChild<ElementRef<HTMLElement>>('sentinel');

  constructor() {
    this.requests
      .pipe(
        switchMap((request) =>
          this.catalog.search(request.q, request.type, request.page).pipe(
            map((result) => ({ request, result, error: null as unknown })),
            catchError((error: unknown) => of({ request, result: null, error })),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe(({ request, result, error }) => {
        this.loading.set(false);
        if (!result) {
          this.error.set(error);
          return;
        }
        this.error.set(null);
        this.page.set(request.page);
        this.hasMore.set(result.hasMore);
        this.items.update((current) => {
          if (request.page === 1) return result.items;
          const seen = new Set(current.map((entry) => entry.id));
          return [...current, ...result.items.filter((entry) => !seen.has(entry.id))];
        });
      });

    // Keep the input in sync with the URL (e.g. search from the top bar).
    effect(() => {
      const term = this.q() ?? '';
      untracked(() => {
        if (this.queryControl.value.trim() !== term.trim()) {
          this.queryControl.setValue(term, { emitEvent: false });
        }
      });
    });

    // New criteria: start over from page 1.
    effect(() => {
      const q = this.term();
      const type = this.type();
      untracked(() => {
        this.items.set([]);
        this.page.set(0);
        this.hasMore.set(false);
        this.error.set(null);
        if (q.length >= 2) this.load({ q, type, page: 1 });
      });
    });

    this.queryControl.valueChanges
      .pipe(
        map((value) => value.trim()),
        debounceTime(400),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe((q) => {
        if (q.length === 1) return;
        void this.router.navigate([], {
          queryParams: { q: q || null },
          queryParamsHandling: 'merge',
          replaceUrl: true,
        });
      });

    // Infinite scroll: load the next page when the sentinel gets close to the viewport.
    effect(() => {
      const element = this.sentinel()?.nativeElement;
      // Re-observing after each page fires a fresh callback if the sentinel is still visible.
      this.items();
      this.observer?.disconnect();
      if (!element || typeof IntersectionObserver === 'undefined') return;
      this.observer ??= new IntersectionObserver(
        (entries) => {
          if (entries.some((entry) => entry.isIntersecting)) this.loadMore();
        },
        { rootMargin: '600px 0px' },
      );
      this.observer.observe(element);
    });
    this.destroyRef.onDestroy(() => this.observer?.disconnect());
  }

  protected loadMore(): void {
    if (!this.hasMore() || this.loading()) return;
    this.load({ q: this.term(), type: this.type(), page: this.page() + 1 });
  }

  protected retry(): void {
    this.load({ q: this.term(), type: this.type(), page: Math.max(1, this.page() + 1) });
  }

  protected submit(): void {
    const q = this.queryControl.value.trim();
    void this.router.navigate([], { queryParams: { q: q || null }, queryParamsHandling: 'merge' });
  }

  private load(request: PageRequest): void {
    this.loading.set(true);
    this.requests.next(request);
  }
}
