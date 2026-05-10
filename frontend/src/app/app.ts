import { Component, OnInit, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ThemeMasterService } from './core/services/theme-master.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `<router-outlet />`,
})
export class App implements OnInit {
  private readonly themeMaster = inject(ThemeMasterService);

  ngOnInit() {
    this.themeMaster.getCurrentTheme().subscribe({ error: () => undefined });
  }
}
