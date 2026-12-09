# Auditoria técnica — 22/11/2026

Revisão de segurança, desempenho, acessibilidade, SEO, privacidade e implantação do site da
Dra. Bruna Molina (Angular + ASP.NET Core + PostgreSQL, Render + Cloudflare), com as correções
aplicadas no repositório.

**Resumo:** antes desta revisão o sistema **não funcionaria em produção** — o site público quebrava
ao desenhar os ícones, o login do painel nunca mantinha a sessão, o banco nunca seria criado e a
Render não conseguiria publicar a API. Além disso, Angular 18 e .NET 8 estavam fora de suporte
(o Angular com 4 vulnerabilidades *high* conhecidas). Todos os bloqueios foram corrigidos e
cobertos por testes, exceto a migração para o .NET 10 (ver §7).

## 1. Achados por prioridade

Legenda de status: ✅ corrigido · ⏳ pendente (motivo indicado) · 📝 decisão/conteúdo da profissional

### Crítica

| # | Área | Achado | Status |
|---|---|---|---|
| C1 | Front | Ícones `lucide-angular` usados sem registro: cada componente com ícone lançava erro na detecção de mudanças e a página quebrava. | ✅ registro dos ícones (`core/config/icons.ts`) + teste |
| C2 | Auth | O login gravava o cookie num esquema (`Cookies`) e a autenticação lia outro (`Identity.Application`): **toda chamada após o login respondia 401**. | ✅ cookie do próprio Identity + testes de fluxo |
| C3 | Banco | Não existia nenhuma migração EF; a inicialização engolia o erro e subia sem tabelas. | ✅ migração `InitialSchema`; falha cedo se não migrar |
| C4 | Deploy | `render.yaml` usava `runtime: dotnet`, que não existe na Render. | ✅ `backend/Dockerfile` + `runtime: docker` |
| C5 | Deploy | A Render entrega a conexão como URL `postgresql://`, formato que o Npgsql não aceita. | ✅ conversão automática + testes |
| C6 | Deploy/Auth | CORS de produção sem `https://` (nunca casava) e site/API em `*.onrender.com` = sites diferentes: o cookie do painel nunca voltaria. | ✅ origens explícitas; domínio próprio documentado como requisito |
| C7 | Plataforma | **.NET 8 sem suporte desde 10/11/2026** (sem correções de segurança). | ✅ migrado para o **.NET 10 LTS** em 09/12/2026 (ver §8) |
| C8 | Plataforma | Angular 18 sem suporte, com 4 vulnerabilidades *high* (XSS) em dependências de produção. | ✅ Angular **21 LTS**; `npm audit` de produção = 0 |

### Alta

| # | Área | Achado | Status |
|---|---|---|---|
| A1 | Dependências | Pacote legado `Microsoft.AspNetCore.Authentication.Cookies 2.3.0` trazia `System.Security.Cryptography.Xml/Pkcs` e `WebUtilities` com vulnerabilidades *High*. | ✅ removido (já vem no framework); NuGet vulnerável = 0 |
| A2 | Abuso | *Rate limit* era um balde **global**: 10 tentativas de qualquer pessoa bloqueavam o login de todos. | ✅ limite por IP, configurável + teste 429 |
| A3 | Autorização | Política "Admin" exigia só estar autenticado. | ✅ papel `Admin` exigido no servidor + teste 403 |
| A4 | CSRF | README dizia "antiforgery habilitado", mas não havia nada além de `SameSite=Lax`. | ✅ `SameSite=Strict`, prefixo `__Host-`, checagem de `Origin`, CORS fechado |
| A5 | Sessão | Chaves do Data Protection no disco efêmero: sessões perdidas a cada reinício/sono da Render. | ✅ chaves no banco (`DataProtectionKeys`) |
| A6 | Cabeçalhos | Site sem CSP/HSTS; API sem `no-store` (dados do painel podiam ficar em cache de CDN). | ✅ CSP e cabeçalhos no `render.yaml`/`vercel.json`; API com CSP `default-src 'none'` e `no-store` |
| A7 | DoS | Corpo de até ~30 MB aceito no endpoint público. | ✅ 64 KB global; 2 KB eventos; 4 KB login |
| A8 | Vazamento | Mensagem de qualquer `ArgumentException` (inclusive de framework/banco) voltava ao cliente. | ✅ só erros de validação próprios; resto = 500 genérico |
| A9 | Integridade | Cabeçalhos de localização (`CF-*`, `X-Vercel-*`) aceitos de qualquer cliente. | ✅ só confiáveis com origem Cloudflare verificada (segredo) |
| A10 | Métricas | Nenhuma visualização de página era enviada (só cliques); "visitantes únicos" por hash de user-agent (impreciso e quase identificador). | ✅ coleta sem cookies com "visitas"; hash removido |
| A11 | Painel | `effect()` escrevendo em *signal* (erro NG0600) deixava as telas presas; sem tratamento de erro; respostas fora de ordem. | ✅ `toSignal` + `switchMap` e estados explícitos |
| A12 | Conta | Não havia troca de senha (docs mandavam alterar "direto no banco"). | ✅ tela **Conta** + endpoint com senha atual |
| A13 | Ética (CFO) | Galeria publicava foto da profissional **executando procedimento em paciente** — a Res. CFO-196/2019, art. 3º, proíbe imagens do transcurso de procedimentos. | ✅ retirada da galeria · 📝 a profissional decide (o arquivo original segue em `public/images/`) |
| A14 | CI/CD | Lint e formatação com `continue-on-error`; mudanças detectadas só no último commit; token do Actions sem restrição. | ✅ etapas bloqueantes, diff do push inteiro, `permissions: contents: read`, auditoria de dependências |
| A15 | Dados | Postgres gratuito da Render **expira em 30 dias** e não tem backup (docs diziam 90). | ⏳ decisão de plano (pago ou Neon/Supabase) — documentado |

