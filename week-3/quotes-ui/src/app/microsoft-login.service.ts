import { Injectable, InjectionToken, inject } from '@angular/core';
import type { IPublicClientApplication } from '@azure/msal-browser';

// Not secrets: every browser that opens the login page sees these. A single-page app has no secret at all.
const TENANT_ID = 'e57fcdee-1fcb-435a-b1b6-9c500e7e903c';
const CLIENT_ID = '250bbab4-f4fa-4485-81c6-258f05b49595'; // the "QuotesApi" app registration
/** What we ask Microsoft for: a token for our API that may write quotes. */
const SCOPES = [`api://${CLIENT_ID}/quotes.write`];

/** Makes Microsoft's login library (MSAL) ready. Downloaded only when used. A token, so tests can give a fake. */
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
      cache: { cacheLocation: 'sessionStorage' }, // like our own tokens: closing the tab forgets them
    });
  },
});

/** The login itself happens on Microsoft's page. This app never sees the Microsoft password. */
@Injectable({ providedIn: 'root' })
export class MicrosoftLogin {
  private readonly newClient = inject(MSAL_CLIENT);

  /** Leave for Microsoft's login page. It sends the browser back to "/" with an answer after the "#". */
  async start(returnUrl: string): Promise<void> {
    const client = await this.newClient();
    // Clears a login that was started before and never finished (the Back button), or MSAL refuses a new one.
    await client.handleRedirectPromise({ navigateToLoginRequestUrl: false });
    await client.loginRedirect({ scopes: SCOPES, prompt: 'select_account', state: returnUrl });
  }

  /** Back from Microsoft: swap the answer in the address for an access token. */
  async finish(): Promise<{ token: string; returnUrl: string }> {
    const client = await this.newClient();
    const result = await client.handleRedirectPromise({ navigateToLoginRequestUrl: false });
    if (!result) throw new Error('No Microsoft login was waiting for an answer.');
    client.setActiveAccount(result.account);
    return { token: result.accessToken, returnUrl: result.state || '/' };
  }

  /** A new access token without asking the user. Fails when Microsoft wants a real login again. */
  async renew(): Promise<string> {
    const client = await this.newClient();
    const { CacheLookupPolicy } = await import('@azure/msal-browser');
    const result = await client.acquireTokenSilent({
      scopes: SCOPES,
      account: client.getActiveAccount() ?? undefined,
      cacheLookupPolicy: CacheLookupPolicy.RefreshToken, // the API refused the old token, so do not reuse it
    });
    return result.accessToken;
  }

  /** Forget the login in this app. The browser stays logged in to Microsoft itself. */
  async forget(): Promise<void> {
    await (await this.newClient()).clearCache();
  }
}
