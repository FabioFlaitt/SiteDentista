import { ChangeDetectionStrategy, Component } from '@angular/core';
import { AboutSectionComponent } from '../home/sections/about/about-section.component';
import { DifferentialsSectionComponent } from '../home/sections/differentials/differentials-section.component';
import { ClinicSectionComponent } from '../home/sections/clinic/clinic-section.component';

@Component({
  selector: 'app-about-page',
  imports: [AboutSectionComponent, DifferentialsSectionComponent, ClinicSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-about-section [headingLevel]="1" />
    <app-differentials-section />
    <app-clinic-section />
  `,
})
export class AboutComponent {}
