export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5080',
  siteUrl: 'http://localhost:4200',
  /** Envia visualizações/cliques para a API. Desligado em dev para não misturar dados de teste. */
  analyticsEnabled: false,
  /** Painel com dados simulados (sempre com o selo "Dados de demonstração"). Nunca em produção. */
  useMockAdminData: true,
  /** Exibe exemplos de credenciais marcados como demonstração. Nunca em produção. */
  showDemoContent: true,
};
