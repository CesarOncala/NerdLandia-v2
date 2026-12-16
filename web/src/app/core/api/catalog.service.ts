import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import type {
  CatalogDetails,
  CatalogItem,
  MediaType,
  Membership,
  Paged,
  TypeFilter,
} from '../models/api.models';
import { silentErrors } from '../http/http-context';
import { API_BASE_URL } from './api-url';

/** Public catalog endpoints (TMDb + IGDB aggregated by the API). */
@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(API_BASE_URL)}/catalog`;

  trending(type: TypeFilter = 'all'): Observable<CatalogItem[]> {
    return this.http
      .get<{ items: CatalogItem[] }>(`${this.baseUrl}/trending`, { params: { type } })
      .pipe(map((response) => response.items));
  }

  search(q: string, type: TypeFilter = 'all', page = 1): Observable<Paged<CatalogItem>> {
    const params = new HttpParams().set('q', q).set('type', type).set('page', page);
    return this.http.get<Paged<CatalogItem>>(`${this.baseUrl}/search`, { params });
  }

  details(type: MediaType, sourceId: number): Observable<CatalogDetails> {
    return this.http.get<CatalogDetails>(`${this.baseUrl}/${type}/${sourceId}`, {
      context: silentErrors(),
    });
  }

  membership(type: MediaType, sourceId: number): Observable<Membership[]> {
    return this.http.get<Membership[]>(`${this.baseUrl}/${type}/${sourceId}/membership`, {
      context: silentErrors(),
    });
  }
}
