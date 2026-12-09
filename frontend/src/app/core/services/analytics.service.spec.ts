import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ANALYTICS_ENABLED, AnalyticsService } from './analytics.service';
import { BrowserVisitContext } from './browser-visit-context.service';

describe('AnalyticsService', () => {
  let http: HttpTestingController;
  let privacySignal: boolean;

  function setup(enabled: boolean): AnalyticsService {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ANALYTICS_ENABLED, useValue: enabled },
        { provide: BrowserVisitContext, useValue: { privacySignal: () => privacySignal } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    return TestBed.inject(AnalyticsService);
  }

  beforeEach(() => (privacySignal = false));
  afterEach(() => http.verify());

  it('posts the event to the API when enabled', () => {
    const service = setup(true);

    service.trackEvent({ type: 'page_view', path: '/' });

    const request = http.expectOne((r) => r.url.endsWith('/api/analytics/events'));
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ type: 'page_view', path: '/' });
    request.flush(null, { status: 202, statusText: 'Accepted' });
  });

  it('sends nothing when the browser asks not to be tracked (GPC/DNT)', () => {
    privacySignal = true;
    const service = setup(true);

    service.trackEvent({ type: 'page_view', path: '/' });

    http.expectNone(() => true);
  });

  it('sends nothing when analytics is disabled for the build', () => {
    const service = setup(false);

    service.trackEvent({ type: 'whatsapp_click', path: '/' });

    http.expectNone(() => true);
  });

  it('swallows API failures so the site keeps working', () => {
    const service = setup(true);

    service.trackEvent({ type: 'page_view', path: '/' });

    expect(() =>
      http
        .expectOne((r) => r.url.endsWith('/api/analytics/events'))
        .flush(null, { status: 0, statusText: 'offline' }),
    ).not.toThrow();
  });
});
