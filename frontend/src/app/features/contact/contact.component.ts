import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ContactSectionComponent } from '../home/sections/contact/contact-section.component';

@Component({
  selector: 'app-contact-page',
  imports: [ContactSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<app-contact-section [headingLevel]="1" />`,
})
export class ContactPageComponent {}
