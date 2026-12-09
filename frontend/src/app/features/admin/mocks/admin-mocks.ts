/**
 * Dados SIMULADOS, exclusivos de desenvolvimento/demonstração do painel.
 * Todo objeto sai com `isMock: true` e a interface mostra o selo "Dados de
 * demonstração". Em produção (`useMockAdminData: false`) nada daqui é usado.
 */
import {
  AccessOverview,
  CloudflareAnalytics,
  DailyAccessPoint,
  LocationBreakdown,
  LocationSummary,
  WhatsAppClicksSummary,
} from '../../../core/models/analytics.model';
import type { PeriodFilter } from '../../../core/utils/period';

function daysBetween(from: string, to: string): string[] {
  const [fy, fm, fd] = from.split('-').map(Number);
  const [ty, tm, td] = to.split('-').map(Number);
  const current = new Date(Date.UTC(fy, fm - 1, fd));
  const end = new Date(Date.UTC(ty, tm - 1, td));
  const out: string[] = [];
  while (current <= end && out.length <= 366) {
    out.push(current.toISOString().slice(0, 10));
    current.setUTCDate(current.getUTCDate() + 1);
  }
  return out;
}

function pseudoRandom(seed: number): number {
  const x = Math.sin(seed) * 10000;
  return x - Math.floor(x);
}

export const adminMocks = {
  overview(period: PeriodFilter): AccessOverview {
    const series: DailyAccessPoint[] = daysBetween(period.from, period.to).map((date, i) => {
      const pageViews = 18 + Math.floor(pseudoRandom(i + 1) * 40);
      return {
        date,
        pageViews,
        visits: Math.floor(pageViews * (0.45 + pseudoRandom(i + 9) * 0.15)),
      };
    });
    const pageViews = series.reduce((sum, p) => sum + p.pageViews, 0);
    const visits = series.reduce((sum, p) => sum + p.visits, 0);
    return {
      rangeStart: period.from,
      rangeEnd: period.to,
      timeZone: 'UTC-03:00',
      hasData: true,
      lastEventAt: new Date().toISOString(),
      pageViews,
      visits,
      whatsAppClicks: Math.floor(visits * 0.08),
      series,
      topPages: [
        { path: '/', pageViews: Math.floor(pageViews * 0.46) },
        { path: '/servicos', pageViews: Math.floor(pageViews * 0.22) },
        { path: '/sobre', pageViews: Math.floor(pageViews * 0.14) },
        { path: '/localizacao', pageViews: Math.floor(pageViews * 0.1) },
        { path: '/contato', pageViews: Math.floor(pageViews * 0.08) },
      ],
      sources: [
        { source: 'direct', visits: Math.floor(visits * 0.38) },
        { source: 'search', visits: Math.floor(visits * 0.32) },
        { source: 'social', visits: Math.floor(visits * 0.25) },
        { source: 'referral', visits: Math.floor(visits * 0.05) },
      ],
      topReferrers: [
        { host: 'google.com', visits: Math.floor(visits * 0.3) },
        { host: 'l.instagram.com', visits: Math.floor(visits * 0.2) },
        { host: 'linktr.ee', visits: Math.floor(visits * 0.05) },
      ],
      devices: [
        { device: 'mobile', pageViews: Math.floor(pageViews * 0.74) },
        { device: 'desktop', pageViews: Math.floor(pageViews * 0.22) },
        { device: 'tablet', pageViews: Math.floor(pageViews * 0.04) },
      ],
      isMock: true,
    };
  },

  /** Em desenvolvimento o Cloudflare aparece como "não configurado" — nada é inventado. */
  cloudflareNotConfigured(period: PeriodFilter): CloudflareAnalytics {
    return {
      configured: false,
      missingSettings: [
        'Cloudflare:WebAnalytics:ApiToken',
        'Cloudflare:WebAnalytics:AccountId',
        'Cloudflare:WebAnalytics:SiteTag',
      ],
      rangeStart: period.from,
      rangeEnd: period.to,
      pageViews: 0,
      visits: 0,
      sampleInterval: null,
      series: [],
      topPages: [],
      topReferrers: [],
      devices: [],
      countries: [],
      fetchedAt: null,
      isMock: true,
    };
  },

  locationSummary(): LocationSummary {
    const entries: LocationBreakdown[] = [
      { city: 'Araraquara', region: 'SP', country: 'BR', visits: 184 },
      { city: 'São Carlos', region: 'SP', country: 'BR', visits: 62 },
      { city: 'Ribeirão Preto', region: 'SP', country: 'BR', visits: 48 },
      { city: 'Matão', region: 'SP', country: 'BR', visits: 23 },
      { city: 'Américo Brasiliense', region: 'SP', country: 'BR', visits: 15 },
    ];
    return { entries, isMock: true };
  },

  whatsAppSummary(period: PeriodFilter): WhatsAppClicksSummary {
    const paths = ['/', '/servicos', '/contato', '/localizacao'];
    const devices = ['mobile', 'desktop', 'tablet'] as const;
    const entries = daysBetween(period.from, period.to).flatMap((date, i) =>
      [0, 1].map((j) => ({
        date,
        path: paths[(i + j) % paths.length],
        device: devices[(i + j) % devices.length],
        count: 1 + Math.floor(pseudoRandom(i * 7 + j) * 4),
      })),
    );
    return {
      rangeStart: period.from,
      rangeEnd: period.to,
      total: entries.reduce((sum, e) => sum + e.count, 0),
      entries,
      isMock: true,
    };
  },
};
