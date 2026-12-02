import { AlertCircle, CloudOff, Loader2, X } from 'lucide-react';
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useRef,
  useState,
  type ButtonHTMLAttributes,
  type InputHTMLAttributes,
  type ReactNode,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
} from 'react';

// ---------- Buttons ----------

type ButtonVariant = 'primary' | 'accent' | 'outline' | 'text' | 'danger';

export function Button({
  variant = 'primary',
  loading = false,
  block = false,
  icon,
  children,
  className = '',
  disabled,
  ...rest
}: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: ButtonVariant; loading?: boolean; block?: boolean; icon?: ReactNode }) {
  return (
    <button
      className={`btn btn-${variant}${block ? ' btn-block' : ''} ${className}`}
      disabled={disabled || loading}
      aria-busy={loading}
      {...rest}
    >
      {loading ? <Loader2 className="spin" size={18} aria-hidden /> : icon}
      {children && <span>{children}</span>}
    </button>
  );
}

export function IconButton({
  label,
  tone,
  children,
  className = '',
  ...rest
}: ButtonHTMLAttributes<HTMLButtonElement> & { label: string; tone?: 'danger' | 'primary' | 'info' | 'light' }) {
  return (
    <button className={`icon-btn${tone ? ` tone-${tone}` : ''} ${className}`} aria-label={label} title={label} {...rest}>
      {children}
    </button>
  );
}

// ---------- Fields ----------

interface FieldShell {
  label: string;
  error?: string;
  hint?: string;
}

function Field({ label, error, hint, htmlFor, children, counter }: FieldShell & { htmlFor: string; children: ReactNode; counter?: string }) {
  return (
    <div className={`field${error ? ' has-error' : ''}`}>
      <label htmlFor={htmlFor}>{label}</label>
      {children}
      {(error || hint || counter) && (
        <div className="field-foot">
          <span className={error ? 'field-error' : 'field-hint'}>{error ?? hint}</span>
          {counter && <span className="field-hint">{counter}</span>}
        </div>
      )}
    </div>
  );
}

export function TextField({ label, error, hint, maxLength, ...rest }: FieldShell & InputHTMLAttributes<HTMLInputElement>) {
  const id = `f-${rest.name ?? label.replace(/\W+/g, '-').toLowerCase()}`;
  const length = typeof rest.value === 'string' ? rest.value.length : 0;
  return (
    <Field label={label} error={error} hint={hint} htmlFor={id} counter={maxLength ? `${length}/${maxLength}` : undefined}>
      <input id={id} maxLength={maxLength} aria-invalid={!!error} {...rest} />
    </Field>
  );
}

export function TextArea({ label, error, hint, ...rest }: FieldShell & TextareaHTMLAttributes<HTMLTextAreaElement>) {
  const id = `f-${rest.name ?? label.replace(/\W+/g, '-').toLowerCase()}`;
  return (
    <Field label={label} error={error} hint={hint} htmlFor={id}>
      <textarea id={id} rows={3} aria-invalid={!!error} {...rest} />
    </Field>
  );
}

export function SelectField({
  label,
  error,
  hint,
  children,
  ...rest
}: FieldShell & SelectHTMLAttributes<HTMLSelectElement> & { children: ReactNode }) {
  const id = `f-${rest.name ?? label.replace(/\W+/g, '-').toLowerCase()}`;
  return (
    <Field label={label} error={error} hint={hint} htmlFor={id}>
      <select id={id} aria-invalid={!!error} {...rest}>
        {children}
      </select>
    </Field>
  );
}

/** A row of toggle chips for a short closed list (support type, severity, test type). */
export function ChipGroup<T extends string>({
  label,
  options,
  value,
  onChange,
  render = (o) => o,
  toneOf,
}: {
  label: string;
  options: readonly T[];
  value: T;
  onChange: (value: T) => void;
  render?: (option: T) => string;
  toneOf?: (option: T) => string;
}) {
  return (
    <div className="field">
      <span className="field-label">{label}</span>
      <div className="chips" role="radiogroup" aria-label={label}>
        {options.map((o) => (
          <button
            type="button"
            key={o}
            role="radio"
            aria-checked={value === o}
            className={`chip${value === o ? ' selected' : ''}${toneOf ? ` tone-${toneOf(o)}` : ''}`}
            onClick={() => onChange(o)}
          >
            {render(o)}
          </button>
        ))}
      </div>
    </div>
  );
}

// ---------- Feedback ----------

export function ErrorBanner({ message }: { message?: string | null }) {
  if (!message) return null;
  return (
    <div className="error-banner" role="alert">
      <AlertCircle size={20} aria-hidden />
      <span>{message}</span>
    </div>
  );
}

export function Spinner({ label = 'Loading' }: { label?: string }) {
  return (
    <div className="spinner-wrap" role="status">
      <Loader2 className="spin" size={32} aria-hidden />
      <span className="sr-only">{label}</span>
    </div>
  );
}

