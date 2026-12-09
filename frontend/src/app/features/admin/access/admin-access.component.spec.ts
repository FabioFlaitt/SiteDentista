import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
import { AdminAccessComponent } from './admin-access.component';
import { AdminAnalyticsService } from '../../../core/services/admin-analytics.service';
import { AccessOverview, CloudflareAnalytics } from '../../../core/models/analytics.model';
import { provideAppIcons } from '../../../core/config/icons';
import { adminChartProviders } from '../shared/admin-charts.providers';

function overview(partial: Partial<AccessOverview> = {}): AccessOverview {
  return {
    rangeStart: '2026-11-01',
    rangeEnd: '2026-11-02',
    timeZone: 'UTC-03:00',
    hasData: true,
    lastEventAt: '2026-11-02T15:00:00Z',
    pageViews: 1234,
    visits: 321,
    whatsAppClicks: 12,
    series: [
      { date: '2026-11-01', pageViews: 600, visits: 150 },
      { date: '2026-11-02', pageViews: 634, visits: 171 },
    ],
    topPages: [{ path: '/servicos', pageViews: 400 }],
    sources: [
      { source: 'search', visits: 200 },
      { source: 'direct', visits: 121 },
    ],
    topReferrers: [{ host: 'google.com', visits: 200 }],
    devices: [{ device: 'mobile', pageViews: 900 }],
    isMock: false,
    ...partial,
  };
}

const notConfigured: CloudflareAnalytics = {
  configured: false,
  missingSettings: ['Cloudflare:WebAnalytics:ApiToken', 'Cloudflare:WebAnalytics:SiteTag'],
  rangeStart: '2026-11-01',
  rangeEnd: '2026-11-02',
  pageViews: 0,
  visits: 0,
  sampleInterval: null,
  series: [],
  topPages: [],
  topReferrers: [],
  devices: [],
  countries: [],
  fetchedAt: null,
};

describe('AdminAccessComponent', () => {
  function render(
    overview$: Observable<AccessOverview>,
    cloudflare$: Observable<CloudflareAnalytics> = of(notConfigured),
  ): HTMLElement {
    TestBed.configureTestingModule({
      imports: [AdminAccessComponent],
      providers: [
        provideAppIcons(),
        adminChartProviders,
        {
          provide: AdminAnalyticsService,
          useValue: { getOverview: () => overview$, getCloudflare: () => cloudflare$ },
        },
      ],
    });
    const fixture = TestBed.createComponent(AdminAccessComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the totals, the busiest page and the aggregated traffic origin', () => {
    const text = render(of(overview())).textContent ?? '';

    expect(text).toContain('1.234');
    expect(text).toContain('321');
    expect(text).toContain('Serviços (/servicos)');
    expect(text).toContain('Buscadores');
    expect(text).toContain('google.com');
    expect(text).toContain('Celular');
    expect(text).not.toContain('Dados de demonstração');
  });

  it('explains when there is no data yet instead of showing zeros as results', () => {
    const element = render(
      of(overview({ hasData: false, pageViews: 0, visits: 0, lastEventAt: null })),
    );

    expect(element.textContent).toContain('Ainda não há acessos registrados neste período.');
    expect(element.textContent).toContain('nenhum até agora');
  });

  it('shows the Cloudflare integration as not configured, listing only setting names', () => {
    const text = render(of(overview())).textContent ?? '';

    expect(text).toContain('Integração não configurada');
    expect(text).toContain('Cloudflare:WebAnalytics:ApiToken');
  });

  it('shows a clear message when the API cannot be reached', () => {
    const element = render(
      throwError(() => new HttpErrorResponse({ status: 0, statusText: 'Unknown Error' })),
    );

    const alert = element.querySelector('[role="alert"]');
    expect(alert?.textContent).toContain('Não foi possível conectar à API');
  });

  it('labels simulated data as a demonstration', () => {
    const text = render(of(overview({ isMock: true }))).textContent ?? '';

    expect(text).toContain('Dados de demonstração');
  });
});
