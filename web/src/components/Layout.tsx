import { ArrowLeft, Leaf, LogOut } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { onSlowRequests } from '../api/client';
import { useAuth } from '../auth/AuthContext';
import { IconButton } from './ui';

/** Render's free tier sleeps; the first request after a while can take up to a minute. */
function WakeUpNotice() {
  const [slow, setSlow] = useState(false);
  useEffect(() => onSlowRequests(setSlow), []);
  if (!slow) return null;
  return <div className="wake-notice">Waking up the server… the first request can take up to a minute.</div>;
}

/** The green app bar from the mobile app, plus page content. */
export function Page({
  title,
  subtitle,
  backTo,
  actions,
  children,
  fab,
}: {
  title: string;
  subtitle?: string;
  backTo?: string;
  actions?: ReactNode;
  children: ReactNode;
  fab?: ReactNode;
}) {
  const { logout } = useAuth();
  const navigate = useNavigate();

  useEffect(() => {
    document.title = title ? `${title} · Pitaya Pro` : 'Pitaya Pro';
  }, [title]);

  return (
    <div className="page">
      <header className="app-bar">
        <div className="app-bar-inner">
          {backTo ? (
            <IconButton label="Back" tone="light" onClick={() => navigate(backTo)}>
              <ArrowLeft size={22} />
            </IconButton>
          ) : (
            <Link to="/farms" className="brand" aria-label="Pitaya Pro home">
              <Leaf size={22} />
            </Link>
          )}
          <div className="app-bar-title">
            <h1>{title}</h1>
            {subtitle && <p>{subtitle}</p>}
          </div>
          <div className="app-bar-actions">
            {actions}
            <IconButton label="Log out" tone="light" onClick={() => void logout()}>
              <LogOut size={20} />
            </IconButton>
          </div>
        </div>
      </header>
      <WakeUpNotice />
      <main className="content">{children}</main>
      {fab && <div className="fab-wrap">{fab}</div>}
    </div>
  );
}

/** Centered card layout for the auth screens. */
export function AuthShell({ title, subtitle, children, backTo }: { title: string; subtitle?: string; children: ReactNode; backTo?: string }) {
  const navigate = useNavigate();
  useEffect(() => {
    document.title = `${title} · Pitaya Pro`;
  }, [title]);

  return (
    <div className="auth-page">
      <WakeUpNotice />
      <div className="auth-card">
        {backTo && (
          <button className="auth-back" onClick={() => navigate(backTo)}>
            <ArrowLeft size={18} /> Back
          </button>
        )}
        <div className="auth-logo">
          <Leaf size={44} />
        </div>
        <h1>{title}</h1>
        {subtitle && <p className="muted center">{subtitle}</p>}
        {children}
      </div>
    </div>
  );
}
