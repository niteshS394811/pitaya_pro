import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { refreshAccessToken, setSessionExpiredHandler } from '../api/client';
import { authApi } from '../api/endpoints';
import { tokenStorage } from '../api/tokenStorage';

export type AuthStatus = 'unknown' | 'authenticated' | 'unauthenticated';

interface AuthContextValue {
  status: AuthStatus;
  login: (email: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>('unknown');

  // Like the mobile splash: a stored refresh token is swapped for a fresh session on startup.
  useEffect(() => {
    let cancelled = false;
    (async () => {
      const ok = tokenStorage.readRefreshToken() ? await refreshAccessToken() : false;
      if (!cancelled) setStatus(ok ? 'authenticated' : 'unauthenticated');
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    setSessionExpiredHandler(() => {
      tokenStorage.clear();
      setStatus('unauthenticated');
    });
    return () => setSessionExpiredHandler(null);
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    const tokens = await authApi.login(email, password);
    tokenStorage.save(tokens.accessToken, tokens.refreshToken);
    setStatus('authenticated');
  }, []);

  // Always ends logged out locally, even if the server call fails.
  const logout = useCallback(async () => {
    const refreshToken = tokenStorage.readRefreshToken();
    try {
      if (refreshToken) await authApi.logout(refreshToken);
    } catch {
      // best effort
    } finally {
      tokenStorage.clear();
      setStatus('unauthenticated');
    }
  }, []);

  const value = useMemo(() => ({ status, login, logout }), [status, login, logout]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
