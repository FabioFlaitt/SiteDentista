import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ServicesSectionComponent } from '../home/sections/services/services-section.component';
import { ContactSectionComponent } from '../home/sections/contact/contact-section.component';

@Component({
  selector: 'app-services-page',
  imports: [ServicesSectionComponent, ContactSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-services-section [headingLevel]="1" />
    <app-contact-section />
  `,
})
export class ServicesPageComponent {}
