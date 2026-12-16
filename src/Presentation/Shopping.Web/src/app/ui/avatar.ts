import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Figma component "Avatar": initials on a soft teal circle with a white ring. */
@Component({
  selector: 'app-avatar',
  template: `{{ initials() }}`,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      width: var(--avatar-size);
      height: var(--avatar-size);
      border: 2px solid var(--color-surface);
      border-radius: var(--radius-full);
      background: var(--color-primary-soft);
      color: var(--color-primary);
      font-weight: 600;
      font-size: calc(var(--avatar-size) * 0.375);
    }
  `,
  host: { '[style.--avatar-size.px]': 'size()', '[attr.title]': 'label() || null' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Avatar {
  readonly initials = input.required<string>();
  readonly label = input<string>();
  readonly size = input(32);
}
