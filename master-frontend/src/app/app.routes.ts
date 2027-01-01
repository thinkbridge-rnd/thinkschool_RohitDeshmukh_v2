import { Routes } from '@angular/router';

import { signedInGuard, signedOutGuard } from './auth.guard';
import { HomePage } from './pages/home/home';

// HomePage is the first screen, so it is in the main bundle. Every other page is downloaded when first opened.
// Guards run before the download: a logged-out visitor never fetches the add-quote code through these routes.
export const routes: Routes = [
  { path: '', component: HomePage },
  {
    path: 'login',
    loadComponent: () => import('./pages/login/login').then((m) => m.LoginPage),
    canActivate: [signedOutGuard],
    title: 'Log in',
  },
  {
    path: 'quotes/new',
    loadComponent: () => import('./pages/add-quote/add-quote').then((m) => m.AddQuotePage),
    canActivate: [signedInGuard],
    title: 'Add a quote',
  },
  {
    path: 'quotes/new-signal',
    loadComponent: () => import('./pages/add-quote-signal/add-quote-signal').then((m) => m.AddQuoteSignalPage),
    canActivate: [signedInGuard],
    title: 'Add a quote (Signal Forms)',
  },
  {
    path: 'quotes/:id', // after quotes/new, or 'new' would be read as an id
    loadComponent: () => import('./pages/quote/quote').then((m) => m.QuotePage),
    title: 'Quote',
  },
  {
    path: 'collections',
    loadComponent: () => import('./pages/collections/collections').then((m) => m.CollectionsPage),
    canActivate: [signedInGuard],
    title: 'My collections',
  },
  {
    path: 'collections/:id', // no guard: the API lets anyone read a collection
    loadComponent: () => import('./pages/collection/collection').then((m) => m.CollectionPage),
    title: 'Collection',
  },
  { path: '**', redirectTo: '' },
];
