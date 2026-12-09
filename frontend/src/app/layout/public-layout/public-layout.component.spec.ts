import { TestBed } from '@angular/core/testing';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { PublicLayoutComponent } from './public-layout.component';
import { WhatsAppService } from '../../core/services/whatsapp.service';
import { appConfig } from '../../app.config';

/**
 * Clica num link sem deixar o navegador do teste seguir o href (o que derrubaria o
 * Karma). Devolve se o próprio componente já tinha impedido a navegação.
 */
function clickWithoutNavigating(link: HTMLAnchorElement): boolean {
  let preventedByComponent = false;
  const guard = (event: Event) => {
    preventedByComponent = event.defaultPrevented;
    event.preventDefault();
  };
  document.addEventListener('click', guard);
  try {
    link.click();
  } finally {
    document.removeEventListener('click', guard);
  }
  return preventedByComponent;
}

describe('PublicLayoutComponent', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [PublicLayoutComponent],
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
  });

  it('skip link moves focus to the main content instead of following "/#main-content"', () => {
    const fixture = TestBed.createComponent(PublicLayoutComponent);
    fixture.detectChanges();
    const host = fixture.nativeElement as HTMLElement;
    const link = host.querySelector('a[href="#main-content"]') as HTMLAnchorElement;
    const main = host.querySelector('#main-content') as HTMLElement;

    const prevented = clickWithoutNavigating(link);

    expect(prevented).withContext('o href resolvido com <base href="/"> leva à home').toBeTrue();
    expect(document.activeElement).toBe(main);
  });

  it('footer WhatsApp link records the click and uses the pre-filled message', () => {
    const whatsapp = TestBed.inject(WhatsAppService);
    const track = spyOn(whatsapp, 'track').and.callThrough();
    const fixture = TestBed.createComponent(PublicLayoutComponent);
    fixture.detectChanges();
    const link = (fixture.nativeElement as HTMLElement).querySelector(
      'footer a[href^="https://wa.me/"]',
    ) as HTMLAnchorElement;

    expect(link.href).toContain('?text=');
    clickWithoutNavigating(link);

    expect(track).toHaveBeenCalledTimes(1);
  });
});
