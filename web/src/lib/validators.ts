// Mirrors mobile/pitaya_pro/lib/core/validation/validators.dart: every rule matches a backend constraint.
export type Validator = (value: string) => string | null;

const emailPattern = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;
const passwordPattern = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$/;
const phonePattern = /^[0-9+\-()\s]+$/;

export const v = {
  required: (message: string): Validator => (value) => (value.trim() ? null : message),

  maxLength: (max: number, label: string): Validator => (value) =>
    value.trim().length > max ? `${label} must be ${max} characters or fewer` : null,

  email: (value: string) => {
    const t = value.trim();
    if (!t) return 'Enter your email';
    if (t.length > 256) return 'Email must be 256 characters or fewer';
    return emailPattern.test(t) ? null : 'Enter a valid email';
  },

  password: (value: string) => {
    if (!value) return 'Enter a password';
    if (value.length < 8) return 'At least 8 characters';
    if (value.length > 100) return 'Password must be 100 characters or fewer';
    return passwordPattern.test(value) ? null : 'Needs an uppercase letter, a lowercase letter and a digit';
  },

  confirm: (original: string): Validator => (value) => {
    if (!value) return 'Confirm your password';
    return value === original ? null : 'Passwords do not match';
  },

  optionalPhone: (value: string) => {
    const t = value.trim();
    if (!t) return null;
    if (t.length > 30) return 'Phone number must be 30 characters or fewer';
    return phonePattern.test(t) ? null : 'Enter a valid phone number';
  },

  resetCode: (value: string) => (/^\d{6}$/.test(value.trim()) ? null : 'Enter the 6-digit code'),

  optionalRange: (min: number, max: number, label: string): Validator => (value) => {
    const t = value.trim();
    if (!t) return null;
    const n = Number(t);
    if (Number.isNaN(n)) return 'Enter a number';
    return n < min || n > max ? `${label} must be between ${min} and ${max}` : null;
  },

  optionalInt: (min: number, label: string): Validator => (value) => {
    const t = value.trim();
    if (!t) return null;
    const n = Number(t);
    if (!Number.isInteger(n)) return 'Enter a whole number';
    return n < min ? `${label} must be ${min} or more` : null;
  },

  /** Once one of latitude/longitude is filled, the other is required too (same UX rule as mobile). */
  pairedWith: (paired: string, pairedLabel: string, label: string): Validator => (value) =>
    value.trim() && !paired.trim() ? `${pairedLabel} is required when ${label} is set` : null,
};

export function runValidators(value: string, validators: Validator[]): string | null {
  for (const validate of validators) {
    const error = validate(value);
    if (error) return error;
  }
  return null;
}

/** Trimmed text, or null when blank. */
export const textOrNull = (value: string) => (value.trim() ? value.trim() : null);
/** Number, or null when blank. */
export const numberOrNull = (value: string) => (value.trim() ? Number(value.trim()) : null);
/** For filling a form from an existing record. */
export const str = (value: string | number | null | undefined) => (value === null || value === undefined ? '' : String(value));
