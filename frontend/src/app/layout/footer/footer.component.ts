import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { siteConfig } from '../../core/config/site.config';
import { WhatsAppService } from '../../core/services/whatsapp.service';

@Component({
  selector: 'app-footer',
  imports: [RouterLink, LucideAngularModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <footer class="bg-brand-900 text-brand-100 mt-24" role="contentinfo">
      <div class="container-page py-14 grid gap-10 md:grid-cols-3">
        <section aria-labelledby="footer-name">
          <h2 id="footer-name" class="font-display text-xl text-white">
            {{ siteConfig.professional.shortName }}
          </h2>
          <p class="text-sm text-brand-200 mt-1">{{ siteConfig.professional.title }}</p>
          <p class="text-sm text-brand-200">{{ siteConfig.professional.registration }}</p>
          <address class="not-italic text-sm text-brand-200 mt-4 leading-relaxed">
            {{ siteConfig.address.street }}<br />
            {{ siteConfig.address.neighborhood }}<br />
            {{ siteConfig.address.city }} - {{ siteConfig.address.state }},
            {{ siteConfig.address.postalCode }}
          </address>
        </section>

        <nav aria-labelledby="footer-nav">
          <h2 id="footer-nav" class="font-display text-base text-white">Navegação</h2>
          <ul class="mt-4 space-y-2 text-sm">
            <li><a routerLink="/" class="text-brand-200 hover:text-white">Início</a></li>
            <li><a routerLink="/sobre" class="text-brand-200 hover:text-white">Sobre</a></li>
            <li><a routerLink="/servicos" class="text-brand-200 hover:text-white">Serviços</a></li>
            <li>
              <a routerLink="/localizacao" class="text-brand-200 hover:text-white">Localização</a>
            </li>
            <li><a routerLink="/contato" class="text-brand-200 hover:text-white">Contato</a></li>
            <li>
              <a routerLink="/privacidade" class="text-brand-200 hover:text-white">
                Política de Privacidade
              </a>
            </li>
          </ul>
        </nav>

        <section aria-labelledby="footer-contact">
          <h2 id="footer-contact" class="font-display text-base text-white">Contato</h2>
          <ul class="mt-4 space-y-3 text-sm">
            <li class="flex items-center gap-2">
              <lucide-angular name="message-circle" [size]="16" aria-hidden="true" />
              <a
                [href]="whatsappUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="text-brand-100 hover:text-white"
                (click)="onWhatsAppClick($event)"
              >
                {{ siteConfig.contact.whatsappDisplay }}
                <span class="sr-only">(WhatsApp, abre em nova aba)</span>
              </a>
            </li>
            <li class="flex items-center gap-2">
              <lucide-angular name="instagram" [size]="16" aria-hidden="true" />
              <a
                [href]="siteConfig.contact.instagramUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="text-brand-100 hover:text-white"
              >
                {{ siteConfig.contact.instagramHandle }}
                <span class="sr-only">(Instagram, abre em nova aba)</span>
              </a>
            </li>
            <li class="flex items-center gap-2">
              <lucide-angular name="link" [size]="16" aria-hidden="true" />
              <a
                [href]="siteConfig.contact.linktreeUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="text-brand-100 hover:text-white"
              >
                Linktree
                <span class="sr-only">(abre em nova aba)</span>
              </a>
            </li>
          </ul>
        </section>
      </div>

      <div class="border-t border-brand-800">
        <div
          class="container-page pt-5 pb-24 md:pb-5 flex flex-col md:flex-row md:items-center
                 md:justify-between gap-2 text-xs text-brand-200"
        >
          <p>
            &copy; {{ currentYear }} {{ siteConfig.professional.name }} ·
            {{ siteConfig.professional.registration }}. Todos os direitos reservados.
          </p>
          <p>Odontologia regulamentada pelo Conselho Federal de Odontologia.</p>
        </div>
      </div>
    </footer>
  `,
})
export class FooterComponent {
  protected readonly siteConfig = siteConfig;
  private readonly whatsapp = inject(WhatsAppService);
  private readonly router = inject(Router);
  readonly currentYear = new Date().getFullYear();
  // Mesma mensagem pré-preenchida e mesma contagem de cliques dos outros botões.
  whatsappUrl = this.whatsapp.buildUrl();

  onWhatsAppClick(event: MouseEvent): void {
    this.whatsappUrl = this.whatsapp.track(this.router.url);
    (event.currentTarget as HTMLAnchorElement).href = this.whatsappUrl;
  }
}
