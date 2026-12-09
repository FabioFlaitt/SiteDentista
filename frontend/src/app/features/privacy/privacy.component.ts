import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { siteConfig } from '../../core/config/site.config';

/*
 * Texto factual: descreve o que o sistema realmente faz (ver docs/ANALYTICS.md).
 * Deve ser revisado pela profissional — e, idealmente, por assessoria jurídica —
 * antes da publicação, e atualizado sempre que a coleta mudar.
 */
@Component({
  selector: 'app-privacy',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="section" aria-labelledby="privacy-title">
      <div class="container-page max-w-3xl">
        <p class="eyebrow">LGPD</p>
        <h1 id="privacy-title" class="mt-3">Política de Privacidade</h1>
        <p class="mt-4 text-sm text-brand-600">Última atualização: {{ updatedAt }}</p>

        <div class="mt-8 space-y-8 text-brand-800 leading-relaxed">
          <section aria-labelledby="p-who">
            <h2 id="p-who" class="text-2xl">Quem é a responsável</h2>
            <p class="mt-3">
              Este site é da {{ siteConfig.professional.name }} ({{
                siteConfig.professional.registration
              }}), {{ siteConfig.address.full }}, que decide como os dados aqui descritos são
              tratados (controladora, nos termos da Lei Geral de Proteção de Dados — Lei nº
              13.709/2018).
            </p>
            <p class="mt-3">
              Para dúvidas ou pedidos sobre seus dados, fale pelo WhatsApp
              <a
                [href]="siteConfig.contact.whatsappUrl"
                target="_blank"
                rel="noopener noreferrer"
                >{{ siteConfig.contact.whatsappDisplay }}</a
              >.
            </p>
          </section>

          <section aria-labelledby="p-visit">
            <h2 id="p-visit" class="text-2xl">O que registramos quando você visita o site</h2>
            <p class="mt-3">
              Usamos uma medição de audiência própria, <strong>sem cookies</strong> e sem
              identificadores. Para cada página aberta registramos apenas:
            </p>
            <ul class="mt-3 list-disc space-y-1 pl-6">
              <li>o endereço da página (sem parâmetros), por exemplo “/servicos”;</li>
              <li>
                no início da visita, somente o domínio de onde você veio (por exemplo “google.com”),
                nunca o endereço completo;
              </li>
              <li>o tipo de aparelho (celular, tablet ou computador);</li>
              <li>a data e a hora cheia do acesso (sem minutos);</li>
              <li>
                quando disponível, a localização aproximada (país, estado e cidade) informada pela
                nossa rede de entrega de conteúdo — nunca o endereço IP;
              </li>
              <li>cliques nos botões do WhatsApp, como contagem de interesse em contato.</li>
            </ul>
            <p class="mt-3">
              Não registramos nome, telefone, e-mail, endereço IP, identificador do navegador nem
              montamos perfil de navegação. Acessos de robôs não são contados. Se o seu navegador
              enviar o sinal <em>Global Privacy Control</em> ou “Não rastrear”, nada é registrado.
            </p>
          </section>

          <section aria-labelledby="p-why">
            <h2 id="p-why" class="text-2xl">Para que usamos e com qual base legal</h2>
            <p class="mt-3">
              Os números são vistos apenas de forma agregada, em uma área administrativa protegida
              por senha, para entender quais páginas são úteis e melhorar o site. A base legal é o
              legítimo interesse (art. 7º, IX, da LGPD), com os dados reduzidos ao mínimo. Os
              registros são apagados automaticamente após cerca de 13 meses.
            </p>
          </section>

          <section aria-labelledby="p-contact">
            <h2 id="p-contact" class="text-2xl">Contato por WhatsApp, Instagram e mapa</h2>
            <ul class="mt-3 list-disc space-y-1 pl-6">
              <li>
                O formulário de mensagem não guarda o que você digita: ele apenas abre o WhatsApp
                (serviço da Meta) com o texto pronto para você enviar. A conversa segue as regras do
                WhatsApp. Pedimos que detalhes de saúde sejam tratados em consulta.
              </li>
              <li>
                Os links para Instagram e Linktree levam a serviços de terceiros, com políticas
                próprias.
              </li>
              <li>
                O mapa do Google só é carregado se você clicar em “Mostrar mapa”; a partir daí, o
                Google recebe os dados técnicos da sua conexão, conforme a política dele.
              </li>
            </ul>
          </section>

          <section aria-labelledby="p-providers">
            <h2 id="p-providers" class="text-2xl">Hospedagem e segurança</h2>
            <p class="mt-3">
              O site e seus dados ficam em provedores de hospedagem e de rede (como a Render e,
              quando configurado, a Cloudflare), que podem manter registros técnicos temporários de
              acesso — inclusive endereço IP — para segurança e prevenção de abusos, de acordo com
              as políticas deles. Usamos conexão criptografada (HTTPS) e acesso restrito ao painel.
            </p>
          </section>

          <section aria-labelledby="p-rights">
            <h2 id="p-rights" class="text-2xl">Seus direitos</h2>
            <p class="mt-3">
              Você pode pedir confirmação e acesso aos seus dados, correção, eliminação, informações
              sobre compartilhamento e revisão de decisões, entre outros direitos do art. 18 da
              LGPD, pelo contato acima. Como a medição de audiência não guarda nada que identifique
              alguém, em geral não é possível associar esses registros a uma pessoa. Você também
              pode reclamar à Autoridade Nacional de Proteção de Dados (ANPD).
            </p>
          </section>

          <section aria-labelledby="p-changes">
            <h2 id="p-changes" class="text-2xl">Mudanças nesta política</h2>
            <p class="mt-3">
              Esta página será atualizada sempre que a forma de tratamento mudar; a data no topo
              indica a versão vigente.
            </p>
          </section>
        </div>

        <a routerLink="/" class="btn-secondary mt-10 inline-flex">Voltar ao início</a>
      </div>
    </article>
  `,
})
export class PrivacyComponent {
  protected readonly siteConfig = siteConfig;
  readonly updatedAt = '22/11/2026';
}
