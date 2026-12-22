import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, Injector, afterNextRender, inject, output, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { finalize } from 'rxjs';

import { AuthService } from '../auth.service';
import { requiredText } from '../create-quote/quote-validators';

/** The login form. The login page decides where to go afterwards. */
@Component({
  selector: 'app-sign-in',
  imports: [ReactiveFormsModule],
  templateUrl: './sign-in.html',
})
export class SignIn {
  private readonly auth = inject(AuthService);
  private readonly injector = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);

  readonly signedIn = output<void>();

  private readonly emailField = viewChild.required<ElementRef<HTMLInputElement>>('emailField');
  private readonly passwordField = viewChild.required<ElementRef<HTMLInputElement>>('passwordField');

  protected readonly form = new FormGroup({
    email: new FormControl('', { nonNullable: true, validators: [requiredText] }),
    password: new FormControl('', { nonNullable: true, validators: [requiredText] }),
  });
  protected readonly submitting = signal(false);
  protected readonly error = signal('');

  constructor() {
    afterNextRender(() => this.emailField().nativeElement.focus());
  }

  protected showError(name: 'email' | 'password'): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected submit(): void {
    if (this.submitting()) return;
    this.error.set('');

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      const target = this.form.controls.email.invalid ? this.emailField : this.passwordField;
      afterNextRender(() => target().nativeElement.focus(), { injector: this.injector });
      return;
    }

    this.submitting.set(true);
    const { email, password } = this.form.getRawValue();
    this.auth
      .login(email.trim(), password)
      .pipe(
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => this.signedIn.emit(),
        error: (error: HttpErrorResponse) => {
          this.error.set(
            error.status === 401
              ? 'Wrong email or password.'
              : error.status === 0
                ? 'Cannot reach the API. Check that it is running.'
                : `Login failed (HTTP ${error.status}).`,
          );
        },
      });
  }
}
