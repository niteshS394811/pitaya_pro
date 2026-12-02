import { tokenStorage } from './tokenStorage';

export const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/$/, '')
  || 'https://pitaya-pro.onrender.com';

/** Any non-2xx response, carrying the backend's ProblemDetails fields (mirrors the mobile ApiException). */
export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
    public errorCode?: string,
    public fieldErrors?: Record<string, string[]>,
  ) {
    super(message);
  }

  get isNotFound() {
    return this.status === 404;
  }
}

export class SessionExpiredError extends ApiError {
  constructor() {
    super(401, 'Your session has expired. Please log in again.');
  }
}

// ---- "Server is waking up" signal (Render's free tier sleeps and can take ~a minute to start) ----
type SlowListener = (slow: boolean) => void;
const slowListeners = new Set<SlowListener>();
let slowCount = 0;
export function onSlowRequests(listener: SlowListener) {
  slowListeners.add(listener);
  return () => {
    slowListeners.delete(listener);
  };
}
function setSlow(delta: number) {
  slowCount += delta;
  slowListeners.forEach((l) => l(slowCount > 0));
}

// ---- Session expiry hook, set by AuthContext ----
let sessionExpiredHandler: (() => void) | null = null;
export function setSessionExpiredHandler(handler: (() => void) | null) {
  sessionExpiredHandler = handler;
}

// One refresh at a time: parallel 401s all wait on the same call.
let refreshInFlight: Promise<boolean> | null = null;

export async function refreshAccessToken(): Promise<boolean> {
  const refreshToken = tokenStorage.readRefreshToken();
  if (!refreshToken) return false;

  refreshInFlight ??= (async () => {
    try {
      const tokens = await send<{ accessToken: string; refreshToken: string }>('POST', '/api/auth/refresh', {
        body: { refreshToken },
        auth: false,
      });
      tokenStorage.save(tokens.accessToken, tokens.refreshToken);
      return true;
    } catch {
      tokenStorage.clear();
      return false;
    } finally {
      refreshInFlight = null;
    }
  })();
  return refreshInFlight;
}

interface SendOptions {
  body?: unknown;
  auth?: boolean;
  query?: Record<string, string | number | null | undefined>;
}

async function send<T>(method: string, path: string, options: SendOptions = {}, isRetry = false): Promise<T> {
  const { body, auth = true, query } = options;
  const headers: Record<string, string> = { Accept: 'application/json' };
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  if (auth) {
    const token = tokenStorage.readAccessToken();
    if (token) headers.Authorization = `Bearer ${token}`;
  }

  const params = new URLSearchParams();
  Object.entries(query ?? {}).forEach(([k, v]) => {
    if (v !== null && v !== undefined && v !== '') params.set(k, String(v));
  });
  const url = `${API_BASE_URL}${path}${params.size ? `?${params}` : ''}`;

  let response: Response;
  let markedSlow = false;
  const slowTimer = setTimeout(() => {
    markedSlow = true;
    setSlow(1);
  }, 4000);
  try {
    response = await fetch(url, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
  } catch {
    throw new ApiError(0, 'Could not reach the server. Check your connection and try again.');
  } finally {
    clearTimeout(slowTimer);
    if (markedSlow) setSlow(-1);
  }

  if (response.status === 401 && auth && !isRetry) {
    if (await refreshAccessToken()) {
      return send<T>(method, path, options, true);
    }
    sessionExpiredHandler?.();
    throw new SessionExpiredError();
  }

  const text = await response.text();
  if (response.ok) {
    return (text ? JSON.parse(text) : undefined) as T;
  }
  throw parseError(response.status, text);
}

function parseError(status: number, text: string): ApiError {
  let body: Record<string, unknown> | null = null;
  try {
    const parsed = text ? JSON.parse(text) : null;
    if (parsed && typeof parsed === 'object') body = parsed as Record<string, unknown>;
  } catch {
    // Not JSON (e.g. a host error page).
  }

  if (!body) {
    if (status === 404) return new ApiError(404, 'This feature is not available on the server yet.');
    return new ApiError(status, `Something went wrong (${status}).`);
  }

  // ValidationProblemDetails: { title, errors: { Field: ["message"] } }
  const errors = body.errors as Record<string, string[]> | undefined;
  if (errors && typeof errors === 'object' && Object.keys(errors).length > 0) {
    const first = Object.values(errors)[0];
    const message = Array.isArray(first) && first.length ? String(first[0]) : String(body.title ?? 'Please check your input.');
    return new ApiError(status, message, undefined, errors);
  }

  const message = String(body.detail ?? body.title ?? `Something went wrong (${status}).`);
  return new ApiError(status, message, body.errorCode ? String(body.errorCode) : undefined);
}

export const api = {
  get: <T>(path: string, query?: SendOptions['query'], auth = true) => send<T>('GET', path, { query, auth }),
  post: <T>(path: string, body?: unknown, auth = true) => send<T>('POST', path, { body, auth }),
  put: <T>(path: string, body?: unknown) => send<T>('PUT', path, { body }),
  delete: (path: string) => send<void>('DELETE', path),
};
