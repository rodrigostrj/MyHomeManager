import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { LucideLogOut } from '@lucide/angular';
import { AuthService } from '../core/auth/auth.service';
import { PeopleDirectory } from '../core/people/people-directory';
import { Avatar } from '../ui/avatar';

/** Not in the Figma file yet: who is signed in, and sign out. Built from the design's components. */
@Component({
  selector: 'app-account-page',
  imports: [Avatar, LucideLogOut],
  template: `
    <header class="app-bar"><h1>Account</h1></header>
    @if (auth.user(); as user) {
      <main class="content">
        <section class="card">
          <app-avatar [initials]="people.initials(user.userId)" [size]="48" />
          <span class="text">
            <span class="name">{{ user.name || people.displayName(user.userId) }}</span>
            <span class="email">{{ user.email }}</span>
          </span>
        </section>
        <p class="hint">
          Signed in with {{ provider() }}. People can share lists with you using this email.
        </p>
        <button type="button" class="btn btn-secondary btn-block" (click)="signOut()">
          <svg lucideLogOut [size]="20"></svg>
          Sign out
        </button>
      </main>
    }
  `,
  styles: `
    .app-bar {
      padding: calc(8px + env(safe-area-inset-top)) var(--space-lg) 12px;
      h1 {
        margin: 0;
        font-size: 26px;
        font-weight: 700;
      }
    }
    .content {
      display: flex;
      flex-direction: column;
      gap: var(--space-lg);
      padding: 4px var(--space-lg);
    }
    .card {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: var(--space-lg);
      border-radius: var(--radius-lg);
      background: var(--color-surface);
    }
    .text {
      display: flex;
      flex-direction: column;
      gap: 2px;
      min-width: 0;
    }
    .name {
      font-size: 16px;
      font-weight: 600;
    }
    .email {
      font-size: 13px;
      color: var(--color-text-muted);
      overflow-wrap: anywhere;
    }
    .hint {
      margin: 0;
      padding: 0 4px;
      font-size: 14px;
      color: var(--color-text-muted);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountPage {
  protected readonly auth = inject(AuthService);
  protected readonly people = inject(PeopleDirectory);
  private readonly router = inject(Router);

  protected readonly provider = computed(() =>
    this.auth.session()?.provider === 'microsoft' ? 'Microsoft' : 'Google',
  );

  protected async signOut(): Promise<void> {
    this.auth.signOut();
    await this.router.navigate(['/sign-in']);
  }
}
