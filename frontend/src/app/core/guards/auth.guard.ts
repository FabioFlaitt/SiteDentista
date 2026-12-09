import { inject } from '@angular/core';
import { CanActivateFn, Router, UrlTree } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { AuthService } from '../services/auth.service';

/**
 * Exige sessão com o papel Admin para abrir o painel. É uma camada de navegação:
 * a autorização de verdade acontece na API, a cada requisição.
 */
export const adminAuthGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const toLogin = (denied = false): UrlTree =>
    router.createUrlTree(['/admin/login'], {
      queryParams: denied ? { denied: 1 } : { returnUrl: state.url },
    });
  const decide = (): true | UrlTree =>
    auth.isAdmin() ? true : auth.isAuthenticated() ? toLogin(true) : toLogin();

  if (auth.isAuthenticated()) {
    return decide();
  }

  return auth.refreshSession().pipe(
    map(() => decide()),
    catchError(() => of(toLogin())),
  );
};

/**
 * Só aceita voltar para uma rota interna do painel após o login (evita usar o
 * parâmetro returnUrl para mandar a pessoa a outro lugar).
 */
export function safeAdminReturnUrl(value: string | null | undefined): string {
  const fallback = '/admin/dashboard';
  if (!value) return fallback;
  if (!value.startsWith('/admin/') || value.startsWith('//') || value.includes('\\'))
    return fallback;
  if (value.includes('://') || value.startsWith('/admin/login')) return fallback;
  return value;
}
