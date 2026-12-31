import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';

import { AuthService } from './auth.service';
import { AppError } from './http/app-error';
import { NoticeService } from './notice.service';

/** What to do when a button's API call fails. In one place, because every delete/add button needs the same. */
@Injectable({ providedIn: 'root' })
export class FailedAction {
  private readonly auth = inject(AuthService);
  private readonly notice = inject(NoticeService);
  private readonly router = inject(Router);

  /**
   * The message to show next to the button. `forbidden` is what a 403 means there.
   * An expired login returns '' and goes to the login page, which comes back here afterwards.
   */
  explain(error: unknown, forbidden: string): string {
    this.notice.clear(); // an older "added" next to this error would be confusing
    if (!(error instanceof AppError)) return 'Something unexpected went wrong.';
    if (error.kind === 'forbidden') return forbidden;
    if (error.kind !== 'unauthorized') return error.message;

    this.auth.signOut();
    this.notice.show('Your login expired. Log in again.');
    void this.router.navigate(['/login'], { queryParams: { returnUrl: this.router.url } });
    return '';
  }
}
