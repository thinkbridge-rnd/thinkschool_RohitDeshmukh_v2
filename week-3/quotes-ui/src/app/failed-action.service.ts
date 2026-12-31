import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';

import { AuthService } from './auth.service';
import { AppError } from './http/app-error';
import { NoticeService } from './notice.service';

/** What to do when a button's API call fails. */
@Injectable({ providedIn: 'root' })
export class FailedAction {
  private readonly auth = inject(AuthService);
  private readonly notice = inject(NoticeService);
  private readonly router = inject(Router);

  /** The message to show. `forbidden` is the text for a 403. An expired login goes to the login page. */
  explain(error: unknown, forbidden: string): string {
    this.notice.clear(); // no old success message next to an error
    if (!(error instanceof AppError)) return 'Something unexpected went wrong.';
    if (error.kind === 'forbidden') return forbidden;
    if (error.kind !== 'unauthorized') return error.message;

    this.auth.signOut();
    this.notice.show('Your login expired. Log in again.');
    void this.router.navigate(['/login'], { queryParams: { returnUrl: this.router.url } });
    return '';
  }
}
