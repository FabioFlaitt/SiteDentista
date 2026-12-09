import { RenderMode, ServerRoute } from '@angular/ssr';

/**
 * Páginas públicas são geradas como HTML no build (SSG): buscadores e prévias de links
 * (WhatsApp, Instagram) recebem título, descrição e conteúdo sem depender de JavaScript,
 * e o texto aparece antes do JS carregar. Painel e rotas desconhecidas seguem no
 * navegador (shell `index.csr.html`).
 */
export const serverRoutes: ServerRoute[] = [
  { path: '', renderMode: RenderMode.Prerender },
  { path: 'sobre', renderMode: RenderMode.Prerender },
  { path: 'servicos', renderMode: RenderMode.Prerender },
  { path: 'localizacao', renderMode: RenderMode.Prerender },
  { path: 'contato', renderMode: RenderMode.Prerender },
  { path: 'privacidade', renderMode: RenderMode.Prerender },
  { path: '**', renderMode: RenderMode.Client },
];
