export interface PeriodFilter {
  /** AAAA-MM-DD (data local, inclusiva) */
  from: string;
  /** AAAA-MM-DD (data local, inclusiva) */
  to: string;
}

export const MAX_PERIOD_DAYS = 366;

const ISO_DATE = /^(\d{4})-(\d{2})-(\d{2})$/;

/**
 * Data local em AAAA-MM-DD. (Não usar toISOString(): ela converte para UTC e, no
 * horário de Brasília, depois das 21h já devolve o dia seguinte.)
 */
export function localIsoDate(date: Date = new Date()): string {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

/** Período com os últimos `days` dias, terminando hoje (inclusive). */
export function lastDays(days: number, today: Date = new Date()): PeriodFilter {
  const end = new Date(today.getFullYear(), today.getMonth(), today.getDate());
  const start = new Date(end);
  start.setDate(start.getDate() - (days - 1));
  return { from: localIsoDate(start), to: localIsoDate(end) };
}

function toUtcDay(iso: string): number | null {
  const match = ISO_DATE.exec(iso);
  if (!match) return null;
  const [, y, m, d] = match;
  const time = Date.UTC(Number(y), Number(m) - 1, Number(d));
  const check = new Date(time);
  // Rejeita datas como 2026-02-31.
  if (check.getUTCMonth() !== Number(m) - 1 || check.getUTCDate() !== Number(d)) return null;
  return time / 86_400_000;
}

export function daysInPeriod(period: PeriodFilter): number {
  const from = toUtcDay(period.from);
  const to = toUtcDay(period.to);
  return from === null || to === null ? 0 : to - from + 1;
}

/** Mesmas regras da API (que valida de novo no servidor). */
export function validatePeriod(period: PeriodFilter): string | null {
  const from = toUtcDay(period.from);
  const to = toUtcDay(period.to);
  if (from === null || to === null) return 'Informe datas válidas.';
  if (from > to) return 'A data inicial deve ser anterior ou igual à data final.';
  if (to - from + 1 > MAX_PERIOD_DAYS) return `O período máximo é de ${MAX_PERIOD_DAYS} dias.`;
  return null;
}

/** "2026-11-05" → "05/11/2026" sem passar por Date (evita deslocamento de fuso). */
export function formatDateBr(iso: string): string {
  const match = ISO_DATE.exec(iso.slice(0, 10));
  if (!match) return iso;
  const [, y, m, d] = match;
  return `${d}/${m}/${y}`;
}

/** "2026-11-05" → "05/11" (rótulos curtos de gráfico). */
export function formatDayMonth(iso: string): string {
  return formatDateBr(iso).slice(0, 5);
}
