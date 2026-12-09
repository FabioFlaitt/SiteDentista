import { ChangeDetectionStrategy, Component, Input, computed, signal } from '@angular/core';
import { ChartConfiguration } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { DailyAccessPoint } from '../../../core/models/analytics.model';
import { formatDateBr, formatDayMonth } from '../../../core/utils/period';

/** Cores validadas (contraste, croma e daltonismo) para as duas séries. */
export const SERIES_COLORS = { pageViews: '#0089a3', visits: '#c27c12' } as const;

/**
 * Visualizações e visitas por dia: duas séries na mesma unidade (um único eixo),
 * linhas de 2px, legenda + dica ao passar o mouse, e a mesma informação em tabela.
 */
@Component({
  selector: 'app-daily-chart',
  imports: [BaseChartDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="h-72">
      <canvas
        baseChart
        role="img"
        [attr.aria-label]="ariaLabel()"
        [type]="'line'"
        [data]="chartData()"
        [options]="options"
      ></canvas>
    </div>
    <details class="mt-4 text-sm">
      <summary class="cursor-pointer text-brand-700">Ver os dados em tabela</summary>
      <div class="mt-2 max-h-72 overflow-auto">
        <table class="w-full">
          <caption class="sr-only">
            {{
              caption
            }}
            por dia
          </caption>
          <thead class="text-left text-xs uppercase tracking-wide text-brand-600">
            <tr>
              <th scope="col" class="py-1">Dia</th>
              <th scope="col" class="py-1 text-right">Visualizações</th>
              <th scope="col" class="py-1 text-right">Visitas</th>
            </tr>
          </thead>
          <tbody>
            @for (point of points(); track point.date) {
              <tr class="border-t border-brand-100">
                <td class="py-1">{{ formatDate(point.date) }}</td>
                <td class="py-1 text-right tabular-nums">{{ point.pageViews }}</td>
                <td class="py-1 text-right tabular-nums">{{ point.visits }}</td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </details>
  `,
})
export class DailyChartComponent {
  private readonly pointsSignal = signal<DailyAccessPoint[]>([]);

  @Input({ required: true }) set series(value: DailyAccessPoint[]) {
    this.pointsSignal.set(value ?? []);
  }
  @Input() caption = 'Visualizações e visitas';

  readonly points = this.pointsSignal.asReadonly();
  readonly formatDate = formatDateBr;

  readonly ariaLabel = computed(() => {
    const pts = this.pointsSignal();
    const views = pts.reduce((s, p) => s + p.pageViews, 0);
    const visits = pts.reduce((s, p) => s + p.visits, 0);
    return `${this.caption}: gráfico de linhas com ${pts.length} dias, ${views} visualizações e ${visits} visitas no total. Os valores diários estão na tabela abaixo.`;
  });

  readonly chartData = computed<ChartConfiguration<'line'>['data']>(() => {
    const pts = this.pointsSignal();
    return {
      labels: pts.map((p) => formatDayMonth(p.date)),
      datasets: [
        {
          label: 'Visualizações de página',
          data: pts.map((p) => p.pageViews),
          borderColor: SERIES_COLORS.pageViews,
          backgroundColor: SERIES_COLORS.pageViews,
          borderWidth: 2,
          pointRadius: pts.length <= 31 ? 3 : 0,
          pointHoverRadius: 5,
          tension: 0.25,
        },
        {
          label: 'Visitas',
          data: pts.map((p) => p.visits),
          borderColor: SERIES_COLORS.visits,
          backgroundColor: SERIES_COLORS.visits,
          borderWidth: 2,
          borderDash: [6, 4],
          pointStyle: 'rectRot',
          pointRadius: pts.length <= 31 ? 3 : 0,
          pointHoverRadius: 5,
          tension: 0.25,
        },
      ],
    };
  });

  readonly options: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    animation: false,
    interaction: { mode: 'index', intersect: false },
    plugins: {
      legend: { position: 'bottom', labels: { usePointStyle: true, color: '#1f3237' } },
      tooltip: { enabled: true },
    },
    scales: {
      x: { grid: { display: false }, ticks: { color: '#3f7079', maxRotation: 0, autoSkip: true } },
      y: {
        beginAtZero: true,
        grid: { color: '#e3edef' },
        ticks: { color: '#3f7079', precision: 0 },
      },
    },
  };
}
