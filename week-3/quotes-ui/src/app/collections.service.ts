import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Collection } from './collection.model';
import { Quote } from './quote.model';

/** All collection calls. authInterceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class CollectionsService {
  private readonly http = inject(HttpClient);

  /** Only my own, by name. */
  getMine(): Observable<Collection[]> {
    return this.http.get<Collection[]>('/api/collections');
  }

  /** No login needed. */
  get(id: string): Observable<Collection> {
    return this.http.get<Collection>(url(id));
  }

  getQuotes(id: string): Observable<Quote[]> {
    return this.http.get<Quote[]>(`${url(id)}/quotes`);
  }

  create(name: string): Observable<Collection> {
    return this.http.post<Collection>('/api/collections', { name });
  }

  /** The three below: 403 when it is not yours. */
  delete(id: string): Observable<void> {
    return this.http.delete<void>(url(id));
  }

  /** 409: already in it, or full (50 quotes). */
  addQuote(id: string, quoteId: number): Observable<Collection> {
    return this.http.post<Collection>(`${url(id)}/items`, { quoteId });
  }

  removeQuote(id: string, quoteId: number): Observable<void> {
    return this.http.delete<void>(`${url(id)}/items/${quoteId}`);
  }
}

/** The id can come from the address bar, so encode it. */
const url = (id: string) => `/api/collections/${encodeURIComponent(id)}`;
