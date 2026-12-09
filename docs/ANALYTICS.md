# Analytics — acessos e visitas do site

Como o site mede acessos, o que é (e o que não é) guardado e como consultar no painel.

## 1. Princípios

1. **Nenhuma métrica inventada.** Sem dados, o painel diz "Ainda não há acessos registrados"; sem
   integração configurada, diz "Integração não configurada". Dados simulados existem só em
   desenvolvimento e sempre com o selo "Dados de demonstração".
2. **Dados mínimos e sem identificação.** Sem cookies, sem IP, sem user-agent, sem identificador de
   visitante, sem URL completa de origem. O horário é guardado só na hora cheia.
3. **Só agregados no painel.** A API do painel devolve totais e rankings; nunca eventos
   individuais.
4. **Respeito ao visitante.** Robôs não são contados; navegadores com *Global Privacy Control*
   ou "Não rastrear" não enviam nada (e a API também ignora o cabeçalho `Sec-GPC: 1`).
5. **Retenção limitada.** Eventos com mais de `Analytics:RetentionDays` (padrão 395 dias ≈ 13
   meses) são apagados automaticamente uma vez por dia.
6. **Clique no WhatsApp ≠ agendamento.** É contado como intenção de contato.

## 2. O que é registrado

| Campo | Exemplo | Origem |
|---|---|---|
| Tipo de evento | `page_view`, `whatsapp_click` | navegador |
| Caminho da página | `/servicos` (sem query string/fragmento, minúsculas, caracteres seguros) | navegador, normalizado na API |
| Início de visita | `true` só na primeira página vinda de fora do site | navegador |
| Domínio de origem | `google.com` (só no início da visita) | navegador → API reduz ao domínio |
| Tipo de aparelho | `mobile`, `tablet`, `desktop` | **API**, a partir do user-agent (que não é gravado) |
| País/estado/cidade | `BR`/`São Paulo`/`Araraquara` | **API**, só via Cloudflare com origem verificada ([CLOUDFLARE.md](CLOUDFLARE.md#23-origem-autenticada-recomendado)) |
| Data e hora | `2026-11-20 14:00 UTC` (hora cheia) | API |

**Não** são registrados: IP, user-agent, cookies, identificadores, nome, telefone, e-mail,
parâmetros de URL, URL completa de origem ou qualquer conteúdo digitado nos formulários.

## 3. Definições usadas no painel

- **Visualização de página**: cada abertura de uma página pública (o painel `/admin` nunca é medido).
- **Visita**: primeira página aberta por quem chegou de fora do site (busca, rede social, link ou
  digitação). Recarregar a página ou vir de outra página do próprio site não conta como visita
  nova. É a mesma ideia do Cloudflare Web Analytics, sem cookies.
- **Origem**: categorias agregadas a partir do domínio — *Acesso direto* (sem origem), *Buscadores*
  (Google, Bing, DuckDuckGo…), *Redes sociais* (Instagram, Facebook, WhatsApp, Linktree…) e
  *Outros sites*.
- **Dias**: agrupados no fuso `Analytics:UtcOffsetHours` (padrão −3, horário de Brasília).

## 4. Fluxo e endpoints

```
Navegador (SPA) ──POST /api/analytics/events──▶ API ──▶ PostgreSQL (analytics_events)
Painel ──GET /api/admin/analytics/*──▶ API (sessão + papel Admin) ──▶ agregações SQL
                                   └─▶ Cloudflare GraphQL (opcional, token só no servidor)
```

| Endpoint | Acesso | Função |
|---|---|---|
| `POST /api/analytics/events` | público; exige `Origin` permitido; limite por IP | grava um evento |
| `GET /api/admin/analytics/overview?from&to` | sessão + papel **Admin** | visualizações, visitas, série diária, páginas, origens, dispositivos |
| `GET /api/admin/analytics/locations?from&to` | Admin | cidades (agregado) |
| `GET /api/admin/analytics/whatsapp-clicks?from&to` | Admin | cliques por dia/página/aparelho |
| `GET /api/admin/analytics/cloudflare?from&to` | Admin | Cloudflare Web Analytics ou `configured: false` |

Períodos: datas `AAAA-MM-DD`, no máximo 366 dias; sem datas, últimos 30 dias. Respostas sempre
com `Cache-Control: no-store`.

## 5. Painel (`/admin`)

| Aba | Conteúdo |
|---|---|
| **Resumo** | totais do período e as 5 páginas mais vistas |
| **Acessos** | totais, gráfico diário (com tabela acessível), páginas mais acessadas, origem das visitas, sites de origem, tipo de aparelho, seção do Cloudflare e definições |
| **Localizações** | cidades aproximadas (só com Cloudflare verificado) |
| **Cliques WhatsApp** | cliques por dia, página e aparelho |
| **Conta** | troca de senha |

Estados exibidos: carregando, erro (com mensagem útil — ex.: API dormindo no plano gratuito),
sem dados, não configurado e dados de demonstração.

## 6. Cloudflare Web Analytics (opcional)

Mostra, ao lado da coleta própria, os números do Cloudflare Web Analytics (útil para comparar;
o Cloudflare mede sem cookies e não depende da API estar acordada).

1. Coloque o site atrás do Cloudflare e ative o Web Analytics para `www.drabrunamolina.com.br`
   ([CLOUDFLARE.md](CLOUDFLARE.md#27-web-analytics-opcional)).
2. Anote o **site tag** do site no Web Analytics e o **Account ID** da conta (painel do Cloudflare).
3. Crie um **API Token** em *My Profile → API Tokens → Create Custom Token* com uma única
   permissão: **Account → Account Analytics → Read**, restrito à conta. Não use a *Global API Key*.
4. Na Render (serviço da API), defina — como segredo, nunca no git:
   - `Cloudflare__WebAnalytics__ApiToken`
   - `Cloudflare__WebAnalytics__AccountId`
   - `Cloudflare__WebAnalytics__SiteTag`
5. Abra *Painel → Acessos*. Sem as três variáveis, a seção mostra "Integração não configurada"
   e lista **apenas os nomes** do que falta.

Detalhes de implementação: a API consulta `https://api.cloudflare.com/client/v4/graphql`
(dataset `rumPageloadEventsAdaptiveGroups`: `count` = carregamentos de página, `sum.visits` =
visitas; dimensões `date`, `requestPath`, `refererHost`, `deviceType`, `countryName`), guarda a
resposta em cache por 5 minutos e devolve só agregados. Datas do Cloudflare são em UTC e os
valores podem ser estimados por amostragem (o painel mostra a taxa quando houver).

> **Validação pendente:** a consulta segue o formato público usado pelo painel do Cloudflare, mas
> não pôde ser testada contra uma conta real nesta revisão (não havia credenciais). Se o
> Cloudflare recusar algum campo, a mensagem de erro dele aparece na própria seção do painel.

## 7. Limitações conhecidas

- Bloqueadores de anúncio podem impedir o envio dos eventos (vale também para o Cloudflare).
- No plano gratuito da Render a API dorme após 15 min sem uso; o primeiro evento depois disso
  pode levar até ~1 minuto e, se a pessoa fechar a página antes, ele se perde.
- "Visita" é inferida sem cookies: abrir o site em duas abas a partir de um link conta duas.
- Localização depende do Cloudflare com origem autenticada e da Managed Transform de localização.

## 8. Testar localmente

```bash
curl -i -X POST http://localhost:5080/api/analytics/events \
  -H "Content-Type: application/json" \
  -H "Origin: http://localhost:4200" \
  -H "User-Agent: Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) Mobile/15E148" \
  -d '{"type":"page_view","path":"/servicos","entry":true,"referrer":"https://www.google.com/"}'
# → 202 Accepted (sem Origin permitido → 403; user-agent de robô → 202 sem gravar)
```

```sql
SELECT "Type", "Path", "ReferrerHost", "IsEntry", "Device", "OccurredAt"
FROM analytics_events ORDER BY "OccurredAt" DESC LIMIT 20;
```
