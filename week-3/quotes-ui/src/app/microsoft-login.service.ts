import { Injectable, InjectionToken, inject } from '@angular/core';
import type { IPublicClientApplication } from '@azure/msal-browser';

// Not secrets: every browser sees these.
const TENANT_ID = 'e57fcdee-1fcb-435a-b1b6-9c500e7e903c';
const CLIENT_ID = '250bbab4-f4fa-4485-81c6-258f05b49595'; // the "QuotesApi" app registration
/** We ask for a token for our API. */
const SCOPES = [`api://${CLIENT_ID}/quotes.write`];

/** Microsoft's login library (MSAL). Downloaded only when used. Tests replace it. */
export const MSAL_CLIENT = new InjectionToken<() => Promise<IPublicClientApplication>>('MSAL_CLIENT', {
  providedIn: 'root',
  factory: () => async () => {
    const { createStandardPublicClientApplication } = await import('@azure/msal-browser');
    return createStandardPublicClientApplication({
      auth: {
        clientId: CLIENT_ID,
        authority: `https://login.microsoftonline.com/${TENANT_ID}`,
        redirectUri: `${window.location.origin}/`, // must be listed in the app registration
      },
      cache: { cacheLocation: 'sessionStorage' }, // closing the tab forgets it
    });
  },
});

/** The login is on Microsoft's page. This app never sees the password. */
@Injectable({ providedIn: 'root' })
export class MicrosoftLogin {
  private readonly newClient = inject(MSAL_CLIENT);

  /** Go to Microsoft. It sends the browser back to "/" with a code. */
  async start(returnUrl: string): Promise<void> {
    const client = await this.newClient();
    // Clears a login that was started but not finished, or MSAL refuses a new one.
    await client.handleRedirectPromise({ navigateToLoginRequestUrl: false });
    await client.loginRedirect({ scopes: SCOPES, prompt: 'select_account', state: returnUrl });
  }

  /** Back from Microsoft: swap the code for an access token. */
  async finish(): Promise<{ token: string; returnUrl: string }> {
    const client = await this.newClient();
    const result = await client.handleRedirectPromise({ navigateToLoginRequestUrl: false });
    if (!result) throw new Error('No Microsoft login was waiting for an answer.');
    client.setActiveAccount(result.account);
    return { token: result.accessToken, returnUrl: result.state || '/' };
  }

  /** A new token without asking the user. */
  async renew(): Promise<string> {
    const client = await this.newClient();
    const { CacheLookupPolicy } = await import('@azure/msal-browser');
    const result = await client.acquireTokenSilent({
      scopes: SCOPES,
      account: client.getActiveAccount() ?? undefined,
      cacheLookupPolicy: CacheLookupPolicy.RefreshToken, // not the old token from the cache
    });
    return result.accessToken;
  }

  /** Log out of this app, not of Microsoft. */
  async forget(): Promise<void> {
    await (await this.newClient()).clearCache();
  }
}
