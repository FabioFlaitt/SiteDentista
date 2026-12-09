import { Component, PLATFORM_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AnalyticsService } from './analytics.service';
import { BrowserVisitContext } from './browser-visit-context.service';
import { PageViewTracker } from './page-view-tracker.service';
import { AnalyticsEventPayload } from '../models/analytics.model';

@Component({ template: '' })
class BlankComponent {}

class AnalyticsStub {
  readonly sent: AnalyticsEventPayload[] = [];
  trackEvent(payload: AnalyticsEventPayload): void {
    this.sent.push(payload);
  }
}

class ContextStub {
  referrerValue = '';
  hostValue = 'www.drabrunamolina.com.br';
  navigationTypeValue: string | undefined = 'navigate';
  referrer(): string {
    return this.referrerValue;
  }
  host(): string {
    return this.hostValue;
  }
  navigationType(): string | undefined {
    return this.navigationTypeValue;
  }
  privacySignal(): boolean {
    return false;
  }
}

describe('PageViewTracker', () => {
  let analytics: AnalyticsStub;
  let context: ContextStub;
  let router: Router;

  function setup(): void {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: '', component: BlankComponent },
          { path: 'servicos', component: BlankComponent },
          { path: 'admin/login', component: BlankComponent },
        ]),
        { provide: AnalyticsService, useValue: analytics },
        { provide: BrowserVisitContext, useValue: context },
      ],
    });
    router = TestBed.inject(Router);
    TestBed.inject(PageViewTracker).start();
  }

  beforeEach(() => {
    analytics = new AnalyticsStub();
    context = new ContextStub();
  });

  it('marks the first page of a visit coming from another site, sending only the domain', async () => {
    context.referrerValue = 'https://www.google.com/search?q=dentista+araraquara';
    setup();

    await router.navigateByUrl('/servicos?utm_source=instagram#topo');

    expect(analytics.sent).toEqual([
      { type: 'page_view', path: '/servicos', entry: true, referrer: 'www.google.com' },
    ]);
  });

  it('does not mark later in-app navigations as new visits', async () => {
    setup();

    await router.navigateByUrl('/');
    await router.navigateByUrl('/servicos');

    expect(analytics.sent[0]).toEqual({ type: 'page_view', path: '/', entry: true });
    expect(analytics.sent[1]).toEqual({ type: 'page_view', path: '/servicos' });
  });

  it('does not count a page reload as a new visit', async () => {
    context.navigationTypeValue = 'reload';
    setup();

    await router.navigateByUrl('/');

    expect(analytics.sent).toEqual([{ type: 'page_view', path: '/' }]);
  });

  it('does not count a referrer from the site itself as a new visit', async () => {
    context.referrerValue = 'https://www.drabrunamolina.com.br/sobre';
    setup();

    await router.navigateByUrl('/');

    expect(analytics.sent).toEqual([{ type: 'page_view', path: '/' }]);
  });

  it('does not count going back/forward in history as a new visit', async () => {
    context.navigationTypeValue = 'back_forward';
    context.referrerValue = 'https://www.google.com/';
    setup();

    await router.navigateByUrl('/');

    expect(analytics.sent).toEqual([{ type: 'page_view', path: '/' }]);
  });

  it('treats the domain with and without www as the same site', async () => {
    context.referrerValue = 'https://drabrunamolina.com.br/servicos';
    setup();

    await router.navigateByUrl('/');

    expect(analytics.sent).toEqual([{ type: 'page_view', path: '/' }]);
  });

  it('never measures the admin area', async () => {
    setup();

    await router.navigateByUrl('/admin/login');

    expect(analytics.sent).toEqual([]);
  });

  it('sends nothing while pages are prerendered on the server', async () => {
    TestBed.overrideProvider(PLATFORM_ID, { useValue: 'server' });
    setup();

    await router.navigateByUrl('/servicos');

    expect(analytics.sent).toEqual([]);
  });
});
