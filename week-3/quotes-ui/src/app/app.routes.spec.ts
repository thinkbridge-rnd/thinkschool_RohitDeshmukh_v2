import { describe, expect, it } from 'vitest';

import { routes } from './app.routes';

describe('routes', () => {
  it('loads every page except home only when it is opened', async () => {
    const lazy = routes.filter((route) => route.loadComponent);
    expect(lazy.map((route) => route.path)).toEqual(['login', 'quotes/new', 'quotes/new-signal', 'quotes/:id', 'collections', 'collections/:id']);
    for (const route of lazy) expect(await route.loadComponent!()).toBeTypeOf('function');
  });
});
