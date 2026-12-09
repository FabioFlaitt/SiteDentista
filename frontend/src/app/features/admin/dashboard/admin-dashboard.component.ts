import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';
import { AdminAnalyticsService } from '../../../core/services/admin-analytics.service';
import { AccessOverview } from '../../../core/models/analytics.model';
import { LOADING, Loadable, loadable } from '../../../core/utils/loadable';
import { PeriodFilter, lastDays } from '../../../core/utils/period';
import { PeriodFilterComponent } from '../shared/period-filter.component';
import { MockBadgeComponent } from '../shared/mock-badge.component';
import { BarListComponent, BarListItem } from '../shared/bar-list.component';
import { LoadingSkeletonComponent } from '../../../shared/components/loading-skeleton/loading-skeleton.component';
import { pageLabel } from '../access/admin-access.component';

@Component({
  selector: 'app-admin-dashboard',
  imports: [
    RouterLink,
    PeriodFilterComponent,
    MockBadgeComponent,
    BarListComponent,
    LoadingSkeletonComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="space-y-6" aria-labelledby="dashboard-title">
      <header class="flex flex-col gap-4 xl:flex-row xl:items-end xl:justify-between">
        <div>
          <h1 id="dashboard-title" class="text-2xl font-display">Resumo</h1>
          <p class="text-sm text-brand-700">Visão geral do período selecionado.</p>
        </div>
        <app-period-filter [value]="period()" (valueChange)="period.set($event)" />
      </header>

      @if (loading()) {
        <div class="grid gap-4 md:grid-cols-3">
          <app-loading-skeleton [height]="96" />
          <app-loading-skeleton [height]="96" />
          <app-loading-skeleton [height]="96" />
        </div>
      } @else if (error(); as message) {
        <div class="card border-red-200 bg-red-50 text-red-900" role="alert">
          <p class="font-semibold">Não foi possível carregar o resumo.</p>
          <p class="mt-1 text-sm">{{ message }}</p>
        </div>
      } @else if (data(); as d) {
        <app-mock-badge [isMock]="d.isMock" />
        <div class="grid gap-4 md:grid-cols-3">
          <article class="card">
            <p class="text-xs uppercase tracking-wide text-brand-600">Visualizações de página</p>
            <p class="mt-1 text-3xl font-display tabular-nums">
              {{ d.pageViews.toLocaleString('pt-BR') }}
            </p>
          </article>
          <article class="card">
            <p class="text-xs uppercase tracking-wide text-brand-600">Visitas</p>
            <p class="mt-1 text-3xl font-display tabular-nums">
              {{ d.visits.toLocaleString('pt-BR') }}
            </p>
          </article>
          <article class="card">
            <p class="text-xs uppercase tracking-wide text-brand-600">Cliques no WhatsApp</p>
            <p class="mt-1 text-3xl font-display tabular-nums">
              {{ d.whatsAppClicks.toLocaleString('pt-BR') }}
            </p>
            <p class="mt-1 text-xs text-brand-600">intenção de contato, não agendamento</p>
          </article>
        </div>

        <article class="card">
          <div class="mb-3 flex items-center justify-between gap-3">
            <h2 class="text-lg font-display">Páginas mais acessadas</h2>
            <a routerLink="/admin/acessos" class="text-sm">Ver todos os acessos</a>
          </div>
          <app-bar-list
            [items]="topPages()"
            caption="Páginas mais acessadas"
            labelHeader="Página"
            valueHeader="Visualizações"
            [emptyText]="
              d.hasData
                ? 'Sem visualizações no período.'
                : 'Ainda não há acessos registrados neste período.'
            "
          />
        </article>
      }
    </section>
  `,
})
export class AdminDashboardComponent {
  private readonly service = inject(AdminAnalyticsService);

  readonly period = signal<PeriodFilter>(lastDays(30));
  private readonly state = toSignal(
    toObservable(this.period).pipe(switchMap((p) => loadable(this.service.getOverview(p)))),
    { initialValue: LOADING as Loadable<AccessOverview> },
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
  readonly topPages = computed<BarListItem[]>(
    () =>
      this.data()
        ?.topPages.slice(0, 5)
        .map((p) => ({ label: pageLabel(p.path), value: p.pageViews })) ?? [],
  );
}
