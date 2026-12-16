import { ChangeDetectionStrategy, Component, Injectable, inject, signal } from '@angular/core';

/** One short message at a time, for failures the user should know about. */
@Injectable({ providedIn: 'root' })
export class Toasts {
  readonly message = signal<string | null>(null);
  private timer?: ReturnType<typeof setTimeout>;

  show(message: string, durationMs = 4000): void {
    clearTimeout(this.timer);
    this.message.set(message);
    this.timer = setTimeout(() => this.message.set(null), durationMs);
  }

  dismiss(): void {
    clearTimeout(this.timer);
    this.message.set(null);
  }
}

@Component({
  selector: 'app-toaster',
  template: `
    <div role="status" aria-live="polite">
      @if (toasts.message(); as message) {
        <button type="button" class="toast" (click)="toasts.dismiss()">{{ message }}</button>
      }
    </div>
  `,
  styles: `
    div {
      position: fixed;
      inset: auto 0 96px;
      display: flex;
      justify-content: center;
      padding: 0 var(--space-lg);
      pointer-events: none;
      z-index: 10;
    }
    .toast {
      max-width: calc(var(--app-max-width) - 32px);
      padding: var(--space-md) var(--space-lg);
      border: none;
      border-radius: var(--radius-md);
      background: var(--color-text);
      color: var(--color-surface);
      font-size: 14px;
      text-align: left;
      pointer-events: auto;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Toaster {
  protected readonly toasts = inject(Toasts);
}
