import { booleanAttribute, ChangeDetectionStrategy, Component, Input } from '@angular/core';

/**
 * Título de seção. Na página inicial as seções usam <h2> (o <h1> é o do topo);
 * nas páginas próprias (/sobre, /servicos...) a primeira seção usa level=1, para
 * cada página ter exatamente um <h1>.
 */
@Component({
  selector: 'app-section-title',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="mb-10 md:mb-14" [class.text-center]="center">
      @if (eyebrow) {
        <span class="eyebrow">{{ eyebrow }}</span>
      }
      <!-- O id permite que a <section> use aria-labelledby apontando para este título. -->
      @if (level === 1) {
        <h1 class="mt-3" [attr.id]="titleId ?? null">{{ title }}</h1>
      } @else {
        <h2 class="mt-3" [attr.id]="titleId ?? null">{{ title }}</h2>
      }
      @if (subtitle) {
        <p class="mt-4 text-brand-700 text-base md:text-lg max-w-2xl" [class.mx-auto]="center">
          {{ subtitle }}
        </p>
      }
    </header>
  `,
})
export class SectionTitleComponent {
  @Input({ required: true }) title!: string;
  @Input() eyebrow?: string;
  @Input() subtitle?: string;
  @Input() titleId?: string;
  @Input() level: 1 | 2 = 2;
  @Input({ transform: booleanAttribute }) center = false;
}
