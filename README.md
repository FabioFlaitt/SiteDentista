# Site Dra. Bruna Molina — Odontologia

Site institucional + painel administrativo da cirurgiã-dentista **Dra. Bruna Naiara Molina**
(CRO-SP 145594).

> **Status (22/11/2026):** auditoria técnica concluída e correções aplicadas — ver
> [`docs/AUDITORIA.md`](docs/AUDITORIA.md). A API foi migrada para o **.NET 10 LTS** em
> 09/12/2026 (o .NET 8 saiu de suporte em 10/11/2026). Nenhum deploy foi executado a partir deste repositório.

## Visão geral

Monorepositório com:

- `frontend/` — **Angular 21** + Tailwind CSS 3.4. Páginas públicas pré-renderizadas no build (SSG) e
  hidratadas no navegador; o painel roda só no navegador. Publicado como site estático (Render ou Vercel).
- `backend/` — **ASP.NET Core 8** Web API + PostgreSQL 16, publicada na Render via Docker.
- `docs/` — auditoria, hospedagem, Cloudflare, analytics e arquitetura.
- `.github/` — CI (lint, testes, auditoria de dependências) + deploy, com Actions fixadas por SHA e Dependabot.

## Documentação

| Documento | Conteúdo |
|---|---|
| [docs/AUDITORIA.md](docs/AUDITORIA.md) | Achados por prioridade, correções, validações e pendências |
| [docs/HOSTING.md](docs/HOSTING.md) | Publicação na Render (receita oficial) |
| [docs/CLOUDFLARE.md](docs/CLOUDFLARE.md) | DNS, TLS, WAF, cache e comparação com o projeto de referência |
| [docs/ANALYTICS.md](docs/ANALYTICS.md) | Medição de acessos, painel "Acessos" e integração com Cloudflare |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Arquitetura e decisões originais (Etapa 1) |
| [docs/CHECKLIST.md](docs/CHECKLIST.md) | Checklist de validação antes de publicar |

## Dados oficiais da profissional

Fonte única de verdade: [`frontend/src/app/core/config/site.config.ts`](frontend/src/app/core/config/site.config.ts).

| Campo | Valor |
|---|---|
| Nome | Dra. Bruna Naiara Molina |
| Título | Cirurgiã-Dentista |
| Registro | CRO-SP 145594 ([consulta pública do CRO-SP](https://cro-sp.implanta.net.br/servicosOnline/Publico/ConsultaInscritos/)) |
| WhatsApp | (16) 99750-2033 — [wa.me/5516997502033](https://wa.me/5516997502033) |
| Instagram | [@drabrunamolina](https://www.instagram.com/drabrunamolina/) |
| Linktree | [linktr.ee/drabrunamolina](https://linktr.ee/drabrunamolina) |
| Endereço | R. Voluntários da Pátria, 2411 — Jardim Nova America, Araraquara/SP, 14801-320 |

Biografia, formação, horários e serviços confirmados **não foram inventados**: ficam marcados como
"a confirmar". Exemplos de credenciais aparecem só em desenvolvimento, com o selo "Exemplo —
demonstração".

## Pré-requisitos

| Ferramenta | Versão |
|---|---|
| Node.js | 22.12+ ou 24.x (CI usa 24) |
| npm | 10+ |
| .NET SDK | 8.0.4xx (migrar para 10.0 — ver auditoria) |
| PostgreSQL | 16.x |

## Desenvolvimento local

```bash
# frontend
cd frontend
npm ci
npm start                 # http://localhost:4200 (painel com dados de demonstração)

# backend
cd ../backend
dotnet restore
dotnet run --project BrunaMolina.Api   # http://localhost:5080 — Swagger em /swagger
```

A API aplica as migrações do banco ao iniciar (connection string em `appsettings.Development.json`
ou `ConnectionStrings__Default`). Nova migração:

```bash
dotnet ef migrations add <Nome> --project BrunaMolina.Infrastructure --startup-project BrunaMolina.Api --output-dir Persistence/Migrations
```

## Testes e qualidade

```bash
# frontend
cd frontend
npm test -- --watch=false --browsers=ChromeHeadless
npm run lint
npm run format:check
npm audit --omit=dev

# backend
cd ../backend
dotnet test
dotnet list package --vulnerable --include-transitive
```

## Segurança (resumo)

- Painel protegido no servidor: sessão por cookie `HttpOnly` + `Secure` + `SameSite=Strict` +
  prefixo `__Host-`, papel **Admin** obrigatório em `/api/admin/*`, revalidação da sessão a cada
  1 min, "Sair" revoga a sessão no servidor (cópias do cookie deixam de valer), bloqueio por
  conta+IP após 5 senhas erradas e limite de tentativas por IP.
- Senhas com hash do ASP.NET Identity (PBKDF2); troca de senha em *Painel → Conta*.
- CORS e checagem de `Origin` com lista fechada de origens; limites de tamanho de requisição.
- Cabeçalhos de segurança: CSP (com Trusted Types), HSTS, `X-Frame-Options`, `nosniff`, `Permissions-Policy`;
  respostas da API com `Cache-Control: no-store`.
- Nenhum segredo no repositório: tudo por variáveis de ambiente (`sync: false` na Render).

## Analytics (resumo)

Medição própria **sem cookies e sem dados pessoais** (página, domínio de origem, início de visita,
tipo de aparelho, hora cheia), visível só no painel, de forma agregada, na aba **Acessos**.
Integração opcional com o Cloudflare Web Analytics. Detalhes em [docs/ANALYTICS.md](docs/ANALYTICS.md).

## Imagens responsivas

As fotos ficam em `frontend/public/images/<nome>.jpg` (original) com variantes
`<nome>-480.webp`, `<nome>-800.webp` e `<nome>-960.webp` (retratos) ou `-1280.webp` (paisagem),
usadas pelo componente `app-responsive-image`. Ao trocar uma foto, gere as variantes de novo, por
exemplo com [sharp](https://sharp.pixelplumbing.com/) (`resize({ width }).webp({ quality: 74 })`)
ou [Squoosh](https://squoosh.app/), mantendo os nomes. Imagens de pacientes só com TCLE e nunca do
transcurso de procedimentos (Resolução CFO-196/2019).

## Deploy

Receita oficial: [docs/HOSTING.md](docs/HOSTING.md) (Render via Blueprint + GitHub Actions + Cloudflare).

## Licença

Projeto proprietário da Dra. Bruna Naiara Molina. Uso restrito.
