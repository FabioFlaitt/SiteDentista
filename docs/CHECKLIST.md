# Checklist final de validação

Marque cada item antes de considerar o site pronto para publicação.

## Dados oficiais e conteúdo

- [ ] CRO-SP 145594 aparece no cabeçalho, no topo, em "Sobre" e no rodapé.
- [ ] WhatsApp `(16) 99750-2033` abre `wa.me/5516997502033` com mensagem pré-preenchida.
- [ ] Instagram e Linktree com links funcionais.
- [ ] Endereço completo correto no rodapé, na localização e no botão de rota.
- [ ] Nenhuma biografia, formação, especialidade, horário ou serviço inventado (itens "a confirmar").
- [ ] Especialidade anunciada somente se registrada no CFO.
- [ ] Imagens de pacientes só com TCLE e nunca do transcurso de procedimentos (Res. CFO-196/2019).
- [ ] Política de Privacidade revisada pela profissional (e, se possível, assessoria jurídica).

## Site público

- [ ] Mobile-first validado em 360, 390, 768, 1024 e 1440 px (sem rolagem horizontal).
- [ ] Um `<h1>` por página; links "Pular para o conteúdo" funcionando.
- [ ] Menu do celular abre/fecha e anuncia o estado ("Abrir menu"/"Fechar menu").
- [ ] Botão flutuante do WhatsApp não cobre o rodapé.
- [ ] Mapa só carrega após "Mostrar mapa".
- [ ] Página 404 personalizada com `noindex`.
- [ ] `/sitemap.xml` e `/robots.txt` acessíveis; `/admin` com `noindex`.
- [ ] "Ver código-fonte" de `/sobre`, `/servicos` etc. mostra o conteúdo e o título da página (prerender).
- [ ] Prévia de link (WhatsApp/Instagram) mostra título, descrição e `og-image.jpg`.
- [ ] Console do navegador sem erros e sem violações de CSP.
- [ ] `prefers-reduced-motion` respeitado; navegação completa por teclado.

## Painel administrativo

- [ ] `/admin/*` redireciona ao login sem sessão; a API responde 401 sem sessão e 403 sem o papel Admin.
- [ ] Login funcional; cookie `__Host-bm_session` com `HttpOnly`, `Secure`, `SameSite=Strict`.
- [ ] Sair encerra a sessão; troca de senha em *Conta* funciona.
- [ ] Resumo, Acessos, Localizações, Cliques WhatsApp e Conta carregam (também no celular).
- [ ] Sem dados: mensagem "Ainda não há acessos registrados"; Cloudflare sem configuração: "Integração não configurada".
- [ ] Em produção nenhum selo "Dados de demonstração" aparece.
- [ ] Filtro de período (7/30/90 dias e datas livres) afeta todos os números.

## Backend

- [ ] `GET /api/health` responde 200.
- [ ] Swagger só em `Development`.
- [ ] CORS limitado às origens configuradas (com `https://`).
- [ ] Rate limit por IP em `/api/analytics/events` e `/api/auth/login`.
- [ ] Respostas com `Cache-Control: no-store` e cabeçalhos de segurança.
- [ ] Migrações aplicadas na inicialização; tabela `DataProtectionKeys` criada.
- [ ] `dotnet test` (134 testes) e `dotnet list package --vulnerable` sem pendências.
- [x] **Migrar para .NET 10 LTS** (feito em 09/12/2026; o .NET 8 saiu de suporte em 10/11/2026).

## Infraestrutura

- [ ] CI verde: Prettier, ESLint, `npm audit` de produção, testes e build (frontend); build, testes e auditoria NuGet (backend).
- [ ] Domínios `www` e `api` no Cloudflare, SSL *Full (strict)*, HSTS e DNSSEC.
- [ ] Segredo de origem (`X-Origin-Verify`) configurado no Cloudflare e na Render.
- [ ] Postgres em plano com backup (o gratuito expira em 30 dias).
- [ ] `AdminSeed__Enabled=false` e senha do seed apagada após o primeiro acesso.
- [ ] 2FA nas contas Render, Cloudflare e GitHub.
