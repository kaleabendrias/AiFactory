import { useState } from 'react';
import { Navigate, useLocation, useNavigate } from 'react-router-dom';
import { Button } from '@/components/Button';
import { Card } from '@/components/Card';
import { ThemeToggle } from '@/components/ThemeToggle';
import { useAuth } from '@/lib/AuthContext';
import { ApiError } from '@/lib/api';

export function LoginPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const { isAuthenticated, login } = useAuth();
  const [username, setUsername] = useState('admin');
  const [password, setPassword] = useState('admin');
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  if (isAuthenticated) {
    const dest = (location.state as { from?: string } | null)?.from ?? '/';
    return <Navigate to={dest} replace />;
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      await login(username, password);
      const dest = (location.state as { from?: string } | null)?.from ?? '/';
      navigate(dest, { replace: true });
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.status === 401 ? 'Invalid username or password.' : `Login failed: ${err.body || err.message}`);
      } else {
        setError(err instanceof Error ? err.message : 'Unexpected error.');
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="min-h-screen flex items-center justify-center px-4 relative">
      <div className="absolute top-4 right-4"><ThemeToggle /></div>
      <Card className="w-full max-w-md space-y-6">
        <div className="space-y-1">
          <p className="text-xs uppercase tracking-[0.3em] text-accent">AiFactory</p>
          <h1 className="text-2xl font-semibold tracking-tight">Admin sign-in</h1>
          <p className="text-sm text-slate-500 dark:text-slate-400">
            One role · one CTA · build months of work in a day.
          </p>
        </div>

        <form onSubmit={handleSubmit} className="space-y-4">
          <label className="block">
            <span className="text-xs uppercase tracking-wider text-slate-500 dark:text-slate-400">Username</span>
            <input
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              className="mt-2 w-full rounded-lg bg-white border border-slate-200 px-3 py-2 text-sm focus:border-accent focus:outline-none dark:bg-slate-900/80 dark:border-slate-800"
              autoComplete="username"
              autoFocus
            />
          </label>

          <label className="block">
            <span className="text-xs uppercase tracking-wider text-slate-500 dark:text-slate-400">Password</span>
            <input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              className="mt-2 w-full rounded-lg bg-white border border-slate-200 px-3 py-2 text-sm focus:border-accent focus:outline-none dark:bg-slate-900/80 dark:border-slate-800"
              autoComplete="current-password"
            />
          </label>

          {error && (
            <div className="rounded-lg border p-3 text-sm border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-700/40 dark:bg-rose-950/40 dark:text-rose-200">
              {error}
            </div>
          )}

          <Button type="submit" disabled={submitting || !username || !password} className="w-full">
            {submitting ? 'Signing in…' : 'Sign in'}
          </Button>

          <p className="text-xs text-slate-500">
            Default dev credentials are <code className="font-mono">admin / admin</code>. Override
            via <code className="font-mono">Auth:AdminUsername</code> /
            <code className="font-mono"> Auth:AdminPassword</code> in backend config.
          </p>
        </form>
      </Card>
    </div>
  );
}
