import {
  ArcElement,
  BarController,
  BarElement,
  CategoryScale,
  DoughnutController,
  Filler,
  Legend,
  LinearScale,
  LineController,
  LineElement,
  PointElement,
  Tooltip,
} from 'chart.js';
import { provideCharts } from 'ng2-charts';

/**
 * Registra apenas os componentes do Chart.js usados no painel (linha, barra e rosca),
 * em vez de `withDefaultRegisterables()`. É fornecido na rota `/admin`, então o
 * Chart.js fica fora do bundle do site público.
 */
export const adminChartProviders = provideCharts({
  registerables: [
    LineController,
    LineElement,
    PointElement,
    BarController,
    BarElement,
    DoughnutController,
    ArcElement,
    CategoryScale,
    LinearScale,
    Filler,
    Legend,
    Tooltip,
  ],
});