### Média

| # | Área | Achado | Status |
|---|---|---|---|
| M1 | Desempenho/LGPD | Google Fonts: 2 origens externas bloqueando a renderização e o IP de cada visitante enviado ao Google. | ✅ fontes servidas pelo site (Fontsource) |
| M2 | Desempenho | Fotos de 960–1280 px para todos os aparelhos (≈690 KB de fotos na home no celular). | ✅ WebP responsivo (`srcset`): ≈90 KB no celular |
| M3 | Desempenho/LGPD | Mapa do Google embutido carregava sozinho. | ✅ carrega só ao clicar em "Mostrar mapa" |
| M4 | CSP | *Critical CSS* gerava `onload` inline (bloqueado por CSP estrita: CSS não aplicaria). | ✅ desativado no build |
| M5 | Cache | Cache longo só em `/assets/*` (o build gera na raiz); Vercel marcava fotos sem hash como `immutable`. | ✅ regras por tipo de arquivo |
| M6 | Acessibilidade | `aria-labelledby` para ids inexistentes; páginas sem `<h1>`; botão do menu sem estado; foco não ia ao conteúdo ao trocar de página; painel sem navegação/sair no celular; textos com contraste baixo. | ✅ corrigidos |
| M7 | SEO | Sem `og:image`, favicon inexistente (404), sem dados estruturados, painel sem `noindex`. | ✅ `og-image.jpg`, ícones, JSON-LD `Dentist`, `noindex` |
| M8 | LGPD | Sem política de privacidade, sem retenção de dados, formulário sem orientação sobre dados de saúde. | ✅ `/privacidade`, retenção de 13 meses, aviso no formulário · 📝 revisar texto |
| M9 | Testes | Fábrica de testes criava um banco novo a cada requisição (dados semeados invisíveis). | ✅ corrigido |
| M10 | Front | Datas do painel em UTC (após as 21 h já mostrava o dia seguinte); `angular.json` com JSON inválido. | ✅ datas locais; JSON corrigido |

### Baixa / propostas

| # | Achado | Status |
|---|---|---|
| B1 | SPA sem *prerender*: robôs sem JavaScript e prévias de links viam só os metadados da home. | ✅ SSG das 6 páginas públicas (`@angular/ssr`, `outputMode: static`); painel segue no navegador |
| B2 | Avisos moderados em ferramentas de desenvolvimento (servidor de dev/`glob` da CLI). | ⏳ resolvem com Angular 22 (não afetam produção) |
| B3 | GitHub Actions referenciadas por *tag* (uma tag pode ser movida para código malicioso com acesso aos segredos de deploy). | ✅ fixadas por SHA + Dependabot (Actions, npm, NuGet) |
| B4 | CI usava Node 20 (fim de vida em 30/04/2026). | ✅ Node 24 |
| B5 | Página 404 fora do layout (sem menu e rodapé). | ✅ 404 dentro do layout público + teste de rotas |
| B6 | Biografia, formação, horários e confirmação dos serviços. | 📝 dados reais da profissional |
| B7 | Turnstile (Cloudflare) no login. | Proposta opcional (exige chaves e mudança de código) |

## 2. Melhorias implementadas

