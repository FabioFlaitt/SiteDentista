import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { Router } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { siteConfig } from '../../../../core/config/site.config';
import { SectionTitleComponent } from '../../../../shared/components/section-title/section-title.component';
import { ResponsiveImageComponent } from '../../../../shared/components/responsive-image/responsive-image.component';
import { WhatsAppService } from '../../../../core/services/whatsapp.service';
import { environment } from '../../../../../environments/environment';

@Component({
  selector: 'app-about-section',
  imports: [LucideAngularModule, SectionTitleComponent, ResponsiveImageComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section id="sobre" class="section bg-surface-muted" aria-labelledby="about-title">
      <div class="container-page grid md:grid-cols-5 gap-10 items-start">
        <figure
          class="md:col-span-2 aspect-[4/5] rounded-2xl overflow-hidden shadow-card bg-brand-50"
        >
          <app-responsive-image
            name="dra-bruna-sorriso"
            [widths]="[480, 800, 960]"
            sizes="(min-width: 1152px) 440px, (min-width: 768px) 38vw, 92vw"
            alt="Retrato da Dra. Bruna Molina sorrindo, vestindo jaleco preto, no consultório"
            [width]="960"
            [height]="1280"
            imgClass="w-full h-full object-cover"
          />
          <figcaption class="sr-only">
            {{ siteConfig.professional.name }} — {{ siteConfig.professional.title }},
            {{ siteConfig.professional.registration }}.
          </figcaption>
        </figure>

        <div class="md:col-span-3">
          <app-section-title
            eyebrow="Sobre"
            title="Conheça a Dra. Bruna Molina"
            titleId="about-title"
            [level]="headingLevel"
            [subtitle]="
              siteConfig.professional.title + ' — ' + siteConfig.professional.registration
            "
          />

          <!-- TODO: validar biografia definitiva com a profissional. -->
          <p class="text-brand-700 leading-relaxed">
            {{ siteConfig.professional.bioPlaceholder }}
          </p>
          <p class="mt-4 text-sm text-brand-600">
            Este espaço receberá o texto biográfico definitivo e as formações da profissional após
            confirmação.
          </p>

          <section
            class="mt-8 rounded-2xl border border-brand-100 bg-white p-6"
            aria-labelledby="credentials-title"
          >
            <h3 id="credentials-title" class="font-display text-lg">Registro e formação</h3>
            <dl class="mt-4 grid gap-4 sm:grid-cols-2">
              @for (item of credentials; track item.label + item.value) {
                <div>
                  <dt class="text-xs uppercase tracking-wide text-brand-600">
                    {{ item.label }}
                    @if (item.demo) {
                      <span
                        class="ml-1 rounded-full bg-accent-50 px-2 py-0.5 text-[10px] font-semibold text-accent-800 normal-case tracking-normal"
                      >
                        Exemplo — demonstração
                      </span>
                    }
                  </dt>
                  <dd class="mt-1 text-sm text-brand-900" [class.italic]="item.demo">
                    {{ item.value }}
                  </dd>
                </div>
              }
            </dl>
            <p class="mt-5 text-sm">
              <a
                [href]="siteConfig.credentials.verificationUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="inline-flex items-center gap-1"
              >
                <lucide-angular name="badge-check" [size]="16" aria-hidden="true" />
                Confira o registro na consulta pública do CRO-SP
                <span class="sr-only">(abre em nova aba)</span>
              </a>
            </p>
            <p class="mt-2 text-xs text-brand-600">
              Especialidades só são anunciadas quando registradas no Conselho Federal de
              Odontologia.
            </p>
          </section>

          <div class="mt-8">
            <a
              [href]="whatsappUrl"
              target="_blank"
              rel="noopener noreferrer"
              class="btn-primary"
              (click)="onWhatsAppClick($event)"
            >
              <lucide-angular name="message-circle" [size]="18" aria-hidden="true" />
              Falar com a Dra. Bruna
              <span class="sr-only">(abre em nova aba)</span>
            </a>
          </div>
        </div>
      </div>
    </section>
  `,
})
export class AboutSectionComponent {
  /** 1 quando a seção abre uma página própria (vira o <h1> da página). */
  @Input() headingLevel: 1 | 2 = 2;
  protected readonly siteConfig = siteConfig;
  private readonly whatsapp = inject(WhatsAppService);
  private readonly router = inject(Router);
  whatsappUrl = this.whatsapp.buildUrl();

  /** Em produção só aparecem dados confirmados; exemplos fictícios só em desenvolvimento. */
  readonly credentials = siteConfig.credentials.items.filter(
    (item) =>
      item.confirmed ||
      (item.demo === true && environment.showDemoContent && !environment.production),
  );

  onWhatsAppClick(event: MouseEvent): void {
    this.whatsappUrl = this.whatsapp.track(this.router.url);
    (event.currentTarget as HTMLAnchorElement).href = this.whatsappUrl;
  }
}
