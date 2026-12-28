import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

/** The two buttons at the top of the add-quote pages: the same form, built two ways. */
@Component({
  selector: 'app-form-switch',
  imports: [RouterLink, RouterLinkActive],
  template: `
    <nav aria-label="Form type">
      <a class="button" routerLink="/quotes/new" routerLinkActive ariaCurrentWhenActive="page">Reactive form</a>
      <a class="button" routerLink="/quotes/new-signal" routerLinkActive ariaCurrentWhenActive="page">Signal form</a>
    </nav>
  `,
  styles: `
    nav { display: flex; gap: var(--space-100); margin-bottom: var(--space-200); }
    a[aria-current='page'] { background: var(--color-text); color: var(--color-surface); }
  `,
})
export class FormSwitch {}
