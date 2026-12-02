import { useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { authApi } from '../../api/endpoints';
import { AuthShell } from '../../components/Layout';
import { Button, ErrorBanner, TextField } from '../../components/ui';
import { useForm } from '../../lib/useForm';
import { v } from '../../lib/validators';

export function ForgotPasswordPage() {
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const form = useForm({ email: '' }, () => ({ email: [v.email] }));

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setLoading(true);
    setError(null);
    const email = form.values.email.trim();
    try {
      await authApi.forgotPassword(email);
      navigate(`/reset-password?email=${encodeURIComponent(email)}`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not send the code.');
      setLoading(false);
    }
  }

  return (
    <AuthShell title="Forgot password" subtitle="We'll email you a 6-digit code to reset it." backTo="/login">
      <form onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <TextField label="Email" type="email" maxLength={256} autoComplete="email" {...form.field('email')} />
        <Button type="submit" block loading={loading}>
          Send code
        </Button>
      </form>
    </AuthShell>
  );
}
