import type { HttpInterceptorFn } from '@angular/common/http';

export interface AppEnvironment {
  production: boolean;
  /** When true, a fake backend answers every `/api` request (see `app/mock`). */
  useMock: boolean;
  apiBaseUrl: string;
  /** Extra interceptors registered last; only the mock environment fills this. */
  extraInterceptors: HttpInterceptorFn[];
}
