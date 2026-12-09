import { Injectable, inject } from '@angular/core';
import { siteConfig } from '../config/site.config';
import { AnalyticsService } from './analytics.service';

/**
 * Monta links do WhatsApp com mensagem pré-preenchida e registra o clique (intenção
 * de contato — não equivale a agendamento). O tipo de dispositivo é derivado pela
 * API; o navegador só informa a página.
 */
@Injectable({ providedIn: 'root' })
export class WhatsAppService {
  private readonly analytics = inject(AnalyticsService);
  private lastClickAt = 0;
  private readonly dedupeWindowMs = 1500;

  buildUrl(customMessage?: string): string {
    const message = customMessage ?? siteConfig.contact.whatsappMessage;
    return `${siteConfig.contact.whatsappUrl}?text=${encodeURIComponent(message)}`;
  }

  /** Chamado por qualquer botão de WhatsApp. Ignora toques duplos muito rápidos. */
  track(sourcePath: string, customMessage?: string): string {
    const now = Date.now();
    if (now - this.lastClickAt > this.dedupeWindowMs) {
      this.analytics.trackEvent({
        type: 'whatsapp_click',
        path: sourcePath.split(/[?#]/)[0] || '/',
      });
      this.lastClickAt = now;
    }
    return this.buildUrl(customMessage);
  }
}
