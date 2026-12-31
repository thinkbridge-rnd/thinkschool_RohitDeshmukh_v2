import { Location } from '@angular/common';
import { inject } from '@angular/core';

import { AuthService } from './auth.service';
import { MicrosoftLogin } from './microsoft-login.service';
import { NoticeService } from './notice.service';

/** Runs before the first page is shown. Does nothing unless Microsoft has just sent the browser back here. */
export async function finishMicrosoftLogin(hash = window.location.hash): Promise<void> {
  const answer = new URLSearchParams(hash.slice(1));
  if (!answer.has('state') || !(answer.has('code') || answer.has('error'))) return;

  // inject() works only before the first await.
  const microsoft = inject(MicrosoftLogin);
  const auth = inject(AuthService);
  const notice = inject(NoticeService);
  const location = inject(Location);

  try {
    const { token, returnUrl } = await microsoft.finish();
    auth.useMicrosoftToken(token);
    location.replaceState(returnUrl); // the router has not started yet: it will open this address
  } catch {
    notice.show('The Microsoft login did not finish. Try again.');
    location.replaceState('/login');
  }
}
