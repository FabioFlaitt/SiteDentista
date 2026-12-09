import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SectionTitleComponent } from '../../../../shared/components/section-title/section-title.component';
import { ResponsiveImageComponent } from '../../../../shared/components/responsive-image/responsive-image.component';

interface ClinicPhoto {
  name: string;
  alt: string;
  caption: string;
  wide?: boolean;
}

/*
 * A foto "dra-bruna-atendimento.jpg" (profissional executando um procedimento em
 * paciente) foi retirada da galeria: a Resolução CFO-196/2019, art. 3º, proíbe a
 * divulgação de imagens do transcurso/realização de procedimentos (exceto em
 * publicações científicas). Reinclua só após avaliação da profissional/CRO-SP.
 */
@Component({
  selector: 'app-clinic-section',
  imports: [SectionTitleComponent, ResponsiveImageComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="section" aria-labelledby="clinic-title">
      <div class="container-page">
        <app-section-title
          eyebrow="O consultório"
          title="Um espaço acolhedor em Araraquara"
          titleId="clinic-title"
          subtitle="Ambiente planejado para oferecer conforto, higiene e tranquilidade durante o atendimento."
          center
        />

        <div class="grid gap-4 md:gap-5 md:grid-cols-6 md:grid-rows-2">
          @for (photo of photos; track photo.name) {
            <figure
              class="relative rounded-2xl overflow-hidden shadow-card bg-brand-50 group"
              [class.md:col-span-4]="photo.wide"
              [class.md:row-span-2]="photo.wide"
              [class.md:col-span-2]="!photo.wide"
            >
              <app-responsive-image
                [name]="photo.name"
                [widths]="[480, 800, 1280]"
                [sizes]="
                  photo.wide ? '(min-width: 768px) 64vw, 92vw' : '(min-width: 768px) 32vw, 92vw'
                "
                [alt]="photo.alt"
                [width]="1280"
                [height]="960"
                imgClass="w-full h-full object-cover aspect-[4/3] transition-transform duration-300 group-hover:scale-105"
              />
              <figcaption
                class="absolute bottom-0 left-0 right-0 p-3 bg-gradient-to-t from-brand-900/80 to-transparent
                       text-white text-xs md:text-sm"
              >
                {{ photo.caption }}
              </figcaption>
            </figure>
          }
        </div>

        <p class="mt-8 text-center text-xs text-brand-600 max-w-xl mx-auto">
          Imagens reais do consultório da Dra. Bruna Molina (CRO-SP 145594). Qualquer procedimento é
          precedido de avaliação clínica individualizada.
        </p>
      </div>
    </section>
  `,
})
export class ClinicSectionComponent {
  readonly photos: ClinicPhoto[] = [
    {
      name: 'consultorio-sala',
      alt: 'Sala principal do consultório odontológico com cadeira, equipamentos e bancada',
      caption: 'Sala de atendimento',
      wide: true,
    },
    {
      name: 'consultorio-recepcao',
      alt: 'Vista do consultório mostrando mesa de atendimento ao fundo e cadeira odontológica',
      caption: 'Ambiente integrado',
    },
    {
      name: 'consultorio-mesa',
      alt: 'Mesa de consulta com cadeiras para o paciente e acompanhante',
      caption: 'Espaço de conversa com o paciente',
    },
  ];
}
