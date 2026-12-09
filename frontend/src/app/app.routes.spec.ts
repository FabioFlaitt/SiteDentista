import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { provideAppIcons } from './core/config/icons';

describe('app routes', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideAppIcons(),
      ],
    });
  });

  it('does not let the public 404 swallow the admin area', async () => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/admin/login');

    const text = (harness.routeNativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Painel administrativo');
    expect(text).not.toContain('Página não encontrada');
  });

  it('shows the 404 page inside the public layout (menu and footer stay available)', async () => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/pagina-que-nao-existe');

    const host = harness.fixture.nativeElement as HTMLElement;
    expect(host.textContent).toContain('Página não encontrada');
    expect(host.querySelector('header[role="banner"]')).not.toBeNull();
    expect(host.querySelector('footer')).not.toBeNull();
  });
});
