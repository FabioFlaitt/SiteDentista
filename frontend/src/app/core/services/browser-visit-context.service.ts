import { DOCUMENT } from '@angular/common';
import { Injectable, inject } from '@angular/core';

/** Leituras do navegador usadas pela medição de audiência (isoladas para teste). */
@Injectable({ providedIn: 'root' })
export class BrowserVisitContext {
  private readonly doc = inject(DOCUMENT);

  referrer(): string {
    return this.doc.referrer ?? '';
  }

  host(): string {
    return this.doc.defaultView?.location.host ?? '';
  }

  /** "navigate", "reload" ou "back_forward" (Navigation Timing). */
  navigationType(): string | undefined {
    const performance = this.doc.defaultView?.performance;
    const entry = performance?.getEntriesByType?.('navigation')?.[0] as
      | PerformanceNavigationTiming
      | undefined;
    return entry?.type;
  }

  /** Global Privacy Control ou Do Not Track ligados: a pessoa pediu para não ser medida. */
  privacySignal(): boolean {
    const nav = this.doc.defaultView?.navigator as
      | (Navigator & { globalPrivacyControl?: boolean })
      | undefined;
    if (!nav) return true;
    return nav.globalPrivacyControl === true || nav.doNotTrack === '1';
  }
}
