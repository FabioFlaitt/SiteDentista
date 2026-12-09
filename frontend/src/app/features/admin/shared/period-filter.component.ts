import {
  ChangeDetectionStrategy,
  Component,
  EventEmitter,
  Input,
  Output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  MAX_PERIOD_DAYS,
  PeriodFilter,
  lastDays,
  localIsoDate,
  validatePeriod,
} from '../../../core/utils/period';

interface Preset {
  label: string;
  days: number;
}

/** Período do painel: atalhos (7/30/90 dias) ou datas livres, validadas como na API. */
@Component({
  selector: 'app-period-filter',
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form
      class="flex flex-col gap-3 rounded-xl border border-brand-100 bg-white p-4"
      (ngSubmit)="apply()"
      aria-label="Período"
    >
      <div class="flex flex-wrap gap-2" role="group" aria-label="Atalhos de período">
        @for (preset of presets; track preset.days) {
          <button
            type="button"
            class="rounded-lg border px-3 py-2 text-sm min-h-[40px]"
            [class.border-brand-700]="activePreset() === preset.days"
            [class.bg-brand-700]="activePreset() === preset.days"
            [class.text-white]="activePreset() === preset.days"
            [class.border-brand-200]="activePreset() !== preset.days"
            [attr.aria-pressed]="activePreset() === preset.days"
            (click)="choosePreset(preset.days)"
          >
            {{ preset.label }}
          </button>
        }
      </div>
      <div class="flex flex-col sm:flex-row sm:items-end gap-3">
        <label class="text-sm text-brand-700">
          De
          <input
            type="date"
            class="block mt-1 rounded-lg border border-brand-200 px-3 py-2 text-sm"
            [(ngModel)]="localFrom"
            name="from"
            [max]="localTo || today"
            required
          />
        </label>
        <label class="text-sm text-brand-700">
          Até
          <input
            type="date"
            class="block mt-1 rounded-lg border border-brand-200 px-3 py-2 text-sm"
            [(ngModel)]="localTo"
            name="to"
            [min]="localFrom"
            required
          />
        </label>
        <button type="submit" class="btn-primary">Aplicar</button>
      </div>
      @if (error()) {
        <p class="text-sm text-red-800" role="alert">{{ error() }}</p>
      }
    </form>
  `,
})
export class PeriodFilterComponent {
  @Input() set value(v: PeriodFilter) {
    this.localFrom = v.from;
    this.localTo = v.to;
    this.activePreset.set(this.matchingPreset(v));
  }
  @Output() valueChange = new EventEmitter<PeriodFilter>();

  readonly presets: Preset[] = [
    { label: '7 dias', days: 7 },
    { label: '30 dias', days: 30 },
    { label: '90 dias', days: 90 },
  ];
  readonly today = localIsoDate();
  readonly maxDays = MAX_PERIOD_DAYS;
  readonly activePreset = signal<number | null>(null);
  readonly error = signal<string | null>(null);

  localFrom = '';
  localTo = '';

  choosePreset(days: number): void {
    const period = lastDays(days);
    this.localFrom = period.from;
    this.localTo = period.to;
    this.emit(period);
  }

  apply(): void {
    this.emit({ from: this.localFrom, to: this.localTo });
  }

  private emit(period: PeriodFilter): void {
    const error = validatePeriod(period);
    this.error.set(error);
    if (error) return;
    this.activePreset.set(this.matchingPreset(period));
    this.valueChange.emit(period);
  }

  private matchingPreset(period: PeriodFilter): number | null {
    for (const preset of this.presets) {
      const candidate = lastDays(preset.days);
      if (candidate.from === period.from && candidate.to === period.to) return preset.days;
    }
    return null;
  }
}
