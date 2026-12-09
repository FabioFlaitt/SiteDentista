import { TestBed } from '@angular/core/testing';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { NavbarComponent } from './navbar.component';
import { appConfig } from '../../app.config';

describe('NavbarComponent', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [NavbarComponent],
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
  });

  it('renders its icons with the application providers (no missing icon errors)', () => {
    const fixture = TestBed.createComponent(NavbarComponent);

    expect(() => fixture.detectChanges()).not.toThrow();
    const svgs = (fixture.nativeElement as HTMLElement).querySelectorAll('lucide-angular svg');
    expect(svgs.length).toBeGreaterThan(0);
  });

  it('labels the mobile menu button according to its state', () => {
    const fixture = TestBed.createComponent(NavbarComponent);
    fixture.detectChanges();
    const button = (fixture.nativeElement as HTMLElement).querySelector(
      'button[aria-controls="mobile-menu"]',
    ) as HTMLButtonElement;

    expect(button.getAttribute('aria-label')).toBe('Abrir menu');
    button.click();
    fixture.detectChanges();
    expect(button.getAttribute('aria-label')).toBe('Fechar menu');
    expect(button.getAttribute('aria-expanded')).toBe('true');
  });
});
