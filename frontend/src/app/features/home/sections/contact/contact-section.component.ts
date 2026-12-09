import { ChangeDetectionStrategy, Component, Input, inject, signal } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { LucideAngularModule } from 'lucide-angular';
import { siteConfig } from '../../../../core/config/site.config';
import { SectionTitleComponent } from '../../../../shared/components/section-title/section-title.component';
import { WhatsAppService } from '../../../../core/services/whatsapp.service';

@Component({
  selector: 'app-contact-section',
  imports: [ReactiveFormsModule, RouterLink, LucideAngularModule, SectionTitleComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section id="contato" class="section bg-surface-muted" aria-labelledby="contact-title">
      <div class="container-page grid gap-10 md:grid-cols-2">
        <div>
          <app-section-title
            eyebrow="Contato"
            title="Fale com a Dra. Bruna"
            titleId="contact-title"
            [level]="headingLevel"
            subtitle="O WhatsApp é o canal preferencial. Também estamos no Instagram e no Linktree."
          />

          <ul class="space-y-4">
            <li class="flex items-center gap-3">
              <lucide-angular name="message-circle" [size]="20" aria-hidden="true" />
              <a
                [href]="whatsappUrl()"
                target="_blank"
                rel="noopener noreferrer"
                class="font-semibold text-brand-800"
                (click)="trackWhatsApp($event)"
              >
                {{ siteConfig.contact.whatsappDisplay }}
                <span class="sr-only">(WhatsApp, abre em nova aba)</span>
              </a>
            </li>
            <li class="flex items-center gap-3">
              <lucide-angular name="instagram" [size]="20" aria-hidden="true" />
              <a
                [href]="siteConfig.contact.instagramUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="font-semibold text-brand-800"
              >
                {{ siteConfig.contact.instagramHandle }}
                <span class="sr-only">(Instagram, abre em nova aba)</span>
              </a>
            </li>
            <li class="flex items-center gap-3">
              <lucide-angular name="link" [size]="20" aria-hidden="true" />
              <a
                [href]="siteConfig.contact.linktreeUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="font-semibold text-brand-800"
              >
                Linktree completo
                <span class="sr-only">(abre em nova aba)</span>
              </a>
            </li>
          </ul>
        </div>

        <form
          [formGroup]="form"
          (ngSubmit)="submit()"
          class="card space-y-4"
          aria-labelledby="contact-form-title"
          novalidate
        >
          <h3 id="contact-form-title" class="font-display">Mensagem pelo WhatsApp</h3>

          <label class="block">
            <span class="text-sm text-brand-700">Nome</span>
            <input
              type="text"
              formControlName="name"
              class="mt-1 w-full rounded-lg border border-brand-200 bg-white px-3 py-2 text-sm
                     focus:border-brand-500"
              autocomplete="name"
              maxlength="80"
              [attr.aria-invalid]="hasError('name')"
              aria-describedby="contact-name-error"
              required
            />
            <span id="contact-name-error" class="text-xs text-red-800">
              @if (hasError('name')) {
                Informe seu nome.
              }
            </span>
          </label>

          <label class="block">
            <span class="text-sm text-brand-700">Mensagem</span>
            <textarea
              formControlName="message"
              rows="4"
              maxlength="800"
              class="mt-1 w-full rounded-lg border border-brand-200 bg-white px-3 py-2 text-sm
                     focus:border-brand-500"
              [attr.aria-invalid]="hasError('message')"
              aria-describedby="contact-message-hint contact-message-error"
              required
            ></textarea>
            <span id="contact-message-hint" class="block text-xs text-brand-600">
              Conte brevemente o que deseja. Evite enviar detalhes de saúde por mensagem — eles são
              tratados em consulta.
            </span>
            <span id="contact-message-error" class="text-xs text-red-800">
              @if (hasError('message')) {
                Escreva sua mensagem (mínimo de 10 caracteres).
              }
            </span>
          </label>

          <button type="submit" class="btn-primary w-full">
            <lucide-angular name="send" [size]="18" aria-hidden="true" />
            Enviar via WhatsApp
          </button>

          <p class="text-xs text-brand-600">
            O site não armazena o que você digitar: a mensagem é aberta no WhatsApp, serviço da
            Meta, para você enviar. Saiba mais na
            <a routerLink="/privacidade">Política de Privacidade</a>.
          </p>
        </form>
      </div>
    </section>
  `,
})
export class ContactSectionComponent {
  /** 1 quando a seção abre uma página própria (vira o <h1> da página). */
  @Input() headingLevel: 1 | 2 = 2;
  protected readonly siteConfig = siteConfig;
  private readonly fb = inject(FormBuilder);
  private readonly whatsapp = inject(WhatsAppService);
  private readonly router = inject(Router);
  private readonly doc = inject(DOCUMENT);

  readonly whatsappUrl = signal(this.whatsapp.buildUrl());

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80)]],
    message: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(800)]],
  });

  hasError(control: 'name' | 'message'): boolean {
    const c = this.form.controls[control];
    return c.touched && c.invalid;
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { name, message } = this.form.getRawValue();
    const greeting = `Olá, Dra. Bruna! Meu nome é ${name.trim()}. ${message.trim()}`;
    const url = this.whatsapp.track(this.router.url, greeting);
    this.whatsappUrl.set(url);
    this.doc.defaultView?.open(url, '_blank', 'noopener,noreferrer');
  }

  trackWhatsApp(event: MouseEvent): void {
    const url = this.whatsapp.track(this.router.url);
    (event.currentTarget as HTMLAnchorElement).href = url;
    this.whatsappUrl.set(url);
  }
}
