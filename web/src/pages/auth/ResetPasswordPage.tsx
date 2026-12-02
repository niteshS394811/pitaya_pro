import { useState, type FormEvent } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { authApi } from '../../api/endpoints';
import { AuthShell } from '../../components/Layout';
import { Button, ErrorBanner, TextField, useFeedback } from '../../components/ui';
import { useForm } from '../../lib/useForm';
import { v } from '../../lib/validators';

export function ResetPasswordPage() {
  const navigate = useNavigate();
  const { toast } = useFeedback();
  const [params] = useSearchParams();
  const [loading, setLoading] = useState(false);
  const [resending, setResending] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const form = useForm(
    { email: params.get('email') ?? '', code: '', newPassword: '', confirmNewPassword: '' },
    (vals) => ({
      email: [v.email],
      code: [v.resetCode],
      newPassword: [v.password],
      confirmNewPassword: [v.confirm(vals.newPassword)],
    }),
  );

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setLoading(true);
    setError(null);
    try {
      await authApi.resetPassword({
        email: form.values.email.trim(),
        code: form.values.code.trim(),
        newPassword: form.values.newPassword,
        confirmNewPassword: form.values.confirmNewPassword,
      });
      navigate('/login', { state: { notice: 'Password reset. Please log in with your new password.' } });
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reset the password.');
      setLoading(false);
    }
  }

  async function resend() {
    if (v.email(form.values.email)) {
      setError('Enter your email first.');
      return;
    }
    setResending(true);
    setError(null);
    try {
      await authApi.forgotPassword(form.values.email.trim());
      toast('A new code has been sent.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not resend the code.');
    } finally {
      setResending(false);
    }
  }

  return (
    <AuthShell title="Reset password" subtitle="Enter the 6-digit code we emailed you." backTo="/forgot-password">
      <form onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <TextField label="Email" type="email" maxLength={256} autoComplete="email" {...form.field('email')} />
        <TextField label="6-digit code" inputMode="numeric" maxLength={6} autoComplete="one-time-code" {...form.field('code')} />
        <TextField label="New password" type="password" autoComplete="new-password" {...form.field('newPassword')} />
        <TextField label="Confirm new password" type="password" autoComplete="new-password" {...form.field('confirmNewPassword')} />
        <Button type="submit" block loading={loading}>
          Reset password
        </Button>
        <Button type="button" variant="text" block loading={resending} onClick={resend}>
          Resend code
        </Button>
      </form>
    </AuthShell>
  );
}
