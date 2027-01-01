import { HttpTestingController, TestRequest } from '@angular/common/http/testing';

import { RETRIES } from './retry.interceptor';

/** Answer a GET the same way until the retry interceptor gives up. Use with RETRY_DELAY_MS set to 0. */
export async function failEveryAttempt(http: HttpTestingController, url: string, fail: (request: TestRequest) => void): Promise<void> {
  for (let attempt = 0; attempt <= RETRIES; attempt++) {
    fail(http.expectOne((request) => request.urlWithParams === url));
    await new Promise((resolve) => setTimeout(resolve, 5));
  }
}