**Backend (`backend/`)**
- Autenticação com o cookie do Identity (`HttpOnly`, `Secure`, `SameSite=Strict`, `__Host-`),
  revalidação da sessão (hoje a cada 1 min, ver §8), papel `Admin` obrigatório, troca de senha, mensagens de
  senha em português, tempo de resposta igual para e-mail inexistente.
- Proteções: limite por IP (login e eventos), checagem de `Origin`, CORS fechado, limites de
  corpo, cabeçalhos de segurança e `no-store`, cabeçalhos encaminhados do proxy, origem
  autenticada do Cloudflare, erros sem detalhes internos.
- Dados: migração inicial, chaves de sessão no banco, conversão da URL do Postgres, falha cedo na
  inicialização, retenção automática de eventos.
- Analytics: evento minimizado (sem user-agent/IP/URL completa; hora cheia), normalização e
  rejeição de entradas suspeitas, descarte de robôs, GPC, agregações no banco
  (`GET /api/admin/analytics/overview`), integração opcional com Cloudflare Web Analytics.
- Arquivos principais: `Program.cs`, `Controllers/*`, `Middleware/*`, `Configuration/ApiOptions.cs`,
  `Security/ClientRequestInfo.cs`, `Application/{Analytics,Services,Validation,DTOs}/*`,
  `Infrastructure/{Analytics,Identity,Persistence,Repositories}/*`, `Persistence/Migrations/*`,
  `Dockerfile`, `.dockerignore`, `appsettings*.json`, testes em `BrunaMolina.Tests/` (14 → 110).

**Frontend (`frontend/`)**
- Angular 18 → 21 LTS (`lucide-angular` 1.0, `ng2-charts` 10, ESLint 9, TypeScript 5.9).
- Painel: nova aba **Acessos** (visualizações e visitas por dia, páginas mais acessadas, origem
  agregada, sites de origem, tipo de aparelho, Cloudflare opcional, definições), Resumo,
  Localizações e WhatsApp reescritos com estados claros, aba **Conta**, navegação no celular,
  guard por papel, `returnUrl` seguro, Chart.js só no painel e só com os gráficos usados.
- Site: páginas públicas **pré-renderizadas no build (SSG)** e hidratadas no navegador — HTML com
  título, descrição, canonical e conteúdo por página, sem script inline (compatível com a CSP);
  medição de visitas sem cookies (`PageViewTracker`, desligada no prerender), imagens WebP responsivas, fontes
  locais, mapa sob demanda, `/privacidade`, bloco "Registro e formação" com verificação no CRO-SP,
  `<h1>` por página, foco ao trocar de página, `noindex` no painel, ícones e prévia de links.
- Arquivos principais: `app.config.ts`, `app.routes.ts`, `core/**`, `features/admin/**`,
  `features/privacy/*`, `features/home/sections/**`, `layout/**`, `shared/components/**`,
  `index.html`, `angular.json`, `tailwind.config.js`, `package.json`, `vercel.json`,
  `public/{images/*.webp,og-image.jpg,favicon.svg,favicon-32.png,apple-touch-icon.png,robots.txt,sitemap.xml}`;
  `main.server.ts`, `app.config.server.ts`, `app.routes.server.ts`; testes 5 → 27.

**Infra e documentação:** `render.yaml` (fallback para `index.csr.html`), `.github/workflows/deploy.yml`
(Actions por SHA), `.github/dependabot.yml`, `.env.example`,
`docs/{AUDITORIA,CLOUDFLARE,ANALYTICS,HOSTING}.md`, `README.md`.

## 3. Referências públicas (apresentação de dentistas)

Usadas como inspiração de **estrutura** — nenhum texto, foto ou identidade visual foi copiado e
nenhuma pessoa real de terceiros aparece no site.

