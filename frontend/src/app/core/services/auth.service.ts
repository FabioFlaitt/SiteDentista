import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, map, of, tap } from 'rxjs';
import { ApiService } from './api.service';
import {
  ADMIN_ROLE,
  AdminUser,
  ChangePasswordRequest,
  LoginRequest,
  LoginResponse,
} from '../models/admin-user.model';

/**
 * Estado da sessão no navegador. É só conveniência de interface: a API valida o
 * cookie de sessão e o papel em toda requisição do painel.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(ApiService);

  private readonly currentUserSignal = signal<AdminUser | null>(null);
  readonly currentUser = this.currentUserSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.currentUserSignal() !== null);
  readonly isAdmin = computed(() => this.currentUserSignal()?.roles?.includes(ADMIN_ROLE) ?? false);

  login(request: LoginRequest): Observable<AdminUser> {
    return this.api.post<LoginResponse>('/api/auth/login', request).pipe(
      tap((res) => this.currentUserSignal.set(res.user)),
      map((res) => res.user),
    );
  }

  logout(): Observable<void> {
    return this.api.post<void>('/api/auth/logout', {}).pipe(
      tap(() => this.currentUserSignal.set(null)),
      catchError(() => {
        this.currentUserSignal.set(null);
        return of(undefined);
      }),
    );
  }

  refreshSession(): Observable<boolean> {
    return this.api.get<AdminUser>('/api/auth/me').pipe(
      tap((user) => this.currentUserSignal.set(user)),
      map(() => true),
      catchError(() => {
        this.currentUserSignal.set(null);
        return of(false);
      }),
    );
  }

  changePassword(request: ChangePasswordRequest): Observable<void> {
    return this.api.post<void>('/api/auth/change-password', request);
  }

  /** Usado quando a API responde 401 (sessão expirada). */
  clearSession(): void {
    this.currentUserSignal.set(null);
  }
}
