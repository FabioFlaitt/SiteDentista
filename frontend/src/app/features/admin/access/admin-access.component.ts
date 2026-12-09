import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { switchMap } from 'rxjs';
import { LucideAngularModule } from 'lucide-angular';
import { AdminAnalyticsService } from '../../../core/services/admin-analytics.service';
import {
  AccessOverview,
  CloudflareAnalytics,
  DeviceKind,
  ExternalCount,
  TrafficSource,
} from '../../../core/models/analytics.model';
import { LOADING, Loadable, loadable } from '../../../core/utils/loadable';
import { PeriodFilter, formatDateBr, lastDays } from '../../../core/utils/period';
import { PeriodFilterComponent } from '../shared/period-filter.component';
import { MockBadgeComponent } from '../shared/mock-badge.component';
import { BarListComponent, BarListItem } from '../shared/bar-list.component';
import { DailyChartComponent } from '../shared/daily-chart.component';
import { LoadingSkeletonComponent } from '../../../shared/components/loading-skeleton/loading-skeleton.component';

const SOURCE_LABELS: Record<TrafficSource, string> = {
  direct: 'Acesso direto',
  search: 'Buscadores',
  social: 'Redes sociais',
  referral: 'Outros sites',
};

const DEVICE_LABELS: Record<string, string> = {
  mobile: 'Celular',
  tablet: 'Tablet',
  desktop: 'Computador',
  unknown: 'Não identificado',
};

const PAGE_LABELS: Record<string, string> = {
  '/': 'Início',
  '/sobre': 'Sobre',
  '/servicos': 'Serviços',
  '/localizacao': 'Localização',
  '/contato': 'Contato',
  '/privacidade': 'Privacidade',
};

export function pageLabel(path: string): string {
  const name = PAGE_LABELS[path];
  return name ? `${name} (${path})` : path;
}

export function deviceLabel(device: DeviceKind | string): string {
  return DEVICE_LABELS[device] ?? device;
}

function toItems(items: ExternalCount[] | undefined): BarListItem[] {
  return items?.map((i) => ({ label: i.label, value: i.count })) ?? [];
}

function formatDateTimeBr(iso: string | null): string | null {
  if (!iso) return null;
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return null;
  return date.toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'short' });
}

