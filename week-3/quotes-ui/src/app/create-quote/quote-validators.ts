import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

// The built-in Validators.required and Validators.maxLength look at the raw value. The API trims first
// (Quote.Create), so "   " is blank there and padding does not count towards the limit. These do the same.

export function requiredText(control: AbstractControl<string>): ValidationErrors | null {
  return control.value.trim() === '' ? { required: true } : null;
}

export function maxTrimmedLength(max: number): ValidatorFn {
  return (control: AbstractControl<string>): ValidationErrors | null => {
    const length = control.value.trim().length;
    return length > max ? { maxLength: { max, length } } : null;
  };
}
