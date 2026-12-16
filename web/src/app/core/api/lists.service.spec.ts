import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { listDetails, listItem, listSummary } from '../../../testing/fixtures';
import { SILENT_ERRORS } from '../http/http-context';
import { ListsService } from './lists.service';

describe('ListsService', () => {
  let service: ListsService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ListsService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('gets all lists and one list', () => {
    service.getAll().subscribe();
    http.expectOne({ method: 'GET', url: '/api/lists' }).flush([listSummary()]);
    service.get('l1').subscribe();
    const req = http.expectOne({ method: 'GET', url: '/api/lists/l1' });
    expect(req.request.context.get(SILENT_ERRORS)).toEqual([404]);
    req.flush(listDetails([]));
  });

  it('creates, updates and deletes lists', () => {
    const body = { name: 'Animes', description: null };
    service.create(body).subscribe();
    const create = http.expectOne({ method: 'POST', url: '/api/lists' });
    expect(create.request.body).toEqual(body);
    expect(create.request.context.get(SILENT_ERRORS)).toEqual([400, 409]);
    create.flush(listSummary({ id: 'l2', name: 'Animes', kind: 'custom' }));

    service.update('l2', { name: 'Animes 2', description: 'x' }).subscribe();
    http.expectOne({ method: 'PUT', url: '/api/lists/l2' }).flush(listSummary());

    service.delete('l2').subscribe();
    http
      .expectOne({ method: 'DELETE', url: '/api/lists/l2' })
      .flush(null, { status: 204, statusText: 'No Content' });
  });

  it('adds, patches and removes items', () => {
    service.addItem('l1', { catalogId: 'movie:155', status: 'inProgress' }).subscribe();
    const add = http.expectOne({ method: 'POST', url: '/api/lists/l1/items' });
    expect(add.request.body).toEqual({ catalogId: 'movie:155', status: 'inProgress' });
    add.flush(listItem());

    service.updateItem('l1', 'i1', { rating: 5 }).subscribe();
    const patch = http.expectOne({ method: 'PATCH', url: '/api/lists/l1/items/i1' });
    expect(patch.request.body).toEqual({ rating: 5 });
    patch.flush(listItem({ rating: 5 }));

    service.removeItem('l1', 'i1').subscribe();
    http.expectOne({ method: 'DELETE', url: '/api/lists/l1/items/i1' }).flush(null);
  });
});
