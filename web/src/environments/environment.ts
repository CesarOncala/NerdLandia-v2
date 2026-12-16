import type { AppEnvironment } from './environment.model';

/** Development against the real API (`npm start`, proxied to http://localhost:5180). */
export const environment: AppEnvironment = {
  production: false,
  useMock: false,
  apiBaseUrl: '/api',
  extraInterceptors: [],
};
