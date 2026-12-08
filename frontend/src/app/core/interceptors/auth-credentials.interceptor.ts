import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, retry, throwError, timer } from 'rxjs';
import { AuthService } from '../services/auth.service';

function readCookie(name: string): string | null {
  if (typeof document === 'undefined') {
    return null;
  }
  const match = document.cookie
    .split('; ')
    .find((row) => row.startsWith(`${name}=`));
  return match ? decodeURIComponent(match.split('=').slice(1).join('=')) : null;
}

export const authCredentialsInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);
  const auth = inject(AuthService);

  const isMutating = !['GET', 'HEAD', 'OPTIONS'].includes(req.method.toUpperCase());
  const xsrfToken = isMutating ? readCookie('XSRF-TOKEN') : null;

  let headers = req.headers;
  if (xsrfToken && !headers.has('X-XSRF-TOKEN')) {
    headers = headers.set('X-XSRF-TOKEN', xsrfToken);
  }

  const secureReq = req.clone({
    withCredentials: true,
    headers,
  });

  return next(secureReq).pipe(
    // Reintento automático (backoff) solo en fallos de red o 503/504 para peticiones GET idempotentes
    retry({
      count: req.method === 'GET' ? 2 : 0,
      delay: (error, retryCount) => {
        if (error instanceof HttpErrorResponse && (error.status === 0 || error.status >= 502)) {
          return timer(retryCount * 350);
        }
        return throwError(() => error);
      },
    }),
    catchError((error: HttpErrorResponse) => {
      const isAuthEndpoint =
        req.url.includes('/auth/login') ||
        req.url.includes('/auth/register') ||
        req.url.includes('/auth/logout') ||
        req.url.includes('/auth/me') ||
        req.url.includes('/auth/csrf-token');

      if (error.status === 401 && !isAuthEndpoint) {
        auth.clearLocalSession();
        if (!router.url.startsWith('/login')) {
          void router.navigate(['/login'], {
            queryParams: { expired: '1', returnUrl: router.url },
          });
        }
      }
      return throwError(() => error);
    }),
  );
};