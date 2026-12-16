import { HttpErrorResponse, HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable, delay, dematerialize, materialize, of, throwError } from 'rxjs';
import { API_BASE_URL } from '../core/api/api-url';
import { MockBackend } from './mock-backend';

let backend: MockBackend | null = null;

/** Lazily created so the fixtures are only touched when the mock is enabled. */
function getBackend(): MockBackend {
  backend ??= new MockBackend();
  return backend;
}

/**
 * Fake backend for `npm run start:mock`: answers every `/api` request from in-memory
 * fixtures that follow docs/api-contract.md, with a small random latency so loading
 * states are visible. Registered last, after the auth and error interceptors.
 */
export const mockApiInterceptor: HttpInterceptorFn = (req, next) => {
  const baseUrl = inject(API_BASE_URL);
  if (!req.url.startsWith(`${baseUrl}/`)) return next(req);

  const url = new URL(req.urlWithParams, 'http://mock.local');
  const response = getBackend().handle({
    method: req.method,
    path: url.pathname.slice(baseUrl.length),
    query: url.searchParams,
    body: req.body,
    authorization: req.headers.get('Authorization'),
  });

  const latency = 200 + Math.round(Math.random() * 450);
  // Deep copy so callers never mutate the in-memory database.
  const body = response.body == null ? null : structuredClone(response.body);
  const result: Observable<HttpResponse<unknown>> =
    response.status >= 400
      ? throwError(
          () =>
            new HttpErrorResponse({
              status: response.status,
              statusText: 'Mock error',
              url: req.url,
              error: body,
              headers: undefined,
            }),
        )
      : of(new HttpResponse({ status: response.status, body, url: req.url }));

  // materialize/dematerialize lets errors be delayed too.
  return result.pipe(materialize(), delay(latency), dematerialize());
};
