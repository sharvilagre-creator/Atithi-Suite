import { Component, OnInit, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { SeoService } from './core/seo/seo.service';
import { ThemeMasterService } from './core/services/theme-master.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `<router-outlet />`,
})
export class App implements OnInit {
  private readonly seo = inject(SeoService);
  private readonly themeMaster = inject(ThemeMasterService);

  ngOnInit() {
    this.seo.initRouterBinding();
    this.themeMaster.getCurrentTheme().subscribe({ error: () => undefined });
  }
}
