import { Component, computed, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';

import { MicrosoftLogin } from '../../microsoft-login.service';
import { NoticeService } from '../../notice.service';
import { SignIn } from '../../sign-in/sign-in';

@Component({
  selector: 'app-login-page',
  imports: [SignIn],
  template: `
    <main class="narrow">
      <section class="card" aria-labelledby="login-heading">
        <h1 id="login-heading">Log in</h1>
        <app-sign-in (signedIn)="onSignedIn()" />
        <p class="hint or">Or use your work account. You log in on Microsoft's own page.</p>
        <button type="button" class="microsoft" (click)="microsoftLogin()">Log in with Microsoft</button>
        <div role="alert">
          @if (microsoftError()) {
            <p class="error">{{ microsoftError() }}</p>
          }
        </div>
      </section>
    </main>
  `,
  styles: `
    .microsoft { justify-self: start; }
    .or { padding-top: var(--space-200); border-top: 1px solid var(--color-border); }
  `,
})
export class LoginPage {
  private readonly router = inject(Router);
  private readonly notice = inject(NoticeService);
  private readonly microsoft = inject(MicrosoftLogin);

  /** Where the guard wanted to go, from ?returnUrl=. */
  readonly returnUrl = input<string>();
  /** Only paths inside this app: the value comes from the address bar, so anyone can write it. */
  private readonly target = computed(() => {
    const url = this.returnUrl();
    return url?.startsWith('/') && !url.startsWith('//') ? url : '/';
  });

  protected readonly microsoftError = signal('');

  protected onSignedIn(): void {
    this.notice.clear();
    void this.router.navigateByUrl(this.target(), { replaceUrl: true });
  }

  protected async microsoftLogin(): Promise<void> {
    this.microsoftError.set('');
    try {
      await this.microsoft.start(this.target()); // the browser leaves this page
    } catch {
      this.microsoftError.set('Could not open the Microsoft login. Check your connection and try again.');
    }
  }
}
