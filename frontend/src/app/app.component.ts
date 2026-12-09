import { Component, inject, OnInit } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { SeoService } from './core/services/seo.service';
import { PageViewTracker } from './core/services/page-view-tracker.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `<router-outlet />`,
})
export class AppComponent implements OnInit {
  private readonly seo = inject(SeoService);
  private readonly pageViews = inject(PageViewTracker);

  ngOnInit(): void {
    this.seo.initRouteSync();
    this.pageViews.start();
  }
}
