import { authInterceptor } from './auth.interceptor';
import { errorInterceptor } from './error.interceptor';
import { retryInterceptor } from './retry.interceptor';

/**
 * The order matters. A request goes through them top to bottom, the answer comes back bottom to top.
 * errorInterceptor is first, so it sees a failure LAST: retry still gets the raw status, and only the
 * final failure becomes an AppError.
 */
export const apiInterceptors = [errorInterceptor, authInterceptor, retryInterceptor];
