import { isPlatformBrowser } from '@angular/common';
import { Injectable, InjectionToken, PLATFORM_ID, inject } from '@angular/core';
import { catchError, of } from 'rxjs';
import { ApiService } from './api.service';
import { BrowserVisitContext } from './browser-visit-context.service';
import { AnalyticsEventPayload } from '../models/analytics.model';
import { environment } from '../../../environments/environment';

/** Liga/desliga o envio de eventos (desligado em desenvolvimento). */
export const ANALYTICS_ENABLED = new InjectionToken<boolean>('ANALYTICS_ENABLED', {
  providedIn: 'root',
  factory: () => environment.analyticsEnabled,
});

/**
 * Medição de audiência própria, sem cookies e sem identificadores. Respeita Global
 * Privacy Control / Do Not Track (nada é enviado). Falhas de rede são ignoradas: a
 * medição nunca pode atrapalhar o uso do site.
 */
@Injectable({ providedIn: 'root' })
export class AnalyticsService {
  private readonly api = inject(ApiService);
  private readonly context = inject(BrowserVisitContext);
  private readonly enabled = inject(ANALYTICS_ENABLED);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  trackEvent(payload: AnalyticsEventPayload): void {
    // No prerender (servidor) não há visitante; com GPC/DNT, a pessoa pediu para não ser medida.
    if (!this.enabled || !this.isBrowser || this.context.privacySignal()) {
      return;
    }
    this.api
      .post('/api/analytics/events', payload)
      .pipe(catchError(() => of(null)))
      .subscribe();
  }
}
