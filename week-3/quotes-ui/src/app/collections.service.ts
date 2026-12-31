import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Collection } from './collection.model';
import { Quote } from './quote.model';

/** Every collection call the API has. authInterceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class CollectionsService {
  private readonly http = inject(HttpClient);

  /** The logged-in user's own collections, by name. */
  getMine(): Observable<Collection[]> {
    return this.http.get<Collection[]>('/api/collections');
  }

  /** Anyone may read a collection, also without a login. */
  get(id: string): Observable<Collection> {
    return this.http.get<Collection>(url(id));
  }

  /** The quotes in it, in the order they were added. */
  getQuotes(id: string): Observable<Quote[]> {
    return this.http.get<Quote[]>(`${url(id)}/quotes`);
  }

  create(name: string): Observable<Collection> {
    return this.http.post<Collection>('/api/collections', { name });
  }

  /** The three below: 403 when it is somebody else's collection. */
  delete(id: string): Observable<void> {
    return this.http.delete<void>(url(id));
  }

  /** 409 when the quote is already in it, or when it is full (50 quotes). */
  addQuote(id: string, quoteId: number): Observable<Collection> {
    return this.http.post<Collection>(`${url(id)}/items`, { quoteId });
  }

  removeQuote(id: string, quoteId: number): Observable<void> {
    return this.http.delete<void>(`${url(id)}/items/${quoteId}`);
  }
}

/** The id can come from the address bar, so it is encoded: it must stay one part of the path. */
const url = (id: string) => `/api/collections/${encodeURIComponent(id)}`;
