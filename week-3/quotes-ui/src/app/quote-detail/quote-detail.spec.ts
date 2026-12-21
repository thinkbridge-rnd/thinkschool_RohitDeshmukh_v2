import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Quote } from '../quote.model';
import { QuoteDetail } from './quote-detail';

const quote = (id: number, text: string, author = 'Ada'): Quote => ({ id, author, text });

describe('QuoteDetail', () => {
  let fixture: ComponentFixture<QuoteDetail>;
  let http: HttpTestingController;
  let el: HTMLElement;

  const text = () => el.textContent ?? '';
  /** Pretend the parent chose a quote (or null for "none"), then let Angular react. */
  const choose = async (id: number | null) => {
    fixture.componentRef.setInput('id', id);
    await fixture.whenStable();
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [QuoteDetail],
      providers: [provideZonelessChangeDetection(), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(QuoteDetail);
    el = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('asks the user to pick a quote and makes no request while nothing is chosen (idle)', () => {
    expect(text()).toContain('Select a quote');
    http.expectNone(() => true);
  });

  it('shows loading, then the quote', async () => {
    await choose(2);
    expect(el.querySelector('[role="status"]')?.textContent).toContain('Loading');

    http.expectOne('/api/quotes/2').flush(quote(2, 'Memory of the living.', 'Cicero'));
    await fixture.whenStable();

    expect(text()).toContain('Memory of the living.');
    expect(text()).toContain('Cicero');
    expect(el.querySelector('[role="status"]')).toBeNull();
  });

  it('shows a clear message for 404 (quote does not exist)', async () => {
    await choose(9999);
    http.expectOne('/api/quotes/9999').flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('does not exist');
  });

  it('shows an error for a 500', async () => {
    await choose(1);
    http.expectOne('/api/quotes/1').flush(null, { status: 500, statusText: 'Server Error' });
    await fixture.whenStable();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('HTTP 500');
  });

  it('"Try again" refetches the same quote after an error', async () => {
    await choose(3);
    http.expectOne('/api/quotes/3').flush(null, { status: 500, statusText: 'Server Error' });
    await fixture.whenStable();

    [...el.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Try again')?.click();
    await fixture.whenStable();
    http.expectOne('/api/quotes/3').flush(quote(3, 'Second time lucky.'));
    await fixture.whenStable();

    expect(text()).toContain('Second time lucky.');
  });

  it('shows an error when the API cannot be reached', async () => {
    await choose(1);
    http.expectOne('/api/quotes/1').error(new ProgressEvent('error'), { status: 0 });
    await fixture.whenStable();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Cannot reach the API');
  });

  it('stale-response race: choosing quote 3 cancels the request for quote 2', async () => {
    await choose(2);
    const slow = http.expectOne('/api/quotes/2'); // never answered yet

    await choose(3);
    expect(slow.cancelled).toBe(true); // switchMap unsubscribed from the old request
    http.expectOne('/api/quotes/3').flush(quote(3, 'Newest choice.'));
    await fixture.whenStable();

    expect(text()).toContain('Newest choice.');
  });

  it('goes back to the idle message when the choice is cleared', async () => {
    await choose(2);
    http.expectOne('/api/quotes/2').flush(quote(2, 'Hello.'));
    await choose(null);

    expect(text()).toContain('Select a quote');
    expect(text()).not.toContain('Hello.');
  });
});
