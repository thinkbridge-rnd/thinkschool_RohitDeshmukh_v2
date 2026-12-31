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
        <a routerLink="/" (click)="notice.clear()" routerLinkActive ariaCurrentWhenActive="page"
          [routerLinkActiveOptions]="{ exact: true }">All quotes</a>
        <a routerLink="/collections" (click)="notice.clear()" routerLinkActive ariaCurrentWhenActive="page">Collections</a>
        <div class="account">
          <a class="button primary" routerLink="/quotes/new" (click)="notice.clear()" routerLinkActive ariaCurrentWhenActive="page">Add quote</a>
          @if (auth.signedIn()) {
            <button type="button" class="quiet" (click)="logout()">Log out</button>
          } @else {
            <a routerLink="/login" (click)="notice.clear()" routerLinkActive ariaCurrentWhenActive="page">Log in</a>
          }
        </div>
      </nav>
    </header>
    <p role="status" class="notice">{{ notice.message() }}</p>
    <router-outlet />
  `,
  styles: `
    .topbar { background: var(--color-surface); border-bottom: 1px solid var(--color-border); }
    /* 8px here and 8px in each link make the 16px every page has, so the words line up with the page below. */
    nav { max-width: var(--page-width); margin: 0 auto; padding: var(--space-75); }
    nav, .account { display: flex; align-items: center; flex-wrap: wrap; gap: var(--space-50); }
    .account { margin-left: auto; }
    /* 44px high, so they are easy to tap */
    nav a:not(.button), nav button { padding: var(--space-100) var(--space-75); font-size: 14px; line-height: 20px; font-weight: 600; }
    nav a:not(.button) { color: var(--color-text-muted); text-decoration: none; border-radius: var(--radius-control); }
    nav a:not(.button):hover, nav a[aria-current='page']:not(.button) { color: var(--color-text); }
    nav a[aria-current='page']:not(.button) { text-decoration: underline; text-decoration-thickness: 2px; text-underline-offset: 6px; }
    .notice { max-width: calc(var(--page-width) - 2 * var(--space-200)); margin: 0 auto; font-weight: 600; overflow-wrap: anywhere; }
    .notice:not(:empty) { margin-top: var(--space-300); }
    @media (max-width: 672px) { .notice { margin-inline: var(--space-200); } }
    @media (max-width: 400px) { nav, .account { gap: 0; } }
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