@Component({
  selector: 'app-admin-access',
  imports: [
    LucideAngularModule,
    PeriodFilterComponent,
    MockBadgeComponent,
    BarListComponent,
    DailyChartComponent,
    LoadingSkeletonComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="space-y-8" aria-labelledby="access-title">
      <header class="flex flex-col gap-4 xl:flex-row xl:items-end xl:justify-between">
        <div>
          <h1 id="access-title" class="text-2xl font-display">Acessos</h1>
          <p class="text-sm text-brand-700">
            Visitas e visualizações das páginas públicas no período escolhido.
          </p>
        </div>
        <app-period-filter [value]="period()" (valueChange)="period.set($event)" />
      </header>

      <!-- Coleta própria do site -->
      <section class="space-y-4" aria-labelledby="own-title">
        <div class="flex flex-wrap items-center gap-3">
          <h2 id="own-title" class="text-lg font-display">Coleta do próprio site</h2>
          @if (overviewData(); as data) {
            <app-mock-badge [isMock]="data.isMock" />
          }
        </div>

        @if (overviewLoading()) {
          <div class="grid gap-4 md:grid-cols-3">
            <app-loading-skeleton [height]="96" />
            <app-loading-skeleton [height]="96" />
            <app-loading-skeleton [height]="96" />
          </div>
          <app-loading-skeleton [height]="280" />
        } @else if (overviewError(); as message) {
          <div class="card border-red-200 bg-red-50" role="alert">
            <p class="flex items-center gap-2 font-semibold text-red-900">
              <lucide-angular name="circle-alert" [size]="18" />
              Não foi possível carregar os acessos.
            </p>
            <p class="mt-1 text-sm text-red-900">{{ message }}</p>
            <button type="button" class="btn-secondary mt-4" (click)="reload()">
              <lucide-angular name="refresh-cw" [size]="16" />
              Tentar novamente
            </button>
          </div>
        } @else if (overviewData(); as data) {
          @if (!data.hasData) {
            <div class="card" role="status">
              <p class="flex items-center gap-2 font-semibold text-brand-900">
                <lucide-angular name="info" [size]="18" />
                Ainda não há acessos registrados neste período.
              </p>
              <ul class="mt-3 list-disc space-y-1 pl-5 text-sm text-brand-700">
                <li>
                  A contagem começa quando o site publicado recebe visitas (em desenvolvimento a
                  coleta fica desligada).
                </li>
                <li>
                  Robôs, o próprio painel e navegadores com “Não rastrear”/GPC não são contados.
                </li>
                <li>
                  Último evento recebido:
                  <strong>{{ lastEventText() ?? 'nenhum até agora' }}</strong
                  >.
                </li>
              </ul>
            </div>
          } @else {
            <div class="grid gap-4 sm:grid-cols-3">
              <article class="card">
                <p class="text-xs uppercase tracking-wide text-brand-600">
                  Visualizações de página
                </p>
                <p class="mt-1 text-3xl font-display tabular-nums">{{ format(data.pageViews) }}</p>
              </article>
              <article class="card">
                <p class="text-xs uppercase tracking-wide text-brand-600">Visitas</p>
                <p class="mt-1 text-3xl font-display tabular-nums">{{ format(data.visits) }}</p>
              </article>
              <article class="card">
                <p class="text-xs uppercase tracking-wide text-brand-600">Cliques no WhatsApp</p>
                <p class="mt-1 text-3xl font-display tabular-nums">
                  {{ format(data.whatsAppClicks) }}
                </p>
                <p class="mt-1 text-xs text-brand-600">intenção de contato, não agendamento</p>
              </article>
            </div>

            <article class="card">
              <h3 class="text-base font-display">Visualizações e visitas por dia</h3>
              <app-daily-chart class="mt-4 block" [series]="data.series" />
            </article>

            <div class="grid gap-4 lg:grid-cols-3">
              <article class="card">
                <h3 class="text-base font-display mb-3">Páginas mais acessadas</h3>
                <app-bar-list
                  [items]="topPages()"
                  caption="Páginas mais acessadas"
                  labelHeader="Página"
                  valueHeader="Visualizações"
                />
              </article>
              <article class="card">
                <h3 class="text-base font-display mb-3">Origem das visitas</h3>
                <app-bar-list
                  [items]="sources()"
                  caption="Origem das visitas"
                  labelHeader="Origem"
                  valueHeader="Visitas"
                  [showShare]="true"
                  emptyText="Sem visitas no período."
                />
                @if (data.topReferrers.length > 0) {
                  <h4 class="mt-5 mb-2 text-sm font-semibold text-brand-800">Sites de origem</h4>
                  <app-bar-list
                    [items]="referrers()"
                    caption="Sites de origem"
                    labelHeader="Domínio"
                    valueHeader="Visitas"
                  />
                }
              </article>
              <article class="card">
                <h3 class="text-base font-display mb-3">Tipo de dispositivo</h3>
                <app-bar-list
                  [items]="devices()"
                  caption="Visualizações por tipo de dispositivo"
                  labelHeader="Dispositivo"
                  valueHeader="Visualizações"
                  [showShare]="true"
                />
              </article>
            </div>
            <p class="text-xs text-brand-600">
              Dias no fuso {{ data.timeZone }} (horário de Brasília). Último evento recebido:
              {{ lastEventText() ?? '—' }}.
            </p>
          }
        }
      </section>

      <!-- Cloudflare Web Analytics (opcional) -->
      <section class="space-y-4" aria-labelledby="cf-title">
        <h2 id="cf-title" class="text-lg font-display">Cloudflare Web Analytics</h2>

        @if (cloudflareLoading()) {
          <app-loading-skeleton [height]="96" />
        } @else if (cloudflareError(); as message) {
          <div class="card border-red-200 bg-red-50" role="alert">
            <p class="font-semibold text-red-900">Falha ao consultar o Cloudflare.</p>
            <p class="mt-1 text-sm text-red-900">{{ message }}</p>
          </div>
        } @else if (cloudflareData(); as cf) {
          @if (!cf.configured) {
            <div class="card" role="status">
              <p class="flex items-center gap-2 font-semibold text-brand-900">
                <lucide-angular name="cloud-off" [size]="18" />
                Integração não configurada
              </p>
              <p class="mt-2 text-sm text-brand-700">
                Opcional. Com ela, o painel também mostra os números do Cloudflare Web Analytics
                (útil para comparar com a coleta própria). Nenhum número é exibido enquanto as
                configurações abaixo não existirem no servidor da API:
              </p>
              <ul class="mt-2 flex flex-wrap gap-2">
                @for (setting of cf.missingSettings; track setting) {
                  <li>
                    <code class="rounded bg-brand-50 px-2 py-1 text-xs text-brand-900">{{
                      setting
                    }}</code>
                  </li>
                }
              </ul>
              <p class="mt-3 text-xs text-brand-600">
                O passo a passo está em <code>docs/ANALYTICS.md</code> (seção “Cloudflare Web
                Analytics”). O token fica só no servidor; o navegador nunca o recebe.
              </p>
            </div>
          } @else {
            @if (cfPartialRange()) {
              <p
                class="rounded-xl border border-accent-200 bg-accent-50 p-3 text-sm text-brand-800"
                role="status"
              >
                O plano do Cloudflare só permite consultar parte deste período: os números abaixo
                cobrem de {{ formatDate(cf.rangeStart) }} a {{ formatDate(cf.rangeEnd) }}.
              </p>
            }
            <div class="grid gap-4 sm:grid-cols-2">
              <article class="card">
                <p class="text-xs uppercase tracking-wide text-brand-600">
                  Carregamentos de página
                </p>
                <p class="mt-1 text-3xl font-display tabular-nums">{{ format(cf.pageViews) }}</p>
              </article>
              <article class="card">
                <p class="text-xs uppercase tracking-wide text-brand-600">Visitas</p>
                <p class="mt-1 text-3xl font-display tabular-nums">{{ format(cf.visits) }}</p>
              </article>
            </div>
            @if (cf.series.length > 0) {
              <article class="card">
                <h3 class="text-base font-display">Por dia (datas em UTC)</h3>
                <app-daily-chart
                  class="mt-4 block"
                  [series]="cf.series"
                  caption="Carregamentos e visitas (Cloudflare)"
                />
              </article>
            }
            <div class="grid gap-4 lg:grid-cols-2 xl:grid-cols-4">
              <article class="card">
                <h3 class="text-base font-display mb-3">Páginas</h3>
                <app-bar-list
                  [items]="cfTopPages()"
                  caption="Páginas (Cloudflare)"
                  labelHeader="Página"
                />
              </article>
              <article class="card">
                <h3 class="text-base font-display mb-3">Origem</h3>
                <app-bar-list
                  [items]="cfReferrers()"
                  caption="Origem (Cloudflare)"
                  labelHeader="Domínio"
                  valueHeader="Visitas"
                />
              </article>
              <article class="card">
                <h3 class="text-base font-display mb-3">Dispositivos</h3>
                <app-bar-list
                  [items]="cfDevices()"
                  caption="Dispositivos (Cloudflare)"
                  labelHeader="Dispositivo"
                  [showShare]="true"
                />
              </article>
              <article class="card">
                <h3 class="text-base font-display mb-3">Países</h3>
                <app-bar-list
                  [items]="cfCountries()"
                  caption="Países (Cloudflare)"
                  labelHeader="País"
                  [showShare]="true"
                />
              </article>
            </div>
            <p class="text-xs text-brand-600">
              Fonte: Cloudflare Web Analytics (valores estimados pelo Cloudflare
              @if (cf.sampleInterval && cf.sampleInterval > 1) {
                , amostragem 1:{{ cf.sampleInterval }}
              }
              ). Atualizado a cada 5 minutos.
            </p>
          }
        }
      </section>

      <aside class="rounded-xl border border-brand-100 bg-white p-5 text-sm text-brand-700">
        <h2 class="text-base font-display text-brand-900">Como os números são medidos</h2>
        <dl class="mt-3 grid gap-3 md:grid-cols-2">
          <div>
            <dt class="font-semibold text-brand-900">Visualização de página</dt>
            <dd>Cada abertura de uma página pública do site.</dd>
          </div>
          <div>
            <dt class="font-semibold text-brand-900">Visita</dt>
            <dd>
              Primeira página aberta por quem chegou de fora do site (busca, rede social, link ou
              digitação). Recarregar a página não conta como visita nova.
            </dd>
          </div>
          <div>
            <dt class="font-semibold text-brand-900">Origem</dt>
            <dd>
              Apenas o domínio de onde a pessoa veio (ex.: google.com), nunca o endereço completo.
            </dd>
          </div>
          <div>
            <dt class="font-semibold text-brand-900">Privacidade</dt>
            <dd>
              Sem cookies, IP ou identificadores. Robôs, o painel e navegadores com GPC/“Não
              rastrear” ficam de fora. Os registros são apagados após cerca de 13 meses.
            </dd>
          </div>
        </dl>
      </aside>
    </section>
  `,
})
export class AdminAccessComponent {
  private readonly service = inject(AdminAnalyticsService);

  readonly period = signal<PeriodFilter>(lastDays(30));
  private readonly period$ = toObservable(this.period);

  readonly overview = toSignal(
    this.period$.pipe(switchMap((p) => loadable(this.service.getOverview(p)))),
    { initialValue: LOADING as Loadable<AccessOverview> },
  );
  readonly cloudflare = toSignal(
    this.period$.pipe(switchMap((p) => loadable(this.service.getCloudflare(p)))),
    { initialValue: LOADING as Loadable<CloudflareAnalytics> },
  );

  readonly overviewLoading = computed(() => this.overview().status === 'loading');
  readonly overviewError = computed(() => {
    const state = this.overview();
    return state.status === 'error' ? state.message : null;
  });
  readonly overviewData = computed(() => {
    const state = this.overview();
    return state.status === 'ready' ? state.data : null;
  });

  readonly cloudflareLoading = computed(() => this.cloudflare().status === 'loading');
  readonly cloudflareError = computed(() => {
    const state = this.cloudflare();
    return state.status === 'error' ? state.message : null;
  });
  readonly cloudflareData = computed(() => {
    const state = this.cloudflare();
    return state.status === 'ready' ? state.data : null;
  });

  readonly topPages = computed<BarListItem[]>(
    () =>
      this.overviewData()?.topPages.map((p) => ({
        label: pageLabel(p.path),
        value: p.pageViews,
      })) ?? [],
  );
  readonly sources = computed<BarListItem[]>(
    () =>
      this.overviewData()?.sources.map((s) => ({
        label: SOURCE_LABELS[s.source] ?? s.source,
        value: s.visits,
      })) ?? [],
  );
  readonly referrers = computed<BarListItem[]>(
    () => this.overviewData()?.topReferrers.map((r) => ({ label: r.host, value: r.visits })) ?? [],
  );
  readonly devices = computed<BarListItem[]>(
    () =>
      this.overviewData()?.devices.map((d) => ({
        label: deviceLabel(d.device),
        value: d.pageViews,
      })) ?? [],
  );
  readonly lastEventText = computed(() =>
    formatDateTimeBr(this.overviewData()?.lastEventAt ?? null),
  );

  format(value: number): string {
    return value.toLocaleString('pt-BR');
  }

  formatDate(iso: string): string {
    return formatDateBr(iso);
  }

  /** O servidor encurtou o período para caber nos limites do plano do Cloudflare. */
  readonly cfPartialRange = computed(() => {
    const data = this.cloudflareData();
    return !!data && data.configured && data.rangeStart > this.period().from;
  });

  readonly cfTopPages = computed(() => toItems(this.cloudflareData()?.topPages));
  readonly cfReferrers = computed(() => toItems(this.cloudflareData()?.topReferrers));
  readonly cfCountries = computed(() => toItems(this.cloudflareData()?.countries));
  readonly cfDevices = computed<BarListItem[]>(
    () =>
      this.cloudflareData()?.devices.map((d) => ({
        label: deviceLabel(d.label),
        value: d.count,
      })) ?? [],
  );

  reload(): void {
    this.period.set({ ...this.period() });
  }
}
