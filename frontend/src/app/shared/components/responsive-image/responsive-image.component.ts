import { ChangeDetectionStrategy, Component, Input, booleanAttribute } from '@angular/core';

/**
 * Foto responsiva: o navegador escolhe a variante WebP mais adequada à tela
 * (`/images/<nome>-<largura>.webp`) e usa o JPEG original como reserva. As
 * variantes são geradas a partir do JPEG (ver README, "Imagens responsivas").
 */
@Component({
  selector: 'app-responsive-image',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `
    <picture class="contents">
      <source type="image/webp" [attr.srcset]="srcset" [attr.sizes]="sizes" />
      <img
        [src]="fallback"
        [alt]="alt"
        [attr.width]="width"
        [attr.height]="height"
        [attr.loading]="priority ? 'eager' : 'lazy'"
        [attr.fetchpriority]="priority ? 'high' : null"
        decoding="async"
        [class]="imgClass"
      />
    </picture>
  `,
})
export class ResponsiveImageComponent {
  /** Nome-base do arquivo em /images, sem extensão (ex.: "dra-bruna-portrait"). */
  @Input({ required: true }) name!: string;
  @Input({ required: true }) widths!: number[];
  @Input({ required: true }) alt!: string;
  /** Largura ocupada na tela, no formato do atributo `sizes`. */
  @Input() sizes = '100vw';
  @Input() width?: number;
  @Input() height?: number;
  /** Imagem principal da página (LCP): carrega já, com prioridade alta. */
  @Input({ transform: booleanAttribute }) priority = false;
  @Input() imgClass = '';

  get srcset(): string {
    return this.widths.map((w) => `/images/${this.name}-${w}.webp ${w}w`).join(', ');
  }

  get fallback(): string {
    return `/images/${this.name}.jpg`;
  }
}
