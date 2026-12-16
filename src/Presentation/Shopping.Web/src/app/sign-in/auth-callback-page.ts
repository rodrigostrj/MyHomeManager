import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, type OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { PeopleDirectory } from '../core/people/people-directory';

/** Where Google and Microsoft send the browser back with the ID token. */
@Component({
  selector: 'app-auth-callback-page',
  template: `<p aria-busy="true">Signing you in…</p>`,
  styles: `
    :host {
      display: flex;
      align-items: center;
      justify-content: center;
      min-height: 100dvh;
      color: var(--color-text-muted);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuthCallbackPage implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly people = inject(PeopleDirectory);
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);

  async ngOnInit(): Promise<void> {
    // The router drops the fragment on navigation, so read it from the address bar first.
    const fragment = this.document.location.hash;

    try {
      const returnUrl = await this.auth.completeSignIn(fragment);
      const user = this.auth.user();
      if (user) await this.people.remember(user.email, user.name);
      await this.router.navigateByUrl(returnUrl.startsWith('/') ? returnUrl : '/', {
        replaceUrl: true,
      });
    } catch (error) {
      const message = error instanceof Error ? error.message : 'Sign-in failed.';
      await this.router.navigate(['/sign-in'], {
        queryParams: { error: message },
        replaceUrl: true,
      });
    }
  }
}
