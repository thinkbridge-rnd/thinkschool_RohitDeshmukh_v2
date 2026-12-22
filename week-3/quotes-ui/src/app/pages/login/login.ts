import { Component, inject, input } from '@angular/core';
import { Router } from '@angular/router';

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
      </section>
    </main>
  `,
})
export class LoginPage {
  private readonly router = inject(Router);
  private readonly notice = inject(NoticeService);

  /** Where the guard wanted to go, from ?returnUrl=. */
  readonly returnUrl = input<string>();

  protected onSignedIn(): void {
    this.notice.clear();
    // Only paths inside this app: the value comes from the address bar, so anyone can write it.
    const url = this.returnUrl();
    const target = url?.startsWith('/') && !url.startsWith('//') ? url : '/';
    void this.router.navigateByUrl(target, { replaceUrl: true });
  }
}
