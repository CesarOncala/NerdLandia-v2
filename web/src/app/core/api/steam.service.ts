import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import type { SteamImportResult } from '../models/api.models';
import { silentErrors } from '../http/http-context';
import { API_BASE_URL } from './api-url';

/** Steam integration endpoints (login required). */
@Injectable({ providedIn: 'root' })
export class SteamService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** Imports the user's Steam library into the "Biblioteca Steam" list. Errors are shown by the form. */
  importLibrary(profile: string): Observable<SteamImportResult> {
    return this.http.post<SteamImportResult>(
      `${this.baseUrl}/me/steam/import`,
      { profile },
      { context: silentErrors([400, 404, 409, 503]) },
    );
  }
}
