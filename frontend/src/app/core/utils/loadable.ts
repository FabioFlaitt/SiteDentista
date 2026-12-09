import { HttpErrorResponse } from '@angular/common/http';
import { Observable, catchError, map, of, startWith } from 'rxjs';

/** Estado explícito de uma consulta do painel: carregando, erro ou pronto. */
export type Loadable<T> =
  | { status: 'loading' }
  | { status: 'error'; message: string; httpStatus?: number }
  | { status: 'ready'; data: T };

export const LOADING: Loadable<never> = { status: 'loading' };

export function loadable<T>(source: Observable<T>): Observable<Loadable<T>> {
  return source.pipe(
    map((data): Loadable<T> => ({ status: 'ready', data })),
    catchError((error: unknown) =>
      of<Loadable<T>>({
        status: 'error',
        message: describeHttpError(error),
        httpStatus: error instanceof HttpErrorResponse ? error.status : undefined,
      }),
    ),
    startWith<Loadable<T>>({ status: 'loading' }),
  );
}

/** Mensagem curta e útil para a pessoa que usa o painel. */
export function describeHttpError(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Não foi possível carregar os dados.';
  }
  const detail = (error.error as { detail?: unknown; message?: unknown } | null) ?? null;
  const serverMessage =
    typeof detail?.detail === 'string'
      ? detail.detail
      : typeof detail?.message === 'string'
        ? detail.message
        : null;

  switch (error.status) {
    case 0:
      return 'Não foi possível conectar à API. Verifique se o servidor está no ar — no plano gratuito ele pode levar até 1 minuto para acordar.';
    case 400:
      return serverMessage ?? 'Pedido inválido.';
    case 401:
      return 'Sua sessão expirou. Entre novamente.';
    case 403:
      return 'Sua conta não tem permissão para ver estes dados.';
    case 429:
      return 'Muitas requisições seguidas. Aguarde um minuto.';
    case 502:
      return serverMessage ?? 'O serviço externo não respondeu.';
    default:
      return error.status >= 500
        ? 'Erro no servidor. Tente novamente em instantes.'
        : (serverMessage ?? 'Não foi possível carregar os dados.');
  }
}
