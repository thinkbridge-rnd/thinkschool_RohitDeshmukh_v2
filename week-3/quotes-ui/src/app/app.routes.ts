import { Routes } from '@angular/router';

import { signedInGuard, signedOutGuard } from './auth.guard';
import { AddQuotePage } from './pages/add-quote/add-quote';
import { AddQuoteSignalPage } from './pages/add-quote-signal/add-quote-signal';
import { HomePage } from './pages/home/home';
import { LoginPage } from './pages/login/login';
import { QuotePage } from './pages/quote/quote';

export const routes: Routes = [
  { path: '', component: HomePage },
  { path: 'login', component: LoginPage, canActivate: [signedOutGuard], title: 'Log in' },
  { path: 'quotes/new', component: AddQuotePage, canActivate: [signedInGuard], title: 'Add a quote' },
  { path: 'quotes/new-signal', component: AddQuoteSignalPage, canActivate: [signedInGuard], title: 'Add a quote (Signal Forms)' },
  { path: 'quotes/:id', component: QuotePage, title: 'Quote' }, // after quotes/new, or 'new' would be read as an id
  { path: '**', redirectTo: '' },
];
