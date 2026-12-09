import { safeAdminReturnUrl } from './auth.guard';

describe('safeAdminReturnUrl', () => {
  it('keeps internal admin routes', () => {
    expect(safeAdminReturnUrl('/admin/acessos')).toBe('/admin/acessos');
    expect(safeAdminReturnUrl('/admin/whatsapp-clicks?x=1')).toBe('/admin/whatsapp-clicks?x=1');
  });

  it('falls back to the dashboard for anything else', () => {
    for (const value of [
      null,
      '',
      'https://evil.example/admin/x',
      '//evil.example',
      '/\\evil.example',
      '/admin/login',
      '/sobre',
      'javascript:alert(1)',
    ]) {
      expect(safeAdminReturnUrl(value)).withContext(String(value)).toBe('/admin/dashboard');
    }
  });
});
