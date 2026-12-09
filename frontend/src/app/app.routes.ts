import { Routes } from '@angular/router';

export const routes: Routes = [
  // Precisa vir antes do layout público, cujo '**' captura qualquer outro caminho.
  {
    path: 'admin',
    loadChildren: () => import('./features/admin/admin.routes').then((m) => m.ADMIN_ROUTES),
  },
  {
    path: '',
    loadComponent: () =>
      import('./layout/public-layout/public-layout.component').then((m) => m.PublicLayoutComponent),
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () => import('./features/home/home.component').then((m) => m.HomeComponent),
        data: {
          title: 'Dra. Bruna Molina — Cirurgiã-Dentista em Araraquara/SP',
          description:
            'Atendimento odontológico com atenção à estética, saúde e funcionalidade do sorriso. CRO-SP 145594.',
        },
      },
      {
        path: 'sobre',
        loadComponent: () =>
          import('./features/about/about.component').then((m) => m.AboutComponent),
        data: {
          title: 'Sobre a Dra. Bruna Molina — CRO-SP 145594',
          description: 'Conheça a Dra. Bruna Naiara Molina, cirurgiã-dentista em Araraquara/SP.',
        },
      },
      {
        path: 'servicos',
        loadComponent: () =>
          import('./features/services/services.component').then((m) => m.ServicesPageComponent),
        data: {
          title: 'Serviços Odontológicos — Dra. Bruna Molina',
          description:
            'Lista de serviços odontológicos oferecidos. Entre em contato para informações.',
        },
      },
      {
        path: 'localizacao',
        loadComponent: () =>
          import('./features/location/location.component').then((m) => m.LocationPageComponent),
        data: {
          title: 'Localização — Dra. Bruna Molina em Araraquara/SP',
          description: 'Endereço, horários e rota até o consultório.',
        },
      },
      {
        path: 'contato',
        loadComponent: () =>
          import('./features/contact/contact.component').then((m) => m.ContactPageComponent),
        data: {
          title: 'Contato — Dra. Bruna Molina',
          description: 'Fale pelo WhatsApp, Instagram ou formulário.',
        },
      },
      {
        path: 'privacidade',
        loadComponent: () =>
          import('./features/privacy/privacy.component').then((m) => m.PrivacyComponent),
        data: {
          title: 'Política de Privacidade — Dra. Bruna Molina',
          description:
            'Como o site da Dra. Bruna Molina trata dados de visitantes: medição sem cookies, dados mínimos e seus direitos pela LGPD.',
        },
      },
      // 404 dentro do layout público (menu, rodapé e WhatsApp continuam disponíveis).
      {
        path: '**',
        loadComponent: () =>
          import('./features/not-found/not-found.component').then((m) => m.NotFoundComponent),
        data: { title: 'Página não encontrada', robots: 'noindex' },
      },
    ],
  },
];
