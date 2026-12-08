import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="min-h-screen flex items-center justify-center bg-slate-50 px-4 py-12">
      <section class="w-full max-w-md bg-white border border-slate-200 rounded-2xl p-8 shadow-sm">
        <header class="mb-6">
          <h1 class="text-2xl font-semibold text-slate-900">
            {{ mode() === 'login' ? 'Iniciar sesión' : 'Crear cuenta' }}
          </h1>
          <p class="mt-1 text-sm text-slate-600">
            Sesión validada en .NET 10 mediante cookie HttpOnly y nombre en localStorage.
          </p>
        </header>

        <div class="grid grid-cols-2 gap-1 p-1 mb-6 bg-slate-100 rounded-lg" role="tablist">
          <button
            type="button"
            role="tab"
            [attr.aria-selected]="mode() === 'login'"
            (click)="switchMode('login')"
            class="py-2 px-3 text-sm font-medium rounded-md transition-colors"
            [class]="mode() === 'login' ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'"
          >
            Iniciar sesión
          </button>
          <button
            type="button"
            role="tab"
            [attr.aria-selected]="mode() === 'register'"
            (click)="switchMode('register')"
            class="py-2 px-3 text-sm font-medium rounded-md transition-colors"
            [class]="mode() === 'register' ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'"
          >
            Registrarse
          </button>
        </div>

        @if (expiredNotice()) {
          <div role="status" class="mb-4 rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
            Tu sesión expiró o fue cerrada. Inicia sesión nuevamente.
          </div>
        }

        @if (errorMessage()) {
          <div role="alert" class="mb-4 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-800">
            {{ errorMessage() }}
          </div>
        }

        <form [formGroup]="form" (ngSubmit)="onSubmit()" novalidate class="space-y-4">
          @if (mode() === 'register') {
            <div>
              <label for="fullName" class="block text-sm font-medium text-slate-800 mb-1">
                Nombre completo
              </label>
              <input
                id="fullName"
                type="text"
                formControlName="fullName"
                autocomplete="name"
                [attr.aria-invalid]="isInvalid('fullName')"
                aria-describedby="fullName-error"
                class="w-full rounded-lg border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 focus:border-slate-900 focus:outline-none focus:ring-2 focus:ring-slate-900/15"
              />
              @if (isInvalid('fullName')) {
                <p id="fullName-error" class="mt-1 text-xs text-red-700">
                  Ingresa tu nombre completo (mínimo 2 caracteres).
                </p>
              }
            </div>
          }

          <div>
            <label for="email" class="block text-sm font-medium text-slate-800 mb-1">
              Correo electrónico
            </label>
            <input
              id="email"
              type="email"
              formControlName="email"
              autocomplete="email"
              [attr.aria-invalid]="isInvalid('email')"
              aria-describedby="email-error"
              class="w-full rounded-lg border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 focus:border-slate-900 focus:outline-none focus:ring-2 focus:ring-slate-900/15"
            />
            @if (isInvalid('email')) {
              <p id="email-error" class="mt-1 text-xs text-red-700">
                Ingresa un correo electrónico válido.
              </p>
            }
          </div>

          <div>
            <label for="password" class="block text-sm font-medium text-slate-800 mb-1">
              Contraseña
            </label>
            <input
              id="password"
              type="password"
              formControlName="password"
              [attr.autocomplete]="mode() === 'login' ? 'current-password' : 'new-password'"
              [attr.aria-invalid]="isInvalid('password')"
              aria-describedby="password-error"
              class="w-full rounded-lg border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 focus:border-slate-900 focus:outline-none focus:ring-2 focus:ring-slate-900/15"
            />
            @if (isInvalid('password')) {
              <p id="password-error" class="mt-1 text-xs text-red-700">
                La contraseña debe tener al menos 8 caracteres.
              </p>
            }
          </div>

          @if (mode() === 'register') {
            <div>
              <label for="role" class="block text-sm font-medium text-slate-800 mb-1">
                Rol de prueba
              </label>
              <select
                id="role"
                formControlName="role"
                class="w-full rounded-lg border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 focus:border-slate-900 focus:outline-none"
              >
                <option value="User">Usuario estándar (recibe 403 en ruta Admin)</option>
                <option value="Admin">Administrador (recibe 200 en ruta Admin)</option>
              </select>
            </div>
          }

          <button
            type="submit"
            [disabled]="form.invalid || submitting()"
            class="w-full rounded-lg bg-slate-900 px-4 py-2.5 text-sm font-medium text-white transition-colors hover:bg-slate-800 disabled:cursor-not-allowed disabled:bg-slate-300"
          >
            {{ submitting() ? 'Procesando...' : (mode() === 'login' ? 'Entrar al panel' : 'Crear cuenta y entrar') }}
          </button>
        </form>
      </section>
    </main>
  `,
})
export class Login {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly mode = signal<'login' | 'register'>('login');
  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly expiredNotice = signal(this.route.snapshot.queryParamMap.get('expired') === '1');

  readonly form = this.fb.nonNullable.group({
    fullName: [''],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    role: ['User' as 'User' | 'Admin'],
  });

  switchMode(nextMode: 'login' | 'register'): void {
    this.mode.set(nextMode);
    this.errorMessage.set(null);
    const fullNameCtrl = this.form.controls.fullName;
    if (nextMode === 'register') {
      fullNameCtrl.setValidators([Validators.required, Validators.minLength(2), Validators.maxLength(100)]);
    } else {
      fullNameCtrl.clearValidators();
    }
    fullNameCtrl.updateValueAndValidity();
  }

  isInvalid(controlName: 'fullName' | 'email' | 'password'): boolean {
    const ctrl = this.form.controls[controlName];
    return ctrl.invalid && (ctrl.dirty || ctrl.touched);
  }

  onSubmit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    const { fullName, email, password, role } = this.form.getRawValue();
    const request$ =
      this.mode() === 'login'
        ? this.auth.login({ email, password })
        : this.auth.register({ fullName, email, password, role });

    request$.pipe(finalize(() => this.submitting.set(false))).subscribe({
      next: () => {
        const rawReturn = this.route.snapshot.queryParamMap.get('returnUrl') ?? '/dashboard';
        const safeTarget = rawReturn.startsWith('/') && !rawReturn.startsWith('//') ? rawReturn : '/dashboard';
        void this.router.navigateByUrl(safeTarget);
      },
      error: (err: HttpErrorResponse) => {
        const detail = err.error?.detail ?? 'No se pudo completar la autenticación.';
        this.errorMessage.set(`Error ${err.status || 'de red'}: ${detail}`);
      },
    });
  }
}
