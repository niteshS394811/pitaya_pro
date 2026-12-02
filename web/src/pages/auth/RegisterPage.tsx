import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { authApi } from '../../api/endpoints';
import { AuthShell } from '../../components/Layout';
import { Button, ErrorBanner, TextField } from '../../components/ui';
import { useForm } from '../../lib/useForm';
import { v } from '../../lib/validators';

export function RegisterPage() {
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const form = useForm(
    { firstName: '', lastName: '', email: '', phoneNumber: '', password: '', confirmPassword: '' },
    (vals) => ({
      firstName: [v.required('Enter your first name'), v.maxLength(100, 'First name')],
      lastName: [v.required('Enter your last name'), v.maxLength(100, 'Last name')],
      email: [v.email],
      phoneNumber: [v.optionalPhone],
      password: [v.password],
      confirmPassword: [v.confirm(vals.password)],
    }),
  );

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setLoading(true);
    setError(null);
    const { firstName, lastName, email, phoneNumber, password, confirmPassword } = form.values;
    try {
      await authApi.register({
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        email: email.trim(),
        password,
        confirmPassword,
        ...(phoneNumber.trim() ? { phoneNumber: phoneNumber.trim() } : {}),
      });
      navigate('/login', { state: { notice: 'Account created. Please log in.' } });
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Registration failed.');
      setLoading(false);
    }
  }

  return (
    <AuthShell title="Create account" backTo="/login">
      <form onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <div className="grid-2">
          <TextField label="First name" maxLength={100} autoComplete="given-name" {...form.field('firstName')} />
          <TextField label="Last name" maxLength={100} autoComplete="family-name" {...form.field('lastName')} />
        </div>
        <TextField label="Email" type="email" maxLength={256} autoComplete="email" {...form.field('email')} />
        <TextField label="Phone number (optional)" type="tel" maxLength={30} autoComplete="tel" {...form.field('phoneNumber')} />
        <TextField label="Password" type="password" autoComplete="new-password" {...form.field('password')} />
        <TextField label="Confirm password" type="password" autoComplete="new-password" {...form.field('confirmPassword')} />
        <Button type="submit" block loading={loading}>
          Create account
        </Button>
      </form>
      <p className="muted center auth-switch">
        Already have an account? <Link to="/login" className="link">Log in</Link>
      </p>
    </AuthShell>
  );
}
