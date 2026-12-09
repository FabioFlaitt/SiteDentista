import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { switchMap } from 'rxjs';
import { AdminAnalyticsService } from '../../../core/services/admin-analytics.service';
import { WhatsAppClicksSummary } from '../../../core/models/analytics.model';
import { LOADING, Loadable, loadable } from '../../../core/utils/loadable';
import { PeriodFilter, formatDateBr, lastDays } from '../../../core/utils/period';
import { PeriodFilterComponent } from '../shared/period-filter.component';
import { MockBadgeComponent } from '../shared/mock-badge.component';
import { LoadingSkeletonComponent } from '../../../shared/components/loading-skeleton/loading-skeleton.component';
import { deviceLabel, pageLabel } from '../access/admin-access.component';

@Component({
  selector: 'app-admin-whatsapp',
  imports: [PeriodFilterComponent, MockBadgeComponent, LoadingSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="space-y-6" aria-labelledby="whatsapp-title">
      <header class="flex flex-col gap-4 xl:flex-row xl:items-end xl:justify-between">
        <div>
          <h1 id="whatsapp-title" class="text-2xl font-display">Cliques no WhatsApp</h1>
          <p class="text-sm text-brand-700">
            Cada clique representa uma intenção de contato, não um agendamento confirmado.
          </p>
        </div>
        <app-period-filter [value]="period()" (valueChange)="period.set($event)" />
      </header>

      @if (loading()) {
        <app-loading-skeleton [height]="220" />
      } @else if (error(); as message) {
        <div class="card border-red-200 bg-red-50 text-red-900" role="alert">
          <p class="font-semibold">Não foi possível carregar os cliques.</p>
          <p class="mt-1 text-sm">{{ message }}</p>
        </div>
      } @else if (data(); as d) {
        <app-mock-badge [isMock]="d.isMock" />
        <article class="card">
          <div class="mb-4 flex items-center justify-between">
            <h2 class="text-lg font-display">Total no período</h2>
            <span class="text-3xl font-display tabular-nums">{{
              d.total.toLocaleString('pt-BR')
            }}</span>
          </div>
          @if (rows().length === 0) {
            <p class="text-sm text-brand-600">Nenhum clique registrado no período.</p>
          } @else {
            <div class="overflow-x-auto">
              <table class="w-full text-sm">
                <caption class="sr-only">
                  Cliques no WhatsApp por dia, página e dispositivo
                </caption>
                <thead class="text-left text-xs uppercase tracking-wide text-brand-600">
                  <tr>
                    <th scope="col" class="py-2">Dia</th>
                    <th scope="col" class="py-2">Página</th>
                    <th scope="col" class="py-2">Dispositivo</th>
                    <th scope="col" class="py-2 text-right">Cliques</th>
                  </tr>
                </thead>
                <tbody>
                  @for (row of rows(); track row.key) {
                    <tr class="border-t border-brand-100">
                      <td class="py-2 whitespace-nowrap">{{ row.date }}</td>
                      <td class="py-2 text-brand-800">{{ row.page }}</td>
                      <td class="py-2">{{ row.device }}</td>
                      <td class="py-2 text-right font-semibold tabular-nums">{{ row.count }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </article>
      }
    </section>
  `,
})
export class AdminWhatsAppComponent {
  private readonly service = inject(AdminAnalyticsService);

  readonly period = signal<PeriodFilter>(lastDays(30));
  private readonly state = toSignal(
    toObservable(this.period).pipe(switchMap((p) => loadable(this.service.getWhatsAppClicks(p)))),
    { initialValue: LOADING as Loadable<WhatsAppClicksSummary> },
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
  readonly rows = computed(
    () =>
      this.data()?.entries.map((e) => ({
        key: `${e.date}|${e.path}|${e.device}`,
        date: formatDateBr(e.date),
        page: pageLabel(e.path),
        device: deviceLabel(e.device),
        count: e.count,
      })) ?? [],
  );
}