| Fonte | O que orientou |
|---|---|
| [Resolução CFO-196/2019](https://website.cfo.org.br/wp-content/uploads/2019/01/Resolu%c3%a7%c3%a3o-CFO-196-2019.pdf) (texto oficial) | Imagens de pacientes só com TCLE; proibição de imagens do transcurso de procedimentos (art. 3º); nome + nº de inscrição em toda publicação de imagem (art. 4º); vedado sensacionalismo, autopromoção e promessa de resultado (art. 2º §1º) |
| [CRO-SP — Consulta de Inscritos](https://cro-sp.implanta.net.br/servicosOnline/Publico/ConsultaInscritos/) | Link "Confira o registro" no bloco de credenciais (busca por nº de inscrição ou nome) |
| [ADA MouthHealthy — How to choose a dentist](https://www.mouthhealthy.org/dental-care/how-to-choose-a-dentist) | O que pacientes procuram: localização e horários, atendimento de urgência, convênios/pagamento, prevenção, acolhimento de quem tem medo |
| [ADA Find-a-Dentist](https://www.ada.org/join-the-ada/member-benefits/find-a-dentist) e [ADA News (2025)](https://adanews.ada.org/ada-news/2025/april/ada-launches-redesigned-find-a-dentist-tool/) | Campos de perfil: foto, contato, endereço, especialidade, idiomas, convênios |
| [Mayo Clinic — Dental Specialties (diretório)](https://www.mayoclinic.org/departments-centers/dental-specialties/doctors) | Estrutura de perfil profissional: áreas de foco, formação, certificações, associações (a página individual recusou acesso automatizado; usada pelo diretório e resumos de busca) |
| [ANPD — Guia de cookies](https://www.gov.br/anpd/pt-br/centrais-de-conteudo/materiais-educativos-e-publicacoes/processo-guia-orientativo-cookies-e-protecao-de-dados-pessoais.pdf) | Legítimo interesse para medição de audiência; transparência (política de privacidade) |

Aplicado no site: credenciais em blocos curtos (registro confirmado + verificação oficial;
formação/especialidade só quando confirmadas — exemplos fictícios aparecem **apenas em
desenvolvimento**, com o selo "Exemplo — demonstração"); especialidade só se registrada no CFO;
serviços sem promessa de resultado; sem depoimentos ou "antes e depois".

**Para completar com a profissional:** formação (instituição/ano), especialidades registradas no
CFO (com número), áreas de atuação, horários, convênios aceitos (ou "particular"), política de
urgências, acessibilidade/estacionamento, idiomas, e TCLE assinado para qualquer imagem de paciente.

## 4. Cloudflare

Configuração recomendada e diferenças em relação ao projeto de referência: [CLOUDFLARE.md](CLOUDFLARE.md).
Em resumo: DNS + proxy, SSL *Full (strict)*, HSTS, DNSSEC, origem autenticada por cabeçalho
secreto (já suportada pela API), 1 regra de *rate limiting* no login, regras simples de WAF,
*bypass* de cache na API, Rocket Loader e ofuscação de e-mail desligados, SPF/DMARC "não envia
e-mail" e, opcionalmente, Web Analytics.

## 5. Validações realizadas

| Verificação | Resultado |
|---|---|
| Backend: `dotnet build -c Release` (avisos = erro) | ✅ sem avisos |
| Backend: `dotnet test` | ✅ **110/110** (auth, papéis, origem, limites, cabeçalhos, eventos, agregação por dia local, períodos, Cloudflare "não configurado" e mapeamento, URL do Postgres, tradução SQL do Npgsql via `ToQueryString`) |
| Backend: `dotnet list package --vulnerable --include-transitive` | ✅ nenhum pacote vulnerável |
| Frontend: `ng build` (produção, SSG) | ✅ 6 páginas pré-renderizadas, 0 scripts/handlers inline; 109 KB transferidos no carregamento inicial; Chart.js isolado no painel |
| Frontend: testes (Karma/ChromeHeadless) | ✅ **27/27** |
| Frontend: ESLint / Prettier | ✅ 0 problemas |
| Frontend: `npm audit --omit=dev` | ✅ 0 vulnerabilidades (antes: 10, sendo 4 *high*) |
| Ponta a ponta local: build de produção servido com a **CSP real do `render.yaml`**, Chrome headless, API simulada | ✅ 11 rotas, servidas como a Render serviria (HTML pré-renderizado ou `index.csr.html`): 0 erros de console (inclusive de hidratação), 0 violações de CSP, 0 requisições externas não pedidas, 1 `<h1>` por página, sem rolagem horizontal em 390 px, eventos de visita corretos, painel Acessos conferido visualmente (desktop e celular) |
| `render.yaml`, workflow e `dependabot.yml` | ✅ YAML válido (parser); SQL das agregações conferido (`date_trunc(..., 'UTC')`, parâmetros vinculados, filtro por índice) |

**Não validado nesta sessão:** migração aplicada em PostgreSQL real e build da imagem Docker
(sem PostgreSQL/Docker na máquina); consulta GraphQL contra uma conta Cloudflare real (sem
credenciais — por definição); publicação na Render e regras no Cloudflare.

## 6. Configuração externa necessária

1. **Domínio próprio + Cloudflare** (DNS, SSL, segredo de origem, regras) — [CLOUDFLARE.md](CLOUDFLARE.md).
2. **Render**: criar pelo Blueprint, preencher segredos, decidir o plano do Postgres — [HOSTING.md](HOSTING.md).
3. **GitHub**: secrets dos *deploy hooks* e variáveis `FRONTEND_URL`/`BACKEND_URL`.
4. **Primeiro acesso**: `AdminSeed` → login → trocar senha em *Painel → Conta* → desligar o seed.
5. **Opcional**: token somente leitura do Cloudflare Web Analytics — [ANALYTICS.md](ANALYTICS.md#6-cloudflare-web-analytics-opcional).
6. **Conteúdo** da profissional (§3) e revisão da Política de Privacidade.

## 7. O que não foi possível fazer e por quê

- **Migração para .NET 10 LTS (C7)** — *feita em 09/12/2026, ver §8.* Na época, a instalação do SDK .NET 10 nesta máquina foi bloqueada pela
  política de permissões da sessão, e não é seguro entregar uma troca de framework sem compilar e
  testar. Passos (≈1 h com o SDK instalado): `Directory.Build.props` → `net10.0`; `global.json` →
  SDK `10.0.x`; pacotes `Microsoft.*`/EF Core/Npgsql → `10.0.x`; Swashbuckle → versão com suporte a
  .NET 10 (ou `Microsoft.AspNetCore.OpenApi`); `dotnet ef migrations add` para conferir o modelo;
  `DOTNET_VERSION=10.0` no `Dockerfile`; `dotnet-version: '10.0.x'` no workflow; rodar os 110 testes.
- **Validação com PostgreSQL e Docker reais**: ferramentas ausentes na máquina. Recomenda-se rodar
  `docker build ./backend` e subir a API contra um Postgres antes do primeiro deploy.
- **Espaço em disco**: o disco C: chegou a 0 GB livres durante a sessão. Removi o cache de build do
  Angular gerado por mim (660 MB, regenerável); os builds seguintes usaram `CI=1` (sem cache).
  Vale liberar espaço antes de novos builds.

## 8. Revisão de segurança — 09/12/2026

| Medida | Detalhe |
|---|---|
| "Sair" revoga a sessão no servidor | O logout troca o *security stamp*: uma cópia do cookie (computador compartilhado, roubo) para de valer em até 1 min. Efeito colateral: sessões abertas em outros aparelhos também caem. Teste: `SessionRevocationTests`. |
| Revalidação da sessão a cada 1 min | Antes 5 min. Configurável em `Cookie:RevalidationIntervalSeconds`. |
| Login sem pista por tempo de resposta | Após 5 erros, um e-mail existente respondia na hora e um inexistente gastava o tempo de um hash, o que permitia descobrir contas. Agora os dois caminhos gastam o mesmo tempo. |
| Aviso de `AdminSeed` esquecido | A API registra um aviso a cada inicialização se `AdminSeed:Enabled` continuar ligado com o administrador já criado. |
| Trusted Types na CSP | `require-trusted-types-for 'script'; trusted-types angular angular#unsafe-bypass` no `render.yaml` e no `vercel.json`: injeção crua de HTML/script no DOM é bloqueada pelo navegador. Conferido com o build de produção servido com a CSP real (todas as páginas, navegação interna e mapa: 0 violações; controle positivo bloqueado). |
| Dependências | Produção: 0 vulnerabilidades (npm e NuGet). Ferramentas de desenvolvimento: `npm audit fix` (sem `--force`) de 30 para 26 avisos; os restantes (servidor do Karma, `tar` da CLI) exigem versão maior e não vão para produção. |
| Servidor de desenvolvimento só local | `npm start` não usa mais `--host 0.0.0.0` (expunha a máquina de desenvolvimento à rede local). |

**Migração para o .NET 10 LTS (C7), também em 09/12/2026:** SDK 10.0.405; `net10.0`; pacotes
Microsoft/EF Core 10.0.16, Npgsql 10.0.4, Swashbuckle 10.3.1 (`Microsoft.OpenApi` 2.x);
`KnownIPNetworks` no lugar do obsoleto `KnownNetworks`; fábrica de testes ajustada ao EF Core 9+
(remove `IDbContextOptionsConfiguration<T>`); `Dockerfile` e workflow em 10.0. Verificado: build
Release sem avisos, 134/134 testes, `has-pending-model-changes` = nenhuma (o EF 9+ recusaria migrar
com o modelo divergente), script SQL das migrações gerado com o Npgsql 10, e a API publicada sobe
até a conexão com o banco. **Não verificado:** imagem Docker e PostgreSQL reais (ausentes na máquina).

**Propostas:** verificação em duas etapas (TOTP) para o
painel, Turnstile no login (B7) e cifrar as chaves do Data Protection guardadas no banco.
