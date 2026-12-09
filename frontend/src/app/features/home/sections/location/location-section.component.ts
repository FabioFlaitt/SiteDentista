import { ChangeDetectionStrategy, Component, Input, inject, signal } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { LucideAngularModule } from 'lucide-angular';
import { siteConfig } from '../../../../core/config/site.config';
import { SectionTitleComponent } from '../../../../shared/components/section-title/section-title.component';

@Component({
  selector: 'app-location-section',
  imports: [LucideAngularModule, SectionTitleComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section id="localizacao" class="section" aria-labelledby="location-title">
      <div class="container-page grid gap-10 md:grid-cols-2 items-stretch">
        <div>
          <app-section-title
            eyebrow="Localização"
            title="Onde encontrar"
            titleId="location-title"
            [level]="headingLevel"
            subtitle="Consulte o endereço, abra a rota no Google Maps e veja os horários de funcionamento."
          />

          <address class="not-italic text-brand-700 leading-relaxed">
            {{ siteConfig.address.street }}<br />
            {{ siteConfig.address.neighborhood }}<br />
            {{ siteConfig.address.city }} - {{ siteConfig.address.state }},
            {{ siteConfig.address.postalCode }}
          </address>

          <a
            [href]="siteConfig.address.mapsRouteUrl"
            target="_blank"
            rel="noopener noreferrer"
            class="btn-secondary mt-6"
          >
            <lucide-angular name="navigation" [size]="18" aria-hidden="true" />
            Abrir rota no Google Maps
            <span class="sr-only">(abre em nova aba)</span>
          </a>

          <section class="mt-10" aria-labelledby="hours-title">
            <h3 id="hours-title" class="font-display text-lg">Horários</h3>
            <ul class="mt-3 space-y-2 text-sm text-brand-700">
              @for (slot of siteConfig.businessHours; track slot.day) {
                <li class="flex items-center justify-between gap-4">
                  <span>{{ slot.day }}</span>
                  @if (slot.confirmed) {
                    <span>{{ slot.open }} — {{ slot.close }}</span>
                  } @else {
                    <span class="text-brand-600 italic">A confirmar</span>
                  }
                </li>
              }
            </ul>
            <p class="mt-4 text-xs text-brand-600">
              Informações sobre estacionamento e acessibilidade serão exibidas após confirmação.
            </p>
          </section>
        </div>

        <div
          class="rounded-2xl overflow-hidden shadow-card border border-brand-100 min-h-[320px] bg-brand-50"
        >
          @if (mapLoaded()) {
            <iframe
              title="Mapa da localização do consultório (Google Maps)"
              [src]="mapUrl"
              loading="lazy"
              referrerpolicy="strict-origin-when-cross-origin"
              class="w-full h-full min-h-[320px] border-0"
            ></iframe>
          } @else {
            <div
              class="flex h-full min-h-[320px] flex-col items-center justify-center gap-4 p-6 text-center"
            >
              <lucide-angular
                name="map-pin"
                [size]="32"
                class="text-brand-700"
                aria-hidden="true"
              />
              <p class="max-w-xs text-sm text-brand-700">
                O mapa é carregado do Google Maps somente se você pedir — assim nenhum dado é
                enviado ao Google sem a sua ação.
              </p>
              <button type="button" class="btn-primary" (click)="mapLoaded.set(true)">
                Mostrar mapa
              </button>
            </div>
          }
        </div>
      </div>
    </section>
  `,
})
export class LocationSectionComponent {
  /** 1 quando a seção abre uma página própria (vira o <h1> da página). */
  @Input() headingLevel: 1 | 2 = 2;
  protected readonly siteConfig = siteConfig;
  private readonly sanitizer = inject(DomSanitizer);
  readonly mapLoaded = signal(false);
  // URL fixa, montada a partir do endereço configurado (não vem de entrada do usuário).
  readonly mapUrl: SafeResourceUrl = this.sanitizer.bypassSecurityTrustResourceUrl(
    siteConfig.address.mapsEmbedUrl,
  );
}
