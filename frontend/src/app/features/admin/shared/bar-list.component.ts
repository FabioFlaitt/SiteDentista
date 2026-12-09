import { ChangeDetectionStrategy, Component, Input, computed, signal } from '@angular/core';

export interface BarListItem {
  label: string;
  value: number;
}

/**
 * Ranking em tabela com barra horizontal (uma só cor = magnitude). É uma tabela de
 * verdade: o número fica sempre visível em texto, então a cor nunca é a única pista.
 */
@Component({
  selector: 'app-bar-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (rows().length === 0) {
      <p class="text-sm text-brand-600">{{ emptyText }}</p>
    } @else {
      <table class="w-full text-sm">
        <caption class="sr-only">
          {{
            caption
          }}
        </caption>
        <thead class="text-left text-xs uppercase tracking-wide text-brand-600">
          <tr>
            <th scope="col" class="py-2 font-medium">{{ labelHeader }}</th>
            <th scope="col" class="py-2 font-medium text-right">{{ valueHeader }}</th>
          </tr>
        </thead>
        <tbody>
          @for (row of rows(); track row.label) {
            <tr class="border-t border-brand-100">
              <td class="py-2 pr-3 align-top">
                <span class="block truncate text-brand-900" [title]="row.label">{{
                  row.label
                }}</span>
                <span class="mt-1 block h-2 rounded-full bg-brand-50" aria-hidden="true">
                  <span
                    class="block h-2 rounded-full bg-[#0089a3]"
                    [style.width.%]="row.percent"
                  ></span>
                </span>
              </td>
              <td class="py-2 text-right align-top font-semibold tabular-nums text-brand-900">
                {{ row.value.toLocaleString('pt-BR') }}
                @if (showShare) {
                  <span class="block text-xs font-normal text-brand-600">{{ row.share }}%</span>
                }
              </td>
            </tr>
          }
        </tbody>
      </table>
    }
  `,
})
export class BarListComponent {
  private readonly itemsSignal = signal<BarListItem[]>([]);

  @Input({ required: true }) set items(value: BarListItem[]) {
    this.itemsSignal.set(value ?? []);
  }
  @Input() caption = '';
  @Input() labelHeader = 'Item';
  @Input() valueHeader = 'Total';
  @Input() emptyText = 'Sem dados no período.';
  @Input() showShare = false;

  readonly rows = computed(() => {
    const items = this.itemsSignal().filter((i) => i.value > 0);
    const max = Math.max(...items.map((i) => i.value), 1);
    const total = items.reduce((sum, i) => sum + i.value, 0) || 1;
    return items.map((i) => ({
      ...i,
      percent: Math.max(2, Math.round((i.value / max) * 100)),
      share: Math.round((i.value / total) * 100),
    }));
  });
}
