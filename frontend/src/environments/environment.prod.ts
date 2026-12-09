export const environment = {
  production: true,
  // A API precisa estar no MESMO site (subdomínio de drabrunamolina.com.br) para o
  // cookie de sessão do painel funcionar; *.onrender.com é tratado como outro site.
  apiBaseUrl: 'https://api.drabrunamolina.com.br',
  siteUrl: 'https://www.drabrunamolina.com.br',
  analyticsEnabled: true,
  useMockAdminData: false,
  showDemoContent: false,
};
