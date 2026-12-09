import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, skip } from 'rxjs';
import { NavbarComponent } from '../navbar/navbar.component';
import { FooterComponent } from '../footer/footer.component';
import { WhatsAppFabComponent } from '../../shared/components/whatsapp-fab/whatsapp-fab.component';

@Component({
  selector: 'app-public-layout',
  imports: [RouterOutlet, NavbarComponent, FooterComponent, WhatsAppFabComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a
      href="#main-content"
      class="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-50
             focus:bg-white focus:px-4 focus:py-2 focus:rounded-md focus:shadow-card"
      (click)="skipToContent($event)"
    >
      Pular para o conteúdo
    </a>
    <app-navbar />
    <main id="main-content" #main tabindex="-1" class="outline-none">
      <router-outlet />
    </main>
    <app-footer />
    <app-whatsapp-fab />
  `,
})
export class PublicLayoutComponent {
  private readonly main = viewChild.required<ElementRef<HTMLElement>>('main');

  constructor() {
    // Numa SPA a troca de página não é anunciada: leva o foco ao conteúdo novo
    // (exceto na primeira carga e em links para âncoras da mesma página).
    inject(Router)
      .events.pipe(
        filter((e): e is NavigationEnd => e instanceof NavigationEnd),
        skip(1),
        filter((e) => !e.urlAfterRedirects.includes('#')),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(() => this.main().nativeElement.focus({ preventScroll: true }));
  }

  /**
   * Com `<base href="/">`, o navegador resolve "#main-content" como "/#main-content":
   * fora da home, o link recarregaria o site na página inicial em vez de pular o menu.
   */
  skipToContent(event: Event): void {
    event.preventDefault();
    this.main().nativeElement.focus();
  }
}
