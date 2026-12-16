import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { catalogDetails, catalogItem } from '../../../testing/fixtures';
import { SILENT_ERRORS } from '../http/http-context';
import { CatalogService } from './catalog.service';

describe('CatalogService', () => {
  let service: CatalogService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CatalogService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('unwraps trending items', () => {
    let result: unknown;
    service.trending('movie').subscribe((items) => (result = items));
    const req = http.expectOne('/api/catalog/trending?type=movie');
    expect(req.request.method).toBe('GET');
    req.flush({ items: [catalogItem()] });
    expect(result).toEqual([catalogItem()]);
  });

  it('defaults trending to all types', () => {
    service.trending().subscribe();
    http.expectOne('/api/catalog/trending?type=all').flush({ items: [] });
  });

  it('searches with query, type and page', () => {
    let hasMore: boolean | undefined;
    service.search('dark', 'tv', 2).subscribe((page) => (hasMore = page.hasMore));
    http
      .expectOne('/api/catalog/search?q=dark&type=tv&page=2')
      .flush({ items: [], page: 2, hasMore: true });
    expect(hasMore).toBe(true);
  });

  it('loads details silently (the page renders 404/503 itself)', () => {
    service.details('movie', 155).subscribe();
    const req = http.expectOne('/api/catalog/movie/155');
    expect(req.request.context.get(SILENT_ERRORS)).toBe(true);
    req.flush(catalogDetails());
  });

  it('loads memberships', () => {
    let count = 0;
    service.membership('game', 1942).subscribe((items) => (count = items.length));
    http
      .expectOne('/api/catalog/game/1942/membership')
      .flush([{ listId: 'l1', listName: 'Favoritos', itemId: 'i1', status: 'planned' }]);
    expect(count).toBe(1);
  });
});
