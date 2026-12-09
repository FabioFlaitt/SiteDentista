import { APP_ICONS } from './icons';
import { siteConfig } from './site.config';

/** Mesma conversão usada pelo lucide-angular para achar o ícone pelo nome. */
function toPascalCase(name: string): string {
  return name.replace(
    /(\w)([a-z0-9]*)(_|-|\s*)/g,
    (_m, first: string, rest: string) => first.toUpperCase() + rest.toLowerCase(),
  );
}

describe('APP_ICONS', () => {
  it('registers every icon referenced by the configured services', () => {
    const registered = Object.keys(APP_ICONS);
    for (const service of siteConfig.services) {
      expect(registered).withContext(service.icon).toContain(toPascalCase(service.icon));
    }
  });
});
