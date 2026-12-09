import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { AuthService } from '../../../core/services/auth.service';
import { safeAdminReturnUrl } from '../../../core/guards/auth.guard';
import { describeHttpError } from '../../../core/utils/loadable';

@Component({
  selector: 'app-admin-login',
  imports: [ReactiveFormsModule, LucideAngularModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="min-h-screen bg-surface-muted flex items-center justify-center p-4">
      <form
        [formGroup]="form"
        (ngSubmit)="submit()"
        class="w-full max-w-sm bg-white rounded-2xl shadow-card border border-brand-100 p-8 space-y-5"
        aria-labelledby="login-title"
        novalidate
      >
        <header class="text-center space-y-1">
          <div
            class="inline-flex w-12 h-12 rounded-xl bg-brand-50 text-brand-700 items-center justify-center"
          >
            <lucide-angular name="lock" [size]="22" />
          </div>
          <h1 id="login-title" class="font-display text-2xl">Painel administrativo</h1>
          <p class="text-sm text-brand-700">Acesso restrito.</p>
        </header>

        @if (denied) {
          <div class="rounded-lg bg-accent-50 text-accent-900 text-sm p-3" role="alert">
            Sua conta não tem permissão para acessar o painel.
          </div>
        }

        <label class="block">
          <span class="text-sm text-brand-700">E-mail</span>
          <input
            type="email"
            formControlName="email"
            autocomplete="username"
            class="mt-1 w-full rounded-lg border border-brand-200 px-3 py-2 text-sm"
            [attr.aria-invalid]="showError('email')"
            aria-describedby="email-error"
            required
          />
          <span id="email-error" class="text-xs text-red-800">
            @if (showError('email')) {
              Informe um e-mail válido.
            }
          </span>
        </label>

        <label class="block">
          <span class="text-sm text-brand-700">Senha</span>
          <input
            type="password"
            formControlName="password"
            autocomplete="current-password"
            class="mt-1 w-full rounded-lg border border-brand-200 px-3 py-2 text-sm"
            [attr.aria-invalid]="showError('password')"
            aria-describedby="password-error"
            required
          />
          <span id="password-error" class="text-xs text-red-800">
            @if (showError('password')) {
              Informe a senha.
            }
          </span>
        </label>

        @if (errorMessage()) {
          <div class="rounded-lg bg-red-50 text-red-900 text-sm p-3" role="alert">
            {{ errorMessage() }}
          </div>
        }

        <button type="submit" class="btn-primary w-full" [disabled]="loading()">
          {{ loading() ? 'Entrando…' : 'Entrar' }}
        </button>
      </form>
    </main>
  `,
})
export class AdminLoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly denied = this.route.snapshot.queryParamMap.get('denied') === '1';
  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  showError(control: 'email' | 'password'): boolean {
    const c = this.form.controls[control];
    return c.touched && c.invalid;
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.loading.set(true);
    this.errorMessage.set(null);
    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        const target = safeAdminReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
        void this.router.navigateByUrl(target);
      },
      error: (err: unknown) => {
        this.loading.set(false);
        const status = err instanceof HttpErrorResponse ? err.status : undefined;
        const serverMessage =
          err instanceof HttpErrorResponse
            ? (err.error as { message?: string } | null)?.message
            : undefined;
        this.errorMessage.set(
          status === 401 && serverMessage ? serverMessage : describeHttpError(err),
        );
      },
    });
  }
}
