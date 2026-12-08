import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService, USERNAME_STORAGE_KEY } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), AuthService],
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('almacena únicamente el nombre del usuario en localStorage tras login exitoso', () => {
    service.login({ email: 'cris@ejemplo.com', password: 'Password123!' }).subscribe();

    const csrfReq = httpMock.expectOne('/api/auth/csrf-token');
    csrfReq.flush({ csrfToken: 'test-csrf-token' });

    const loginReq = httpMock.expectOne('/api/auth/login');
    expect(loginReq.request.method).toBe('POST');
    loginReq.flush({
      id: 1,
      fullName: 'Cristian Mendoza',
      email: 'cris@ejemplo.com',
      role: 'User',
      sessionExpiresAtUtc: '2026-12-07T23:00:00Z',
      sessionFingerprint: 'abc123def456',
      sessionRegenerated: true,
    });

    expect(localStorage.getItem(USERNAME_STORAGE_KEY)).toBe('Cristian Mendoza');
    expect(service.isAuthenticated()).toBe(true);
  });

  it('limpia localStorage y estado cuando /api/auth/me responde 401', () => {
    localStorage.setItem(USERNAME_STORAGE_KEY, 'Usuario Viejo');
    let result = true;

    service.validateSession(true).subscribe((valid) => {
      result = valid;
    });

    const meReq = httpMock.expectOne('/api/auth/me');
    meReq.flush({ detail: 'Sesión expirada' }, { status: 401, statusText: 'Unauthorized' });

    expect(result).toBe(false);
    expect(localStorage.getItem(USERNAME_STORAGE_KEY)).toBeNull();
    expect(service.isAuthenticated()).toBe(false);
  });
});
