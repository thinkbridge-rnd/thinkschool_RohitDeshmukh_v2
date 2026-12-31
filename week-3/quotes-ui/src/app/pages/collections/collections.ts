import { Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { Collection, NAME_MAX_LENGTH, NAME_MIN_LENGTH } from '../../collection.model';
import { CollectionsService } from '../../collections.service';
import { ConfirmButton } from '../../confirm-button/confirm-button';
import { FailedAction } from '../../failed-action.service';
import { NoticeService } from '../../notice.service';

/** /collections : the logged-in user's collections, and a small form to make one. */
@Component({
  selector: 'app-collections-page',
  imports: [ReactiveFormsModule, RouterLink, ConfirmButton],
  templateUrl: './collections.html',
  styleUrl: './collections.css',
})
export class CollectionsPage {
  private readonly api = inject(CollectionsService);
  private readonly failed = inject(FailedAction);
  private readonly notice = inject(NoticeService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly nameField = viewChild.required<ElementRef<HTMLInputElement>>('nameField');

  protected readonly min = NAME_MIN_LENGTH;
  protected readonly max = NAME_MAX_LENGTH;

  /** null until the first answer arrives. */
  protected readonly collections = signal<readonly Collection[] | null>(null);
  protected readonly error = signal('');
  protected readonly saving = signal(false);
  protected readonly showNameError = signal(false);
  protected readonly name = new FormControl('', { nonNullable: true });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.error.set('');
    this.api
      .getMine()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (mine) => this.collections.set(mine), error: (error: unknown) => this.fail(error) });
  }

  protected create(): void {
    if (this.saving()) return;
    const name = this.name.value.trim();
    this.showNameError.set(name.length < this.min || name.length > this.max);
    if (this.showNameError()) {
      this.nameField().nativeElement.focus();
      return;
    }

    this.saving.set(true);
    this.api
      .create(name)
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.name.reset();
          this.notice.show(`Collection ${name} created.`);
          this.load();
        },
        error: (error: unknown) => this.fail(error),
      });
  }

  protected delete(collection: Collection): void {
    this.api
      .delete(collection.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.notice.show(`Collection ${collection.name} deleted.`);
          this.load();
        },
        error: (error: unknown) => this.fail(error),
      });
  }

  private fail(error: unknown): void {
    this.error.set(this.failed.explain(error, 'Your account is not allowed to change collections.'));
  }
}
