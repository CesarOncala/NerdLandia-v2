import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import type {
  AddListItemRequest,
  ListItem,
  SaveListRequest,
  UpdateListItemRequest,
  UserListDetails,
  UserListSummary,
} from '../models/api.models';
import { silentErrors } from '../http/http-context';
import { API_BASE_URL } from './api-url';

/** Endpoints for the signed-in user's lists. */
@Injectable({ providedIn: 'root' })
export class ListsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(API_BASE_URL)}/lists`;

  getAll(): Observable<UserListSummary[]> {
    return this.http.get<UserListSummary[]>(this.baseUrl);
  }

  get(listId: string): Observable<UserListDetails> {
    return this.http.get<UserListDetails>(`${this.baseUrl}/${listId}`, {
      context: silentErrors([404]),
    });
  }

  create(body: SaveListRequest): Observable<UserListSummary> {
    return this.http.post<UserListSummary>(this.baseUrl, body, {
      context: silentErrors([400, 409]),
    });
  }

  update(listId: string, body: SaveListRequest): Observable<UserListSummary> {
    return this.http.put<UserListSummary>(`${this.baseUrl}/${listId}`, body, {
      context: silentErrors([400, 409]),
    });
  }

  delete(listId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${listId}`);
  }

  addItem(listId: string, body: AddListItemRequest): Observable<ListItem> {
    return this.http.post<ListItem>(`${this.baseUrl}/${listId}/items`, body);
  }

  updateItem(listId: string, itemId: string, body: UpdateListItemRequest): Observable<ListItem> {
    return this.http.patch<ListItem>(`${this.baseUrl}/${listId}/items/${itemId}`, body);
  }

  removeItem(listId: string, itemId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${listId}/items/${itemId}`);
  }
}
