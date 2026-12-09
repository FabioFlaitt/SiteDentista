export type AnalyticsEventType = 'whatsapp_click' | 'page_view' | 'service_inquiry' | 'maps_click';

/**
 * O que o navegador envia. Nada aqui identifica a pessoa: só o caminho da página e,
 * no início de uma visita, o DOMÍNIO de origem (ex.: "google.com").
 */
export interface AnalyticsEventPayload {
  type: AnalyticsEventType;
  path: string;
  referrer?: string;
  entry?: boolean;
}

export type DeviceKind = 'mobile' | 'tablet' | 'desktop' | 'unknown';
export type TrafficSource = 'direct' | 'search' | 'social' | 'referral';

export interface DailyAccessPoint {
  date: string;
  pageViews: number;
  visits: number;
}

export interface PageCount {
  path: string;
  pageViews: number;
}

export interface SourceCount {
  source: TrafficSource;
  visits: number;
}

export interface ReferrerCount {
  host: string;
  visits: number;
}

export interface DeviceCount {
  device: DeviceKind;
  pageViews: number;
}

export interface AccessOverview {
  rangeStart: string;
  rangeEnd: string;
  timeZone: string;
  hasData: boolean;
  lastEventAt: string | null;
  pageViews: number;
  visits: number;
  whatsAppClicks: number;
  series: DailyAccessPoint[];
  topPages: PageCount[];
  sources: SourceCount[];
  topReferrers: ReferrerCount[];
  devices: DeviceCount[];
  isMock: boolean;
}

export interface ExternalCount {
  label: string;
  count: number;
}

export interface CloudflareAnalytics {
  configured: boolean;
  missingSettings: string[];
  rangeStart: string;
  rangeEnd: string;
  pageViews: number;
  visits: number;
  sampleInterval: number | null;
  series: DailyAccessPoint[];
  topPages: ExternalCount[];
  topReferrers: ExternalCount[];
  devices: ExternalCount[];
  countries: ExternalCount[];
  fetchedAt: string | null;
  isMock?: boolean;
}

export interface LocationBreakdown {
  city: string;
  region: string;
  country: string;
  visits: number;
}

export interface LocationSummary {
  entries: LocationBreakdown[];
  isMock: boolean;
}

export interface WhatsAppClickEntry {
  date: string;
  path: string;
  device: DeviceKind;
  count: number;
}

export interface WhatsAppClicksSummary {
  rangeStart: string;
  rangeEnd: string;
  total: number;
  entries: WhatsAppClickEntry[];
  isMock: boolean;
}
