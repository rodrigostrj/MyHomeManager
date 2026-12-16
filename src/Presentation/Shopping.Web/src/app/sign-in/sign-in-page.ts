import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { LucideShoppingCart } from '@lucide/angular';
import { AuthService } from '../core/auth/auth.service';
import type { Provider } from '../core/auth/oidc';

/** Figma "07 · Sign in". */
@Component({
  selector: 'app-sign-in-page',
  imports: [LucideShoppingCart],
  template: `
    <main>
      <span class="app-icon"><svg lucideShoppingCart [size]="36"></svg></span>
      <h1>MyHomeManager</h1>
      <p class="tagline">Your household’s shopping list, shared with the people you live with.</p>
      <div class="buttons">
        <button
          type="button"
          class="btn btn-secondary btn-block"
          [disabled]="!auth.isConfigured('google')"
          (click)="signIn('google')"
        >
          Continue with Google
        </button>
        <button
          type="button"
          class="btn btn-secondary btn-block"
          [disabled]="!auth.isConfigured('microsoft')"
          (click)="signIn('microsoft')"
        >
          Continue with Microsoft
        </button>
      </div>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
    </main>
    <footer>Your email identifies you, so people can share lists with you.</footer>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      min-height: 100dvh;
    }
    main {
      display: flex;
      flex: 1;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 12px;
      padding: 0 var(--space-xl);
      text-align: center;
    }
    .app-icon {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 72px;
      height: 72px;
      margin-bottom: 4px;
      border-radius: var(--radius-lg);
      background: var(--color-primary);
      color: var(--color-on-primary);
    }
    h1 {
      margin: 0;
      font-size: 28px;
      font-weight: 700;
    }
    .tagline {
      margin: 0 0 24px;
      color: var(--color-text-muted);
    }
    .buttons {
      display: flex;
      flex-direction: column;
      gap: 12px;
      width: 100%;
    }
    .error {
      margin: 0;
      font-size: 14px;
      color: var(--color-danger);
    }
    footer {
      padding: 0 32px calc(40px + env(safe-area-inset-bottom));
      font-size: 13px;
      text-align: center;
      color: var(--color-text-muted);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SignInPage {
  protected readonly auth = inject(AuthService);

  /** Query parameters, through component input binding. */
  readonly returnUrl = input<string>('/');
  readonly error = input<string>();

  protected signIn(provider: Provider): void {
    this.auth.signIn(provider, this.returnUrl());
  }
}
