import type { AppEnvironment } from './environment.model';

export const environment: AppEnvironment = {
  production: true,
  useMock: false,
  apiBaseUrl: '/api',
  extraInterceptors: [],
};
