# Cloudflare — configuração recomendada

Guia para colocar o domínio `drabrunamolina.com.br` atrás do Cloudflare (plano Free) com o
site e a API hospedados na Render. Nenhum valor secreto aparece aqui: tokens, segredos e IDs
ficam só no painel do Cloudflare, nas variáveis de ambiente da Render ou em *GitHub Secrets*.

> Ordem importa: **domínio próprio primeiro**. O login do painel usa cookie `SameSite=Strict`
> e só funciona com site e API no mesmo domínio (`www.` e `api.drabrunamolina.com.br`).
> Os endereços `*.onrender.com` são tratados pelo navegador como outro site.

## 1. Arquitetura alvo

| Nome | Tipo | Aponta para | Proxy |
|---|---|---|---|
| `www.drabrunamolina.com.br` | CNAME | `brunamolina-frontend.onrender.com` | Proxied (laranja), depois do certificado |
| `api.drabrunamolina.com.br` | CNAME | `brunamolina-api.onrender.com` | Proxied (laranja), depois do certificado |
| `drabrunamolina.com.br` (raiz) | CNAME (achatado) ou regra de redirecionamento | `www` | Proxied |

## 2. Passo a passo

### 2.1 DNS e domínio
1. Cloudflare → **Add a site** → plano **Free** → troque os servidores DNS no Registro.br.
2. **DNSSEC**: ative em *DNS → Settings* e cadastre o registro DS no Registro.br.
3. Na Render, adicione os domínios personalizados (`www` no site, `api` na API).
4. Crie os CNAMEs da tabela acima **como "DNS only" (cinza)** e remova registros `AAAA` do
   domínio — a Render pede isso para validar o domínio e emitir o certificado
   ([Render: Configuring Cloudflare DNS](https://render.com/docs/configure-cloudflare-dns)).
5. Com o certificado emitido na Render, mude os registros para **Proxied**.
6. Raiz → `www`: *Rules → Redirect Rules* (301, preservando caminho e query).

### 2.2 SSL/TLS
- **Encryption mode: Full (strict)**. A Render documenta "Full"; como ela emite certificado
  público válido para os domínios personalizados, o modo *strict* (que valida o certificado da
  origem) é o recomendado. Se aparecer erro 526 logo após a criação, use "Full" até a Render
  concluir a emissão e volte para *strict*.
- **Always Use HTTPS**: ligado. **Automatic HTTPS Rewrites**: ligado.
- **Minimum TLS Version**: 1.2. **TLS 1.3**: ligado.
- **HSTS** (*Edge Certificates*): ative depois de confirmar que tudo abre em HTTPS. Comece com
  `max-age` de 6 meses, sem *includeSubDomains*; inclua subdomínios e considere *preload* só
  quando todos os subdomínios estiverem em HTTPS. (O site já envia `Strict-Transport-Security`
  de 1 ano pelo `render.yaml`; a API envia via `UseHsts`.)

### 2.3 Origem autenticada (obrigatório com a API em modo Proxied)
Sem isso, qualquer pessoa pode chamar `brunamolina-api.onrender.com` diretamente e contornar o
WAF e os limites do Cloudflare. Além disso, a API passa a ver o IP do Cloudflare em vez do IP do
visitante: os limites "por IP" (5 logins e 60 eventos por minuto) ficam compartilhados por
todos que chegam pelo mesmo ponto do Cloudflare, e a localização dos visitantes não é
registrada. Enquanto o segredo faltar, a API registra um aviso no log ao receber a primeira
requisição via Cloudflare.

1. Gere um segredo aleatório longo (ex.: 48 caracteres de um gerenciador de senhas).
2. *Rules → Transform Rules → Modify Request Header*: para `http.host eq "api.drabrunamolina.com.br"`,
   **Set static** `X-Origin-Verify` = segredo.
3. Na Render (serviço da API): `ReverseProxy__CloudflareOriginSecret` = mesmo segredo.

Efeito na API: requisições sem o cabeçalho correto recebem 403 (exceto `/api/health`, usado
pela checagem de saúde da Render), e só então os cabeçalhos `CF-Connecting-IP`, `CF-IPCountry`,
`CF-Region` e `CF-IPCity` passam a ser confiáveis (para limite por IP e localização agregada).
Para trocar o segredo: altere primeiro na Render e logo em seguida no Cloudflare.

Opcional depois que tudo funcionar: desativar o subdomínio `*.onrender.com` dos serviços
(`renderSubdomainPolicy: disabled` no Blueprint).

### 2.4 Cabeçalhos gerenciados
*Rules → Transform Rules → Managed Transforms*:
- **Add visitor location headers**: ligue só se quiser a aba *Localizações* (cidade/estado
  aproximados, sempre exibidos de forma agregada). Sem isso, a aba informa que não há dados.
- **Remove "X-Powered-By" headers**: ligado.

### 2.5 Segurança (WAF, bots, limites)
- **Managed Rules**: o *Cloudflare Free Managed Ruleset* vem ativo no plano Free; mantenha.
- **Rate limiting rule** (o Free permite 1 regra): `http.host eq "api.drabrunamolina.com.br" and
  http.request.uri.path eq "/api/auth/login" and http.request.method eq "POST"`, por IP,
  poucas requisições por janela curta → *Block*. Complementa os limites da própria API
  (5 tentativas/min por IP e, após 5 senhas erradas, bloqueio de 15 min daquela conta só para
  aquele IP — quem ataca não consegue trancar a administradora).
- **Custom rules** (Free permite algumas), sugestões:
  1. API: bloquear métodos diferentes de `GET`, `POST`, `OPTIONS`.
  2. API: bloquear caminhos que não começam com `/api/`.
  3. Site: bloquear varreduras comuns (`/wp-login.php`, `/wp-admin`, `/.env`, `/.git`).
  4. Opcional: *Managed Challenge* em `/api/auth/login` para países fora do Brasil, se o
     painel só for usado daqui.
- **Bot Fight Mode**: teste com cuidado. Ele pode desafiar chamadas `fetch` legítimas da SPA
  para a API e, no plano Free, não pode ser desativado por regra. Se o painel ou a medição de
  acessos falharem, desligue.
- **Security Level / Under Attack Mode**: só durante um ataque.
- Conta Cloudflare: **2FA obrigatório**; nunca use a *Global API Key*.

### 2.6 Cache e velocidade
- O site já envia `Cache-Control` corretos: JS/CSS/fontes com hash = 1 ano `immutable`;
  `/images/*` = 7 dias; HTML = `no-cache`. Em *Caching → Configuration*, use **Browser Cache
  TTL: Respect Existing Headers**.
- **Cache Rule**: `http.host eq "api.drabrunamolina.com.br"` → **Bypass cache** (a API também
  responde `Cache-Control: no-store`; as duas camadas juntas garantem que dados do painel nunca
  fiquem em cache).
- Não use "Cache Everything" no `www` sem respeitar os cabeçalhos de origem.
- Ao trocar uma foto em `/images` mantendo o nome, faça *Purge* da URL (ou troque o nome).
- **Rocket Loader: desligado** (quebra o Angular e viola a CSP) e **Email Address Obfuscation:
  desligado** (injeta script inline bloqueado pela CSP). Brotli e HTTP/3 podem ficar ligados.

### 2.7 Web Analytics (opcional)
1. *Analytics & Logs → Web Analytics → Add a site* → `www.drabrunamolina.com.br`. Com o
   domínio em proxy, a instalação automática injeta o beacon; a CSP do site já libera
   `static.cloudflareinsights.com` e `cloudflareinsights.com`.
2. Para ver os números dentro do painel do site, siga [ANALYTICS.md](ANALYTICS.md#cloudflare-web-analytics-opcional)
   (token **somente leitura**: *Account → Account Analytics → Read*).

### 2.8 E-mail e certificados
- Se o domínio **não envia e-mail**: TXT `v=spf1 -all` na raiz e TXT `_dmarc` com
  `v=DMARC1; p=reject;` — evita que golpistas enviem e-mails em nome do consultório.
  Se for usar e-mail no domínio, configure SPF/DKIM/DMARC do provedor escolhido.
- **CAA**: opcional. Se criar, inclua as autoridades usadas pelo Cloudflare e pela Render; um
  CAA restritivo demais impede a emissão de certificados (o guia do Cloudflare para a Render
  cita CAA como causa comum de erro de SSL).

## 3. Comparação com o projeto de referência (`defense_website`)

O projeto de referência foi **apenas lido** (nada foi alterado ou copiado; nenhum token, ID de
conta, ID de banco ou segredo foi reproduzido). Ele roda inteiro em **Cloudflare Workers**; o
SiteDentista roda na **Render**, com o Cloudflare na frente como DNS/proxy/WAF.

| Tema | Referência (`defense_website`) | SiteDentista | Faz sentido aqui? |
|---|---|---|---|
| Hospedagem | Worker + assets estáticos + R2 + D1 + Durable Objects | Render (site estático + API .NET em Docker) + PostgreSQL | Arquitetura diferente; R2/D1/Durable Objects **não** se aplicam |
| Domínio | *Custom Domain* do Worker; o Worker redireciona `*.workers.dev` para o domínio canônico (`CANONICAL_HOST`) | Domínios personalizados na Render | **Sim, a ideia**: endereço canônico único. Aqui via Redirect Rule (raiz → `www`) e origem autenticada na API |
| Cabeçalhos de segurança | `nosniff`, `Referrer-Policy: no-referrer`, CSP restrita com `frame-ancestors 'none'`, `base-uri 'none'`, `form-action 'self'` | CSP completa, HSTS, `X-Frame-Options: DENY`, `nosniff`, `Permissions-Policy`, COOP no site; CSP `default-src 'none'` na API | **Sim** — aplicado |
| Respostas de API | `Cache-Control: no-store` | `no-store` por padrão em toda a API | **Sim** — aplicado |
| CSRF | Token *Bearer* no cabeçalho (cookie não vale na API) e checagem de `Origin` no WebSocket | Cookie `HttpOnly` + `SameSite=Strict` + `__Host-` + checagem de `Origin` + CORS com lista fechada | **Adaptado**: o painel usa cookie, então a defesa é SameSite + Origin |
| IP do cliente | `CF-Connecting-IP` (ou `X-Forwarded-For`), confiável porque o Worker só existe atrás do Cloudflare | `CF-Connecting-IP` **só** com o segredo de origem; sem ele, IP do proxy da Render | **Adaptado**: a origem na Render é pública, então o cabeçalho só vale se verificado |
| Limites de abuso | Contadores por IP/conta no D1 (login, cadastro) | Limitador por IP em memória + bloqueio de conta do Identity + regra opcional do Cloudflare | **Sim, a ideia**; implementação diferente |
| Contagem de visitas | Contador por dia e página no D1, sem IP/navegador | Eventos mínimos (página, domínio de origem, início de visita, tipo de aparelho, hora cheia) agregados no painel + Web Analytics opcional | **Sim, o princípio** de não guardar IP/identificadores |
| Segredos | `wrangler secret bulk` + GitHub Secrets; nada no `wrangler.toml` | Variáveis `sync: false` na Render + GitHub Secrets só para os *deploy hooks* | **Sim** — mesmo princípio |
| Token de API do Cloudflare | Token com permissões de *edição* para publicar Workers/R2/D1 | Só um token **somente leitura** (*Account Analytics: Read*), e só se a integração for ligada | **Menor privilégio** |
| Política de privacidade | Página estática `privacidade.html` | Página `/privacidade` | **Sim** — criada |

Itens que **não foram encontrados** no projeto de referência (e por isso vêm da documentação do
Cloudflare, não de cópia): regras de WAF, regra de rate limiting, Transform Rules, DNSSEC,
HSTS na borda, Web Analytics e configuração de cache.

## 4. Fontes

- Render — [Configuring Cloudflare DNS](https://render.com/docs/configure-cloudflare-dns),
  [Blueprint spec](https://render.com/docs/blueprint-spec),
  [Static site headers](https://render.com/docs/static-site-headers),
  [Free instances](https://render.com/docs/free), [Docker](https://render.com/docs/docker)
- Cloudflare — [Rate limiting rules](https://developers.cloudflare.com/waf/rate-limiting-rules/),
  [Managed Rules](https://developers.cloudflare.com/waf/managed-rules/),
  [Provider guide: Render](https://developers.cloudflare.com/cloudflare-for-platforms/cloudflare-for-saas/saas-customers/provider-guides/render/),
  [GraphQL Analytics: datasets](https://developers.cloudflare.com/analytics/graphql-api/features/data-sets/),
  [GraphQL: API token](https://developers.cloudflare.com/analytics/graphql-api/getting-started/authentication/api-token-auth/),
  [GraphQL: limits](https://developers.cloudflare.com/analytics/graphql-api/limits/)
