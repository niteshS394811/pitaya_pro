import { useState, type FormEvent } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { useAuth } from '../../auth/AuthContext';
import { AuthShell } from '../../components/Layout';
import { Button, ErrorBanner, TextField } from '../../components/ui';
import { useForm } from '../../lib/useForm';
import { v } from '../../lib/validators';

export function LoginPage() {
  const { login } = useAuth();
  const location = useLocation();
  const notice = (location.state as { notice?: string } | null)?.notice;
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const form = useForm({ email: '', password: '' }, () => ({
    email: [v.email],
    password: [v.required('Enter your password')],
  }));

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setLoading(true);
    setError(null);
    try {
      await login(form.values.email.trim(), form.values.password);
      // The router redirects once the auth status flips.
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Login failed.');
      setLoading(false);
    }
  }

  return (
    <AuthShell title="Pitaya Pro" subtitle="Sign in to manage your farms">
      {notice && <div className="success-banner">{notice}</div>}
      <form onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <TextField label="Email" type="email" autoComplete="email" {...form.field('email')} />
        <TextField label="Password" type="password" autoComplete="current-password" {...form.field('password')} />
        <div className="right">
          <Link to="/forgot-password" className="link">
            Forgot password?
          </Link>
        </div>
        <Button type="submit" block loading={loading}>
          Log in
        </Button>
      </form>
      <p className="muted center auth-switch">
        Don&apos;t have an account? <Link to="/register" className="link">Register</Link>
      </p>
    </AuthShell>
  );
}
