import { Injectable, inject } from '@angular/core';
import { Observable, delay, of } from 'rxjs';
import { ApiService } from './api.service';
import {
  AccessOverview,
  CloudflareAnalytics,
  LocationSummary,
  WhatsAppClicksSummary,
} from '../models/analytics.model';
import { PeriodFilter } from '../utils/period';
import { environment } from '../../../environments/environment';
import { adminMocks } from '../../features/admin/mocks/admin-mocks';

export type { PeriodFilter } from '../utils/period';

/**
 * Dados do painel. Em produção vêm sempre da API (que exige sessão + papel Admin).
 * Em desenvolvimento, com useMockAdminData, devolve dados simulados com isMock=true —
 * a interface mostra o selo "Dados de demonstração" e nada é misturado com dados reais.
 */
@Injectable({ providedIn: 'root' })
export class AdminAnalyticsService {
  private readonly api = inject(ApiService);
  private readonly useMocks = environment.useMockAdminData && !environment.production;

  getOverview(period: PeriodFilter): Observable<AccessOverview> {
    if (this.useMocks) return of(adminMocks.overview(period)).pipe(delay(250));
    return this.api.get<AccessOverview>('/api/admin/analytics/overview', { ...period });
  }

  getCloudflare(period: PeriodFilter): Observable<CloudflareAnalytics> {
    if (this.useMocks) return of(adminMocks.cloudflareNotConfigured(period)).pipe(delay(250));
    return this.api.get<CloudflareAnalytics>('/api/admin/analytics/cloudflare', { ...period });
  }

  getLocations(period: PeriodFilter): Observable<LocationSummary> {
    if (this.useMocks) return of(adminMocks.locationSummary()).pipe(delay(250));
    return this.api.get<LocationSummary>('/api/admin/analytics/locations', { ...period });
  }

  getWhatsAppClicks(period: PeriodFilter): Observable<WhatsAppClicksSummary> {
    if (this.useMocks) return of(adminMocks.whatsAppSummary(period)).pipe(delay(250));
    return this.api.get<WhatsAppClicksSummary>('/api/admin/analytics/whatsapp-clicks', {
      ...period,
    });
  }
}
