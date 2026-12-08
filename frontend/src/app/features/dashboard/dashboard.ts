import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { ProtectedDashboardResponse } from '../../core/models/auth.models';

@Component({
  selector: 'app-dashboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="min-h-screen bg-slate-50 px-6 py-10">
      <div class="mx-auto max-w-4xl space-y-6">
        <header class="flex flex-wrap items-center justify-between gap-4 border-b border-slate-200 pb-5">
          <div>
            <p class="text-sm text-slate-500">Sesión verificada en backend .NET 10</p>
            <h1 class="text-2xl font-semibold text-slate-900">Hola, {{ auth.displayName() }}</h1>
          </div>
          <button
            type="button"
            (click)="onLogout()"
            class="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-900 hover:bg-slate-100"
          >
            Cerrar sesión
          </button>
        </header>

        <section class="grid gap-4 sm:grid-cols-3 bg-white border border-slate-200 rounded-xl p-6">
          <div>
            <p class="text-xs text-slate-500">localStorage (auth_username)</p>
            <p class="mt-1 font-medium text-slate-900">{{ auth.storedUsername() || 'Vacío' }}</p>
          </div>
          <div>
            <p class="text-xs text-slate-500">Rol autenticado</p>
            <p class="mt-1 font-medium text-slate-900">{{ auth.user()?.role }}</p>
          </div>
          <div>
            <p class="text-xs text-slate-500">Huella de sesión (HttpOnly)</p>
            <p class="mt-1 font-mono text-sm text-slate-900">{{ auth.user()?.sessionFingerprint }}</p>
          </div>
        </section>

        <section class="bg-white border border-slate-200 rounded-xl p-6 space-y-4">
          <h2 class="text-lg font-semibold text-slate-900">Verificación en vivo</h2>
          <div class="flex flex-wrap gap-3">
            <button
              type="button"
              (click)="loadDashboard()"
              class="rounded-lg bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-800"
            >
              Validar recurso protegido (200)
            </button>
            <button
              type="button"
              (click)="testAdminEndpoint()"
              class="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-900 hover:bg-slate-100"
            >
              Probar ruta Admin (200 / 403)
            </button>
            <button
              type="button"
              (click)="simulateExpiry()"
              class="rounded-lg border border-amber-300 bg-amber-50 px-4 py-2 text-sm font-medium text-amber-900 hover:bg-amber-100"
            >
              Simular expiración (401)
            </button>
          </div>

          @if (statusFeedback()) {
            <p class="rounded-lg bg-slate-100 p-3 text-sm text-slate-800 font-mono">
              {{ statusFeedback() }}
            </p>
          }

          @if (dashboardData(); as data) {
            <dl class="grid grid-cols-1 sm:grid-cols-2 gap-4 pt-2 text-sm">
              <div>
                <dt class="text-slate-500">Mensaje del servidor</dt>
                <dd class="font-medium text-slate-900">{{ data.message }}</dd>
              </div>
              <div>
                <dt class="text-slate-500">Sesiones activas del usuario</dt>
                <dd class="font-mono font-medium text-slate-900">{{ data.activeSessionsCount }}</dd>
              </div>
            </dl>
          }
        </section>
      </div>
    </main>
  `,
})
export class Dashboard implements OnInit {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly dashboardData = signal<ProtectedDashboardResponse | null>(null);
  readonly statusFeedback = signal<string | null>(null);

  ngOnInit(): void {
    this.loadDashboard();
  }

  loadDashboard(): void {
    this.auth.getProtectedDashboard().subscribe({
      next: (data) => {
        this.dashboardData.set(data);
        this.statusFeedback.set('200 OK — Sesión validada por el backend.');
      },
      error: (err: HttpErrorResponse) => {
        this.statusFeedback.set(`${err.status} — ${err.error?.detail ?? 'Error validando sesión.'}`);
      },
    });
  }

  testAdminEndpoint(): void {
    this.auth.getAdminResource().subscribe({
      next: (res) => this.statusFeedback.set(`200 OK — ${res.message}`),
      error: (err: HttpErrorResponse) => {
        this.statusFeedback.set(`${err.status} Forbidden — ${err.error?.detail ?? 'Sin permisos.'}`);
      },
    });
  }

  simulateExpiry(): void {
    this.auth.simulateSessionExpiry().subscribe({
      next: () => this.loadDashboard(),
    });
  }

  onLogout(): void {
    this.auth.logout().subscribe(() => {
      void this.router.navigateByUrl('/login');
    });
  }
}
