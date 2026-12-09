import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { switchMap } from 'rxjs';
import { AdminAnalyticsService } from '../../../core/services/admin-analytics.service';
import { LocationSummary } from '../../../core/models/analytics.model';
import { LOADING, Loadable, loadable } from '../../../core/utils/loadable';
import { PeriodFilter, lastDays } from '../../../core/utils/period';
import { PeriodFilterComponent } from '../shared/period-filter.component';
import { MockBadgeComponent } from '../shared/mock-badge.component';
import { BarListComponent, BarListItem } from '../shared/bar-list.component';
import { LoadingSkeletonComponent } from '../../../shared/components/loading-skeleton/loading-skeleton.component';

@Component({
  selector: 'app-admin-locations',
  imports: [PeriodFilterComponent, MockBadgeComponent, BarListComponent, LoadingSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="space-y-6" aria-labelledby="locations-title">
      <header class="flex flex-col gap-4 xl:flex-row xl:items-end xl:justify-between">
        <div>
          <h1 id="locations-title" class="text-2xl font-display">Localizações</h1>
          <p class="text-sm text-brand-700">
            Cidades aproximadas das visualizações, informadas pelo Cloudflare (sem IP).
          </p>
        </div>
        <app-period-filter [value]="period()" (valueChange)="period.set($event)" />
      </header>

      @if (loading()) {
        <app-loading-skeleton [height]="220" />
      } @else if (error(); as message) {
        <div class="card border-red-200 bg-red-50 text-red-900" role="alert">
          <p class="font-semibold">Não foi possível carregar as localizações.</p>
          <p class="mt-1 text-sm">{{ message }}</p>
        </div>
      } @else if (data(); as d) {
        <app-mock-badge [isMock]="d.isMock" />
        <article class="card">
          <h2 class="text-lg font-display mb-3">Cidades</h2>
          <app-bar-list
            [items]="cities()"
            caption="Visualizações por cidade"
            labelHeader="Cidade / UF"
            valueHeader="Visualizações"
            [showShare]="true"
            emptyText="Sem dados de localização no período."
          />
          @if (cities().length === 0) {
            <p class="mt-3 text-xs text-brand-600">
              A localização aproximada só é registrada quando a API está atrás do Cloudflare com o
              segredo de origem configurado e a transformação “Add visitor location headers” ativa
              (veja <code>docs/CLOUDFLARE.md</code>). Sem isso, nenhuma localização é inventada.
            </p>
          }
        </article>
      }
    </section>
  `,
})
export class AdminLocationsComponent {
  private readonly service = inject(AdminAnalyticsService);

  readonly period = signal<PeriodFilter>(lastDays(30));
  private readonly state = toSignal(
    toObservable(this.period).pipe(switchMap((p) => loadable(this.service.getLocations(p)))),
    { initialValue: LOADING as Loadable<LocationSummary> },
  );

  readonly loading = computed(() => this.state().status === 'loading');
  readonly error = computed(() => {
    const s = this.state();
    return s.status === 'error' ? s.message : null;
  });
  readonly data = computed(() => {
    const s = this.state();
    return s.status === 'ready' ? s.data : null;
  });
  readonly cities = computed<BarListItem[]>(
    () =>
      this.data()?.entries.map((e) => ({
        label: e.region ? `${e.city} / ${e.region}` : e.city,
        value: e.visits,
      })) ?? [],
  );
}
