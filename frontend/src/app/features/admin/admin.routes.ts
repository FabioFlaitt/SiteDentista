import { Routes } from '@angular/router';
import { adminAuthGuard } from '../../core/guards/auth.guard';
import { adminChartProviders } from './shared/admin-charts.providers';

const NO_INDEX = 'noindex, nofollow';

/**
 * Rotas do painel, carregadas sob demanda (`loadChildren`): nada daqui — nem o
 * Chart.js — entra no bundle do site público.
 *
 * O guard só melhora a navegação; quem protege os dados é a API, que exige sessão
 * válida e o papel "Admin" em todos os endpoints `/api/admin/*`.
 */
export const ADMIN_ROUTES: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./login/admin-login.component').then((m) => m.AdminLoginComponent),
    data: { title: 'Login administrativo', robots: NO_INDEX },
  },
  {
    path: '',
    canActivate: [adminAuthGuard],
    providers: [adminChartProviders],
    loadComponent: () =>
      import('../../layout/admin-layout/admin-layout.component').then(
        (m) => m.AdminLayoutComponent,
      ),
    data: { robots: NO_INDEX },
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./dashboard/admin-dashboard.component').then((m) => m.AdminDashboardComponent),
        data: { title: 'Resumo — Painel administrativo', robots: NO_INDEX },
      },
      {
        path: 'acessos',
        loadComponent: () =>
          import('./access/admin-access.component').then((m) => m.AdminAccessComponent),
        data: { title: 'Acessos — Painel administrativo', robots: NO_INDEX },
      },
      // Endereço antigo da tela de tráfego.
      { path: 'traffic', pathMatch: 'full', redirectTo: 'acessos' },
      {
        path: 'locations',
        loadComponent: () =>
          import('./locations/admin-locations.component').then((m) => m.AdminLocationsComponent),
        data: { title: 'Localizações — Painel administrativo', robots: NO_INDEX },
      },
      {
        path: 'whatsapp-clicks',
        loadComponent: () =>
          import('./whatsapp-clicks/admin-whatsapp.component').then(
            (m) => m.AdminWhatsAppComponent,
          ),
        data: { title: 'Cliques no WhatsApp — Painel administrativo', robots: NO_INDEX },
      },
      {
        path: 'conta',
        loadComponent: () =>
          import('./account/admin-account.component').then((m) => m.AdminAccountComponent),
        data: { title: 'Conta — Painel administrativo', robots: NO_INDEX },
      },
    ],
  },
];
