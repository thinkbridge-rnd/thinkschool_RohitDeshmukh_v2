import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

import { AuthService } from './auth.service';
import { QuoteDraft } from './create-quote/quote-draft.service';
import { NoticeService } from './notice.service';

/** The shell: header, the message line, and whichever page the URL asks for. */
@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <header class="topbar">
      <nav aria-label="Main">
        <a class="button" routerLink="/" (click)="notice.clear()" routerLinkActive ariaCurrentWhenActive="page"
          [routerLinkActiveOptions]="{ exact: true }">All quotes</a>
        <div class="account">
          <a class="button" routerLink="/quotes/new" (click)="notice.clear()" routerLinkActive ariaCurrentWhenActive="page">Add quote</a>
          @if (auth.signedIn()) {
            <button type="button" (click)="logout()">Log out</button>
          } @else {
            <a class="button" routerLink="/login" (click)="notice.clear()" routerLinkActive ariaCurrentWhenActive="page">Log in</a>
          }
        </div>
      </nav>
    </header>
    <p role="status" class="notice">{{ notice.message() }}</p>
    <router-outlet />
  `,
  styles: `
    .topbar, .notice { max-width: 960px; margin: 0 auto; padding: 0 var(--space-200); }
    .topbar { padding-top: var(--space-200); }
    nav, .account { display: flex; gap: var(--space-100); flex-wrap: wrap; }
    nav { justify-content: space-between; }
    .notice:not(:empty) { margin-top: var(--space-200); font-weight: 600; }
  `,
})
export class App {
  protected readonly auth = inject(AuthService);
  protected readonly notice = inject(NoticeService);
  private readonly draft = inject(QuoteDraft);
  private readonly router = inject(Router);

  protected logout(): void {
    this.draft.take(); // the next person must not find the previous user's text
    this.auth.logout().subscribe((revoked) => {
      this.notice.show(
        revoked ? 'You are logged out.' : 'You are logged out here, but the server could not be told. Your session will expire on its own.',
      );
    });
    void this.router.navigateByUrl('/');
  }
}
