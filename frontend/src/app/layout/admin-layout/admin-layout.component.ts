import { ChangeDetectionStrategy, Component, ElementRef, inject, viewChild } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { AuthService } from '../../core/services/auth.service';

interface AdminLink {
  label: string;
  path: string;
  icon: string;
}

@Component({
  selector: 'app-admin-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, LucideAngularModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a
      href="#admin-content"
      class="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-50
             focus:bg-white focus:px-4 focus:py-2 focus:rounded-md focus:shadow-card"
      (click)="skipToContent($event)"
    >
      Pular para o conteúdo
    </a>
    <div class="min-h-screen bg-surface-muted md:flex">
      <aside
        class="hidden md:flex md:flex-col w-60 shrink-0 border-r border-brand-100 bg-white py-6"
        aria-label="Navegação do painel"
      >
        <div class="px-6">
          <p class="font-display text-lg text-brand-900">Painel</p>
          <p class="text-xs text-brand-600">Área administrativa</p>
        </div>
        <nav class="mt-6 flex-1 flex flex-col gap-1 px-3" aria-label="Seções do painel">
          @for (link of links; track link.path) {
            <a
              [routerLink]="link.path"
              routerLinkActive="bg-brand-50 text-brand-900 font-semibold"
              ariaCurrentWhenActive="page"
              class="flex items-center gap-3 px-3 py-2 rounded-lg text-sm text-brand-700 no-underline
                     hover:bg-brand-50"
            >
              <lucide-angular [name]="link.icon" [size]="18" />
              {{ link.label }}
            </a>
          }
        </nav>
        <div class="px-6 mt-4 text-xs text-brand-600">
          <p>{{ auth.currentUser()?.displayName ?? 'Administração' }}</p>
          <p class="truncate">{{ auth.currentUser()?.email }}</p>
        </div>
      </aside>

      <div class="flex-1 min-w-0 flex flex-col">
        <header class="bg-white border-b border-brand-100">
          <div class="px-4 md:px-6 py-3 flex items-center justify-between gap-3">
            <p class="md:hidden font-display text-brand-900">Painel</p>
            <div class="ml-auto flex items-center gap-3 text-sm text-brand-700">
              <span class="hidden sm:inline-flex items-center gap-2">
                <lucide-angular name="user-round" [size]="18" />
                {{ auth.currentUser()?.email ?? '' }}
              </span>
              <button type="button" class="btn-ghost min-h-[40px] px-3" (click)="logout()">
                <lucide-angular name="log-out" [size]="16" />
                Sair
              </button>
            </div>
          </div>
          <nav
            class="md:hidden flex gap-1 overflow-x-auto px-2 pb-2"
            aria-label="Seções do painel (celular)"
          >
            @for (link of links; track link.path) {
              <a
                [routerLink]="link.path"
                routerLinkActive="bg-brand-700 text-white"
                ariaCurrentWhenActive="page"
                class="flex shrink-0 items-center gap-2 rounded-lg px-3 py-2 text-sm text-brand-800
                       no-underline min-h-[40px]"
              >
                <lucide-angular [name]="link.icon" [size]="16" />
                {{ link.label }}
              </a>
            }
          </nav>
        </header>
        <main id="admin-content" #main class="flex-1 p-4 md:p-6 outline-none" tabindex="-1">
          <router-outlet />
        </main>
      </div>
    </div>
  `,
})
export class AdminLayoutComponent {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly main = viewChild.required<ElementRef<HTMLElement>>('main');

  readonly links: AdminLink[] = [
    { label: 'Resumo', path: '/admin/dashboard', icon: 'layout-dashboard' },
    { label: 'Acessos', path: '/admin/acessos', icon: 'chart-line' },
    { label: 'Localizações', path: '/admin/locations', icon: 'map-pin' },
    { label: 'Cliques WhatsApp', path: '/admin/whatsapp-clicks', icon: 'message-circle' },
    { label: 'Conta', path: '/admin/conta', icon: 'key-round' },
  ];

  /** Ver PublicLayoutComponent: "#admin-content" com `<base href="/">` levaria à home. */
  skipToContent(event: Event): void {
    event.preventDefault();
    this.main().nativeElement.focus();
  }

  logout(): void {
    this.auth.logout().subscribe(() => void this.router.navigate(['/admin/login']));
  }
}
