import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { App } from './app';

describe('App', () => {
  it('renders the quotes list', async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideZonelessChangeDetection(), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('app-quotes-list h1')?.textContent).toBe('Quotes');
  });

  it('clicking "View" on a list item opens it in the detail panel', async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideZonelessChangeDetection(), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(App);
    const el = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();

    http.expectOne((r) => r.url === '/api/quotes').flush([{ id: 7, author: 'Seneca', text: 'Luck is preparation.' }]);
    await fixture.whenStable();

    [...el.querySelectorAll('button')].find((b) => b.textContent?.includes('View #7'))?.click();
    await fixture.whenStable();

    http.expectOne('/api/quotes/7').flush({ id: 7, author: 'Seneca', text: 'Luck is preparation.' });
    await fixture.whenStable();

    expect(el.querySelector('app-quote-detail blockquote')?.textContent).toContain('Luck is preparation.');
  });
});
