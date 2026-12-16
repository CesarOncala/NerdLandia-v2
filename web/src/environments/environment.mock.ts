import { mockApiInterceptor } from '../app/mock/mock-api.interceptor';
import type { AppEnvironment } from './environment.model';

export const environment: AppEnvironment = {
  production: false,
  useMock: true,
  apiBaseUrl: '/api',
  extraInterceptors: [mockApiInterceptor],
};
