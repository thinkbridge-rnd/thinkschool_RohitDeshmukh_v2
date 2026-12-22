import { Injectable, signal } from '@angular/core';

/**
 * A one-line message that survives a change of page ("Quote added.", "You are logged out.").
 * The app shell shows it in a live region that is always in the DOM, so screen readers announce it.
 */
@Injectable({ providedIn: 'root' })
export class NoticeService {
  private readonly current = signal('');
  readonly message = this.current.asReadonly();

  show(message: string): void {
    this.current.set(message);
  }

  clear(): void {
    this.current.set('');
  }
}
