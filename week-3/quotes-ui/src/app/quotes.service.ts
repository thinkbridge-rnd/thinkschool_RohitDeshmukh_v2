import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { AuthService } from './auth.service';
import { NewQuote, Quote } from './quote.model';

@Injectable({ providedIn: 'root' })
export class QuotesService {
  // inject() instead of constructor injection: works in field initialisers and keeps the class free of boilerplate.
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);

  /** GET /api/quotes?page=N&size=N -> Quote[]. Cancelling the subscription cancels the HTTP request. */
  getQuotes(page: number, size: number): Observable<Quote[]> {
    const params = new HttpParams().set('page', page).set('size', size);
    return this.http.get<Quote[]>('/api/quotes', { params });
  }

  /** GET /api/quotes/{id} -> Quote. The API answers 404 with an empty body when the id does not exist. */
  getQuote(id: number): Observable<Quote> {
    return this.http.get<Quote>(`/api/quotes/${id}`);
  }

  /** POST /api/quotes. Needs a token with the quotes.write scope. 201 with the new quote, or 400 with field errors. */
  createQuote(quote: NewQuote): Observable<Quote> {
    // The header is added here by hand; an interceptor takes this over on Day 15.
    return this.http.post<Quote>('/api/quotes', quote, { headers: { Authorization: `Bearer ${this.auth.token()}` } });
  }
}
