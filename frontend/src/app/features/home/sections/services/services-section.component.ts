import { ChangeDetectionStrategy, Component, Input } from '@angular/core';

import { siteConfig } from '../../../../core/config/site.config';
import { SectionTitleComponent } from '../../../../shared/components/section-title/section-title.component';
import { ServiceCardComponent } from '../../../../shared/components/service-card/service-card.component';

@Component({
  selector: 'app-services-section',
  imports: [SectionTitleComponent, ServiceCardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section id="servicos" class="section" aria-labelledby="services-title">
      <div class="container-page">
        <app-section-title
          eyebrow="Serviços"
          titleId="services-title"
          [level]="headingLevel"
          title="Procedimentos odontológicos"
          subtitle="Lista inicial — a confirmação dos serviços oferecidos é feita após avaliação individualizada."
          center
        />
        <div class="grid gap-6 md:grid-cols-2 lg:grid-cols-3">
          @for (service of services; track service.id) {
            <app-service-card [service]="service" />
          }
        </div>
        <p class="mt-10 text-center text-xs text-brand-600 max-w-xl mx-auto">
          Os serviços são apresentados a título informativo. Esta página não substitui consulta
          profissional nem veicula promessas de resultado.
        </p>
      </div>
    </section>
  `,
})
export class ServicesSectionComponent {
  /** 1 quando a seção abre uma página própria (vira o <h1> da página). */
  @Input() headingLevel: 1 | 2 = 2;
  readonly services = siteConfig.services;
}