export function EmptyState({ icon, title, message, action }: { icon: ReactNode; title: string; message?: string; action?: ReactNode }) {
  return (
    <div className="empty-state">
      <div className="empty-icon">{icon}</div>
      <h3>{title}</h3>
      {message && <p>{message}</p>}
      {action}
    </div>
  );
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div className="empty-state">
      <div className="empty-icon tone-error">
        <CloudOff size={44} />
      </div>
      <p>{message}</p>
      {onRetry && (
        <Button variant="outline" onClick={onRetry}>
          Try again
        </Button>
      )}
    </div>
  );
}

export function Badge({ tone = 'neutral', children }: { tone?: string; children: ReactNode }) {
  return <span className={`badge tone-${tone}`}>{children}</span>;
}

export function Card({ children, className = '', onClick }: { children: ReactNode; className?: string; onClick?: () => void }) {
  return (
    <div className={`card${onClick ? ' clickable' : ''} ${className}`} onClick={onClick}>
      {children}
    </div>
  );
}

/** Label/value rows, like the mobile farm summary card. */
export function DetailList({ rows }: { rows: [string, ReactNode][] }) {
  return (
    <dl className="detail-list">
      {rows.map(([k, val]) => (
        <div key={k}>
          <dt>{k}</dt>
          <dd>{val}</dd>
        </div>
      ))}
    </dl>
  );
}

// ---------- Modal ----------

export function Modal({
  title,
  onClose,
  children,
  footer,
  wide = false,
}: {
  title: string;
  onClose: () => void;
  children: ReactNode;
  footer?: ReactNode;
  wide?: boolean;
}) {
  const dialogRef = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose();
    document.addEventListener('keydown', onKey);
    dialogRef.current?.querySelector<HTMLElement>('input, select, textarea, button')?.focus();
    document.body.style.overflow = 'hidden';
    return () => {
      document.removeEventListener('keydown', onKey);
      document.body.style.overflow = '';
    };
  }, [onClose]);

  return (
    <div className="modal-backdrop" onMouseDown={(e) => e.target === e.currentTarget && onClose()}>
      <div className={`modal${wide ? ' wide' : ''}`} role="dialog" aria-modal="true" aria-label={title} ref={dialogRef}>
        <div className="modal-head">
          <h2>{title}</h2>
          <IconButton label="Close" onClick={onClose}>
            <X size={20} />
          </IconButton>
        </div>
        <div className="modal-body">{children}</div>
        {footer && <div className="modal-foot">{footer}</div>}
      </div>
    </div>
  );
}

// ---------- Confirm + toast (app-wide) ----------

interface ConfirmOptions {
  title: string;
  message: string;
  confirmLabel?: string;
}

interface FeedbackContextValue {
  confirm: (options: ConfirmOptions) => Promise<boolean>;
  toast: (message: string, tone?: 'success' | 'error') => void;
}

const FeedbackContext = createContext<FeedbackContextValue | null>(null);

export function FeedbackProvider({ children }: { children: ReactNode }) {
  const [pending, setPending] = useState<(ConfirmOptions & { resolve: (ok: boolean) => void }) | null>(null);
  const [toasts, setToasts] = useState<{ id: number; message: string; tone: string }[]>([]);

  const confirm = useCallback(
    (options: ConfirmOptions) => new Promise<boolean>((resolve) => setPending({ ...options, resolve })),
    [],
  );

  const toast = useCallback((message: string, tone: 'success' | 'error' = 'success') => {
    const id = Date.now() + Math.random();
    setToasts((t) => [...t, { id, message, tone }]);
    setTimeout(() => setToasts((t) => t.filter((x) => x.id !== id)), 4000);
  }, []);

  const close = (ok: boolean) => {
    pending?.resolve(ok);
    setPending(null);
  };

  return (
    <FeedbackContext.Provider value={{ confirm, toast }}>
      {children}
      {pending && (
        <Modal
          title={pending.title}
          onClose={() => close(false)}
          footer={
            <>
              <Button variant="text" onClick={() => close(false)}>
                Cancel
              </Button>
              <Button variant="danger" onClick={() => close(true)}>
                {pending.confirmLabel ?? 'Delete'}
              </Button>
            </>
          }
        >
          <p>{pending.message}</p>
        </Modal>
      )}
      <div className="toasts" aria-live="polite">
        {toasts.map((t) => (
          <div key={t.id} className={`toast tone-${t.tone}`}>
            {t.message}
          </div>
        ))}
      </div>
    </FeedbackContext.Provider>
  );
}

export function useFeedback() {
  const ctx = useContext(FeedbackContext);
  if (!ctx) throw new Error('useFeedback must be used inside FeedbackProvider');
  return ctx;
}
