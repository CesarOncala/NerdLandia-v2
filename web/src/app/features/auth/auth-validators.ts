import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/** Contract rule: at least 8 characters, one letter and one number. */
export const passwordRule: ValidatorFn = (
  control: AbstractControl<string>,
): ValidationErrors | null => {
  const value = control.value ?? '';
  if (!value) return null;
  const errors: ValidationErrors = {};
  if (value.length < 8) errors['passwordLength'] = true;
  if (!/[A-Za-z]/.test(value)) errors['passwordLetter'] = true;
  if (!/\d/.test(value)) errors['passwordNumber'] = true;
  return Object.keys(errors).length ? errors : null;
};

/** Group validator: `confirmPassword` must equal `password`. */
export const passwordsMatch: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const password = group.get('password')?.value as string | undefined;
  const confirm = group.get('confirmPassword');
  if (!confirm) return null;
  const mismatch = !!confirm.value && confirm.value !== password;
  const { mismatch: _previous, ...others } = confirm.errors ?? {};
  if (mismatch) confirm.setErrors({ ...others, mismatch: true });
  else confirm.setErrors(Object.keys(others).length ? others : null);
  return null;
};

/** Only follow same-app relative redirects ("/listas"), never absolute or protocol-relative URLs. */
export function safeRedirect(target: string | null | undefined): string {
  if (!target || !target.startsWith('/') || target.startsWith('//') || target.startsWith('/\\'))
    return '/';
  if (target.startsWith('/entrar') || target.startsWith('/cadastrar')) return '/';
  return target;
}
