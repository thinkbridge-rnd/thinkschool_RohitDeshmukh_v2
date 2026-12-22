import { Injectable, signal } from '@angular/core';

/** Where you are in the list. It outlives the list page, so coming back from a quote does not jump to page 1. */
@Injectable({ providedIn: 'root' })
export class ListPosition {
  readonly page = signal(1);
  readonly size = signal(5);
}
