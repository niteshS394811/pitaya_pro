import { useState, type ChangeEvent } from 'react';
import { runValidators, type Validator } from './validators';

type Values<K extends string> = Record<K, string>;

/**
 * Small controlled-form helper. Errors show once a field has been touched or the form was submitted,
 * like the mobile forms' AutovalidateMode.onUserInteraction.
 */
export function useForm<K extends string>(initial: Values<K>, rules: (values: Values<K>) => Partial<Record<K, Validator[]>>) {
  const [values, setValues] = useState<Values<K>>(initial);
  const [touched, setTouched] = useState<Partial<Record<K, boolean>>>({});
  const [submitted, setSubmitted] = useState(false);

  const errorsFor = (vals: Values<K>) => {
    const r = rules(vals);
    const errors: Partial<Record<K, string>> = {};
    (Object.keys(r) as K[]).forEach((key) => {
      const error = runValidators(vals[key] ?? '', r[key] ?? []);
      if (error) errors[key] = error;
    });
    return errors;
  };

  const allErrors = errorsFor(values);

  const field = (key: K) => ({
    name: key,
    value: values[key],
    error: submitted || touched[key] ? allErrors[key] : undefined,
    onChange: (e: ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) => {
      const next = e.target.value;
      setValues((prev) => ({ ...prev, [key]: next }));
    },
    onBlur: () => setTouched((prev) => ({ ...prev, [key]: true })),
  });

  return {
    values,
    setValue: (key: K, value: string) => setValues((prev) => ({ ...prev, [key]: value })),
    reset: (next: Values<K>) => {
      setValues(next);
      setTouched({});
      setSubmitted(false);
    },
    field,
    /** Marks the form submitted and returns true when there are no errors. */
    validate: () => {
      setSubmitted(true);
      return Object.keys(allErrors).length === 0;
    },
  };
}
