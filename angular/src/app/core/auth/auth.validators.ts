import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export const USERNAME_PATTERN = /^\S{8,50}$/;
export const PASSWORD_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@\-.])[A-Za-z\d@\-.]{8,16}$/;
export const ALLOWED_PASSWORD_CHARS_PATTERN = /^[A-Za-z\d@\-.]*$/;

export function usernameValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = (control.value ?? '') as string;
    if (!value) {
      return null;
    }

    if (/\s/.test(value)) {
      return { usernameWhitespace: true };
    }

    if (value.length < 8) {
      return { usernameMinLength: true };
    }

    if (value.length > 50) {
      return { usernameMaxLength: true };
    }

    return USERNAME_PATTERN.test(value) ? null : { usernameInvalid: true };
  };
}

export function strictPasswordValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = (control.value ?? '') as string;
    if (!value) {
      return null;
    }

    const errors: ValidationErrors = {};

    if (value.length < 8 || value.length > 16) {
      errors['passwordLength'] = true;
    }
    if (!/[A-Z]/.test(value)) {
      errors['passwordUppercase'] = true;
    }
    if (!/[a-z]/.test(value)) {
      errors['passwordLowercase'] = true;
    }
    if (!/\d/.test(value)) {
      errors['passwordDigit'] = true;
    }
    if (!/[@\-.]/.test(value)) {
      errors['passwordSymbol'] = true;
    }
    if (!ALLOWED_PASSWORD_CHARS_PATTERN.test(value)) {
      errors['passwordInvalidChars'] = true;
    }

    return Object.keys(errors).length > 0 ? errors : null;
  };
}

export function passwordsMatchValidator(
  passwordControlName: string,
  confirmControlName: string
): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const password = group.get(passwordControlName)?.value;
    const confirm = group.get(confirmControlName)?.value;

    if (!password || !confirm) {
      return null;
    }

    return password === confirm ? null : { passwordMismatch: true };
  };
}

export interface PasswordRuleState {
  length: boolean;
  uppercase: boolean;
  lowercase: boolean;
  digit: boolean;
  requiredSymbol: boolean;
  onlyAllowedChars: boolean;
}

export function evaluatePasswordRules(value: string): PasswordRuleState {
  return {
    length: value.length >= 8 && value.length <= 16,
    uppercase: /[A-Z]/.test(value),
    lowercase: /[a-z]/.test(value),
    digit: /\d/.test(value),
    requiredSymbol: /[@\-.]/.test(value),
    onlyAllowedChars: value.length > 0 && ALLOWED_PASSWORD_CHARS_PATTERN.test(value),
  };
}
