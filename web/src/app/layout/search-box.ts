import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import {
  MatAutocompleteModule,
  MatAutocompleteSelectedEvent,
} from '@angular/material/autocomplete';
import { Router } from '@angular/router';
import {
  catchError,
  debounceTime,
  distinctUntilChanged,
  map,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import { CatalogService } from '../core/api/catalog.service';
import type { CatalogItem } from '../core/models/api.models';
import { detailsLink } from '../core/util/format';
import { typeLabel } from '../core/util/labels';
import { ImgFallbackDirective } from '../shared/directives/img-fallback.directive';

interface SuggestionState {
  loading: boolean;
  items: CatalogItem[];
}

/** Top bar search with debounced suggestions. Enter goes to the full search page. */
@Component({
  selector: 'nl-search-box',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, MatAutocompleteModule, ImgFallbackDirective],
  templateUrl: './search-box.html',
  styleUrl: './search-box.scss',
})
export class SearchBox {
  readonly placeholder = input('Buscar filmes, séries e jogos');

  private readonly router = inject(Router);
  private readonly catalog = inject(CatalogService);

  protected readonly query = new FormControl('', { nonNullable: true });
  protected readonly typeLabel = typeLabel;

  protected readonly suggestions = toSignal(
    this.query.valueChanges.pipe(
      map((value) => (typeof value === 'string' ? value.trim() : '')),
      debounceTime(300),
      distinctUntilChanged(),
      switchMap((q) =>
        q.length < 2
          ? of<SuggestionState>({ loading: false, items: [] })
          : this.catalog.search(q, 'all', 1).pipe(
              map((page): SuggestionState => ({ loading: false, items: page.items.slice(0, 6) })),
              catchError(() => of<SuggestionState>({ loading: false, items: [] })),
              startWith<SuggestionState>({ loading: true, items: [] }),
            ),
      ),
    ),
    { initialValue: { loading: false, items: [] } satisfies SuggestionState },
  );

  protected submit(event?: Event): void {
    // Plain (submit) instead of ngSubmit: this form has no FormsModule/formGroup, so the
    // browser would otherwise do a native submit and reload the app.
    event?.preventDefault();
    const value: unknown = this.query.value;
    const q = typeof value === 'string' ? value.trim() : '';
    if (q.length < 2) return;
    void this.router.navigate(['/buscar'], { queryParams: { q } });
  }

  protected select(event: MatAutocompleteSelectedEvent): void {
    const item = event.option.value as CatalogItem;
    this.query.setValue('', { emitEvent: false });
    void this.router.navigate(detailsLink(item));
  }

  protected display(): string {
    return '';
  }
}
