import { isPlatformBrowser } from '@angular/common';
import { Injectable, PLATFORM_ID, inject } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { AnalyticsService } from './analytics.service';
import { BrowserVisitContext } from './browser-visit-context.service';
import { AnalyticsEventPayload } from '../models/analytics.model';

/**
 * Registra uma visualização a cada navegação nas páginas públicas.
 *
 * "Visita" sem cookies: a primeira página aberta quando a pessoa chega de FORA do
 * site (link externo, busca, digitação). Recarregar a página ou vir de outra página
 * do próprio site não conta como visita nova. Da origem, só o domínio é enviado.
 * O painel (/admin) nunca é medido.
 */
@Injectable({ providedIn: 'root' })
export class PageViewTracker {
  private readonly router = inject(Router);
  private readonly analytics = inject(AnalyticsService);
  private readonly context = inject(BrowserVisitContext);
  private readonly platformId = inject(PLATFORM_ID);
  private started = false;
  private firstNavigation = true;

  start(): void {
    // No prerender (build no servidor) não há visitante: nada é medido.
    if (this.started || !isPlatformBrowser(this.platformId)) return;
    this.started = true;
    this.router.events
      .pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd))
      .subscribe((event) => this.record(event.urlAfterRedirects));
  }

  private record(url: string): void {
    const path = url.split(/[?#]/)[0] || '/';
    const isFirst = this.firstNavigation;
    this.firstNavigation = false;

    if (path === '/admin' || path.startsWith('/admin/')) {
      return;
    }

    const payload: AnalyticsEventPayload = { type: 'page_view', path };
    if (isFirst) {
      const referrerHost = this.externalReferrerHost();
      const internal = referrerHost === null;
      // Recarregar ou voltar/avançar no histórico retoma uma visita que já foi contada.
      const navigationType = this.context.navigationType();
      const resumed = navigationType === 'reload' || navigationType === 'back_forward';
      if (!internal && !resumed) {
        payload.entry = true;
        if (referrerHost) {
          payload.referrer = referrerHost;
        }
      }
    }
    this.analytics.trackEvent(payload);
  }

  /**
   * Domínio de origem externo; "" quando não há origem (acesso direto);
   * null quando a origem é o próprio site.
   */
  private externalReferrerHost(): string | null {
    const referrer = this.context.referrer();
    if (!referrer) return '';
    try {
      const url = new URL(referrer);
      return sameSite(url.host, this.context.host()) ? null : url.hostname;
    } catch {
      return '';
    }
  }
}

/** O domínio com e sem "www." é o mesmo site (ex.: drabrunamolina.com.br e www.drabrunamolina.com.br). */
function sameSite(a: string, b: string): boolean {
  const normalize = (host: string) => host.toLowerCase().replace(/^www\./, '');
  return normalize(a) === normalize(b);
}
