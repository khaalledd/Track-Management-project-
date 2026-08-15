import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthStore } from './auth.store';

/**
 * Attaches the bearer token to API calls.
 *
 * The login call is exempt: sending a stale token to /api/auth/login would have
 * no effect server-side, but it makes the request harder to read in a network
 * log, and there is no reason to send a credential to the endpoint that issues
 * them.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthStore);
  const token = auth.token();

  if (!token || request.url.includes('/api/auth/login')) {
    return next(request);
  }

  return next(
    request.clone({
      setHeaders: { Authorization: `Bearer ${token}` },
    }),
  );
};
