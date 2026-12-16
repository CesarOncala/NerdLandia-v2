import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { API_BASE_URL } from '../api/api-url';
import { AuthStore } from '../auth/auth.store';

/** Adds `Authorization: Bearer <token>` to requests aimed at our API. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const baseUrl = inject(API_BASE_URL);
  if (!isApiRequest(req.url, baseUrl) || req.headers.has('Authorization')) {
    return next(req);
  }
  const token = inject(AuthStore).validToken();
  if (!token) return next(req);
  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};

export function isApiRequest(url: string, baseUrl: string): boolean {
  return url === baseUrl || url.startsWith(`${baseUrl}/`);
}
