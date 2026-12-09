import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { AuthService } from '../../../core/services/auth.service';

const MIN_PASSWORD = 12;

function sameAsNewPassword(control: AbstractControl): ValidationErrors | null {
  const parent = control.parent;
  if (!parent) return null;
  return control.value === parent.get('newPassword')?.value ? null : { mismatch: true };
}

/** Troca da própria senha (a API exige a senha atual e aplica a política de senha). */
@Component({
  selector: 'app-admin-account',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="max-w-lg space-y-6" aria-labelledby="account-title">
      <header>
        <h1 id="account-title" class="text-2xl font-display">Conta</h1>
        <p class="text-sm text-brand-700">
          {{ auth.currentUser()?.email }} — troque a senha temporária no primeiro acesso.
        </p>
      </header>

      <form class="card space-y-4" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <h2 class="text-lg font-display">Alterar senha</h2>

        <label class="block text-sm text-brand-700">
          Senha atual
          <input
            type="password"
            formControlName="currentPassword"
            autocomplete="current-password"
            class="mt-1 w-full rounded-lg border border-brand-200 px-3 py-2"
            [attr.aria-invalid]="invalid('currentPassword')"
            required
          />
        </label>

        <label class="block text-sm text-brand-700">
          Nova senha
          <input
            type="password"
            formControlName="newPassword"
            autocomplete="new-password"
            class="mt-1 w-full rounded-lg border border-brand-200 px-3 py-2"
            [attr.aria-invalid]="invalid('newPassword')"
            aria-describedby="password-rules"
            required
          />
        </label>
        <p id="password-rules" class="text-xs text-brand-600">
          Pelo menos {{ minLength }} caracteres, com letra maiúscula, minúscula, número e símbolo.
          Prefira uma frase longa e exclusiva (um gerenciador de senhas ajuda).
        </p>

        <label class="block text-sm text-brand-700">
          Confirme a nova senha
          <input
            type="password"
            formControlName="confirmPassword"
            autocomplete="new-password"
            class="mt-1 w-full rounded-lg border border-brand-200 px-3 py-2"
            [attr.aria-invalid]="invalid('confirmPassword')"
            required
          />
        </label>
        @if (
          form.controls.confirmPassword.touched &&
          form.controls.confirmPassword.hasError('mismatch')
        ) {
          <p class="text-xs text-red-800">As senhas não conferem.</p>
        }

        @if (errors().length > 0) {
          <ul class="rounded-lg bg-red-50 p-3 text-sm text-red-900" role="alert">
            @for (error of errors(); track error) {
              <li>{{ error }}</li>
            }
          </ul>
        }
        @if (success()) {
          <p class="rounded-lg bg-emerald-50 p-3 text-sm text-emerald-900" role="status">
            Senha alterada. Outras sessões abertas serão encerradas em alguns minutos.
          </p>
        }

        <button type="submit" class="btn-primary" [disabled]="saving()">
          {{ saving() ? 'Salvando…' : 'Alterar senha' }}
        </button>
      </form>
    </section>
  `,
})
export class AdminAccountComponent {
  protected readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder);

  readonly minLength = MIN_PASSWORD;
  readonly saving = signal(false);
  readonly success = signal(false);
  readonly errors = signal<string[]>([]);

  readonly form = this.fb.nonNullable.group({
    currentPassword: ['', Validators.required],
    newPassword: ['', [Validators.required, Validators.minLength(MIN_PASSWORD)]],
    confirmPassword: ['', [Validators.required, sameAsNewPassword]],
  });

  constructor() {
    // A confirmação depende da nova senha: sem isto, corrigir a nova senha deixava o
    // aviso "As senhas não conferem" na tela até o próximo envio.
    this.form.controls.newPassword.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.form.controls.confirmPassword.updateValueAndValidity());
  }

  invalid(control: 'currentPassword' | 'newPassword' | 'confirmPassword'): boolean {
    const c = this.form.controls[control];
    return c.touched && c.invalid;
  }

  submit(): void {
    this.form.controls.confirmPassword.updateValueAndValidity();
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.success.set(false);
      // Sempre substitui: um aviso de envio anterior não pode ficar na tela.
      this.errors.set(
        this.form.controls.newPassword.hasError('minlength')
          ? [`A nova senha precisa ter pelo menos ${MIN_PASSWORD} caracteres.`]
          : [],
      );
      return;
    }
    const { currentPassword, newPassword } = this.form.getRawValue();
    this.saving.set(true);
    this.success.set(false);
    this.errors.set([]);
    this.auth.changePassword({ currentPassword, newPassword }).subscribe({
      next: () => {
        this.saving.set(false);
        this.success.set(true);
        this.form.reset();
      },
      error: (err: unknown) => {
        this.saving.set(false);
        const body =
          err instanceof HttpErrorResponse
            ? (err.error as { errors?: string[]; message?: string } | null)
            : null;
        this.errors.set(
          body?.errors?.length
            ? body.errors
            : [body?.message ?? 'Não foi possível alterar a senha. Tente novamente.'],
        );
      },
    });
  }
}
