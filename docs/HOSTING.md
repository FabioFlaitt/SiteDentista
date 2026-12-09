# Hospedagem na Render + Cloudflare + auto-deploy via GitHub Actions

Receita oficial de publicação, com testes obrigatórios antes de cada deploy.

- **Site (Angular)** → Render *Static Site* (CDN global). O build gera HTML pronto para as páginas
  públicas (`/sobre/index.html`…) e o shell `index.csr.html`, usado pela regra de *rewrite* para o
  painel e rotas desconhecidas.
- **API (ASP.NET Core 8)** → Render *Web Service* em **Docker** (`backend/Dockerfile`). A Render não
  tem runtime .NET nativo.
- **PostgreSQL 16** → Render PostgreSQL. ⚠️ O plano gratuito **expira 30 dias após a criação e não
  tem backup**: para uso real, contrate um plano pago ou use um Postgres externo (Neon, Supabase).
- **DNS, TLS, WAF e cache** → Cloudflare ([CLOUDFLARE.md](CLOUDFLARE.md)).
- **CI/CD** → GitHub Actions roda lint, testes e auditoria de dependências; se tudo passar, chama os
  *Deploy Hooks* da Render.

Arquivos: [`render.yaml`](../render.yaml), [`.github/workflows/deploy.yml`](../.github/workflows/deploy.yml),
[`backend/Dockerfile`](../backend/Dockerfile).

---

## Passo 1 — Blueprint na Render

1. <https://dashboard.render.com> → **New + → Blueprint** → conecte o repositório.
2. A Render lê o `render.yaml` e cria `brunamolina-frontend`, `brunamolina-api` e `brunamolina-pg`.
   Ela vai pedir os valores marcados como `sync: false` (segredos) — pode deixar os do Cloudflare em
   branco por enquanto.

## Passo 2 — Domínio próprio (obrigatório para o painel)

O login usa cookie `HttpOnly`, `Secure`, `SameSite=Strict` e prefixo `__Host-`. Ele só volta nas
chamadas se o site e a API estiverem **no mesmo domínio registrável**:

- site: `https://www.drabrunamolina.com.br`
- API: `https://api.drabrunamolina.com.br` (já configurado em `frontend/src/environments/environment.prod.ts`)

Com os endereços `*.onrender.com` o site público funciona, mas o login do painel não. Siga
[CLOUDFLARE.md](CLOUDFLARE.md) para DNS, certificados e o segredo de origem.

## Passo 3 — Desligar o Auto-Deploy e copiar os Deploy Hooks

Em cada serviço: *Settings → Auto-Deploy → No* e copie a URL de *Deploy Hook*. Essas URLs são
segredos (quem tiver a URL dispara um deploy).

## Passo 4 — Primeiro deploy e administrador

1. Em `brunamolina-api → Environment`: `AdminSeed__Enabled=true`, `AdminSeed__Email` e
   `AdminSeed__Password` (senha forte, 12+ caracteres com maiúscula, minúscula, número e símbolo).
2. **Manual Deploy → Deploy latest commit**. Na inicialização a API aplica as migrações do banco
   (se falharem, o deploy falha — de propósito), cria o papel `Admin` e o usuário administrador.
3. Volte em *Environment*: `AdminSeed__Enabled=false` e **apague** `AdminSeed__Password`.
4. Entre em `https://www.drabrunamolina.com.br/admin/login` e troque a senha em **Painel → Conta**.

## Passo 5 — Segredos e variáveis no GitHub

*Settings → Secrets and variables → Actions*:

| Tipo | Nome | Valor |
|---|---|---|
| Secret | `RENDER_FRONTEND_DEPLOY_HOOK` | Deploy Hook do site |
| Secret | `RENDER_BACKEND_DEPLOY_HOOK` | Deploy Hook da API |
| Variable | `FRONTEND_URL` | `https://www.drabrunamolina.com.br` |
| Variable | `BACKEND_URL` | `https://api.drabrunamolina.com.br` (usado no health check pós-deploy) |

Recomendado: proteger a branch `main` (PR + CI verde obrigatórios) e exigir 2FA na conta do GitHub.

## Passo 6 — Testar o pipeline

```bash
git commit --allow-empty -m "chore: trigger deploy"
git push
```

O workflow **Build & Deploy** roda frontend (Prettier, ESLint, `npm audit` de produção, testes e
build) e backend (build, 110 testes e verificação de pacotes NuGet vulneráveis). Só os lados com
mudança no push são publicados; o deploy da API espera `/api/health` responder 200.

## Variáveis de ambiente da API

| Chave | Obrigatória | Observação |
|---|---|---|
| `ConnectionStrings__Default` | sim | vem do banco da Render (URL `postgresql://` é convertida pela API) |
| `Cors__AllowedOrigins__0..n` | sim | origens do site, com `https://` |
| `ASPNETCORE_ENVIRONMENT` | sim | `Production` |
| `ReverseProxy__CloudflareOriginSecret` | sim, se a API estiver Proxied no Cloudflare | ver CLOUDFLARE.md §2.3 |
| `Cloudflare__WebAnalytics__ApiToken/AccountId/SiteTag` | não | integração opcional (ANALYTICS.md §6) |
| `Analytics__RetentionDays` | não | padrão 395 dias |
| `AdminSeed__*` | só no 1º deploy | depois desligar e apagar a senha |

## Observações do plano gratuito

- A API dorme após 15 min sem tráfego e leva ~1 min para acordar; o site estático não é afetado.
  O painel mostra uma mensagem clara enquanto a API acorda.
- Arquivos locais da API somem a cada reinício: por isso as chaves que protegem o cookie de sessão
  ficam no banco (tabela `DataProtectionKeys`).
- Limite de 750 horas/mês de instância gratuita por workspace.

## Alternativa: site na Vercel

O `frontend/vercel.json` tem os mesmos cabeçalhos de segurança e cache. Remova o serviço
`brunamolina-frontend` do `render.yaml` e importe `frontend/` na Vercel. A API continua na Render.
