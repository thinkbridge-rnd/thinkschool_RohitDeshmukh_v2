import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';

import { NewQuote, Quote, QuotePage } from './quote.model';

@Injectable({ providedIn: 'root' })
export class QuotesService {
  // inject() instead of constructor injection: works in field initialisers and keeps the class free of boilerplate.
  private readonly http = inject(HttpClient);

  /** GET /api/quotes?page=N&size=N -> Quote[], and the number of all quotes in the X-Total-Count header. */
  getQuotes(page: number, size: number): Observable<QuotePage> {
    const params = new HttpParams().set('page', page).set('size', size);
    return this.http.get<Quote[]>('/api/quotes', { params, observe: 'response' }).pipe(
      map((response) => {
        const total = response.headers.get('X-Total-Count');
        return { quotes: response.body ?? [], total: total === null ? null : Number(total) };
      }),
    );
  }

  /** GET /api/quotes/{id} -> Quote. The API answers 404 with an empty body when the id does not exist. */
  getQuote(id: number): Observable<Quote> {
    return this.http.get<Quote>(`/api/quotes/${id}`);
  }

  /** POST /api/quotes. Needs a token with the quotes.write scope. 201 with the new quote, or 400 with field errors. */
  createQuote(quote: NewQuote): Observable<Quote> {
    return this.http.post<Quote>('/api/quotes', quote); // authInterceptor adds the token
  }

  /** DELETE /api/quotes/{id}. 204, or 403 when somebody else added the quote. */
  deleteQuote(id: number): Observable<void> {
    return this.http.delete<void>(`/api/quotes/${id}`);
  }
}
