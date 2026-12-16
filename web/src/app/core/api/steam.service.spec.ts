import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SILENT_ERRORS } from '../http/http-context';
import { SteamService } from './steam.service';

describe('SteamService', () => {
  it('posts the profile and lets the form handle the expected errors', () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const http = TestBed.inject(HttpTestingController);
    const result = vi.fn();
    TestBed.inject(SteamService).importLibrary('gabelogannewell').subscribe(result);

    const request = http.expectOne({ method: 'POST', url: '/api/me/steam/import' });
    expect(request.request.body).toEqual({ profile: 'gabelogannewell' });
    expect(request.request.context.get(SILENT_ERRORS)).toEqual([400, 404, 409, 503]);
    request.flush({
      listId: 'l9',
      steamId: '76561197960287930',
      totalGames: 3,
      imported: 3,
      updated: 0,
      unmatched: 0,
    });
    expect(result).toHaveBeenCalledWith(expect.objectContaining({ listId: 'l9' }));
    http.verify();
  });
});
