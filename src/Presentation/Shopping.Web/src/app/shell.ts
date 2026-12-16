import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { BottomNav } from './ui/bottom-nav';

/** The signed-in layout: the page, with the bottom navigation under it. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, BottomNav],
  template: `
    <div class="page"><router-outlet /></div>
    <app-bottom-nav />
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      height: 100dvh;
    }
    .page {
      display: flex;
      flex-direction: column;
      flex: 1;
      overflow-y: auto;
    }
    .page > :not(router-outlet) {
      flex: 1;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Shell {}
