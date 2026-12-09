import { ChangeDetectionStrategy, Component } from '@angular/core';
import { LocationSectionComponent } from '../home/sections/location/location-section.component';

@Component({
  selector: 'app-location-page',
  imports: [LocationSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<app-location-section [headingLevel]="1" />`,
})
export class LocationPageComponent {}
