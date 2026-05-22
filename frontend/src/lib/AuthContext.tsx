import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { api, onApiEvent } from './api';
import { clearSession, getSession, setSession, type Session } from './auth';

interface AuthState {
  session: Session | null;
  isAuthenticated: boolean;
  login: (username: string, password: string) => Promise<void>;
  logout: () => void;
}

const Ctx = createContext<AuthState | null>(null);

interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  username: string;
  roles: string[];
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSessionState] = useState<Session | null>(() => getSession());

  useEffect(() => {
    const off = onApiEvent((e) => {
      if (e.type === 'unauthorized') setSessionState(null);
    });
    return () => {
      off();
    };
  }, []);

  const login = useCallback(async (username: string, password: string) => {
    const res = await api.post<LoginResponse>('/api/identity/login', { username, password });
    const next: Session = {
      accessToken: res.accessToken,
      expiresAtUtc: res.expiresAtUtc,
      username: res.username,
      roles: res.roles
    };
    setSession(next);
    setSessionState(next);
  }, []);

  const logout = useCallback(() => {
    clearSession();
    setSessionState(null);
  }, []);

  const value = useMemo<AuthState>(
    () => ({ session, isAuthenticated: !!session, login, logout }),
    [session, login, logout]
  );

  return <Ctx.Provider value={value}>{children}</Ctx.Provider>;
}

export function useAuth() {
  const ctx = useContext(Ctx);
  if (!ctx) throw new Error('useAuth must be used inside <AuthProvider>');
  return ctx;
}
