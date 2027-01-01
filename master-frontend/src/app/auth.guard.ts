import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { AuthService } from './auth.service';

/** Pages that need a login. Remembers where you were going, so login can send you there. */
export const signedInGuard: CanActivateFn = (_route, state) =>
  inject(AuthService).signedIn() || inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });

/** The login page makes no sense when you are already logged in. */
export const signedOutGuard: CanActivateFn = () => !inject(AuthService).signedIn() || inject(Router).createUrlTree(['/']);
