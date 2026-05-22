import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';
import clsx from 'clsx';
import { useAuth } from '@/lib/AuthContext';
import { ThemeToggle } from '@/components/ThemeToggle';

export function AdminShell() {
  return (
    <div className="min-h-screen flex flex-col">
      <TopBar />
      <main className="flex-1 px-8 py-8 max-w-7xl w-full mx-auto">
        <Outlet />
      </main>
      <footer className="px-8 py-4 text-xs text-slate-500 border-t border-slate-200 dark:border-slate-900/60">
        AiFactory · Admin Mission Control · build months-of-work in a day
      </footer>
    </div>
  );
}

function TopBar() {
  const { session, logout } = useAuth();
  const navigate = useNavigate();
  return (
    <header className="sticky top-0 z-30 border-b border-slate-200 bg-white/80 dark:border-slate-900/70 dark:bg-slate-950/80 backdrop-blur">
      <div className="max-w-7xl mx-auto px-8 h-16 flex items-center gap-8">
        <Link to="/" className="flex items-center gap-2">
          <Logo />
          <span className="font-semibold tracking-tight">AiFactory</span>
          <span className="text-xs text-slate-500 px-2 py-0.5 rounded-full border border-slate-200 dark:border-slate-800">
            Admin
          </span>
        </Link>
        <nav className="flex items-center gap-6 text-sm">
          <TopNavLink to="/">Mission Control</TopNavLink>
          <TopNavLink to="/settings">Settings</TopNavLink>
        </nav>
        <div className="ml-auto flex items-center gap-3 text-xs">
          {session && (
            <span className="text-slate-500 dark:text-slate-400 hidden sm:inline">
              signed in as <span className="text-slate-900 dark:text-slate-200 font-medium">{session.username}</span>
            </span>
          )}
          <ThemeToggle />
          <button
            type="button"
            onClick={() => {
              logout();
              navigate('/login', { replace: true });
            }}
            className="px-3 py-1.5 rounded-md border border-slate-200 text-slate-600 hover:bg-slate-100 dark:border-slate-800 dark:text-slate-300 dark:hover:bg-slate-900"
          >
            Sign out
          </button>
        </div>
      </div>
    </header>
  );
}

function TopNavLink({ to, children }: { to: string; children: React.ReactNode }) {
  return (
    <NavLink
      to={to}
      end
      className={({ isActive }) =>
        clsx(
          'transition-colors',
          isActive
            ? 'text-slate-900 dark:text-slate-100'
            : 'text-slate-500 hover:text-slate-900 dark:text-slate-400 dark:hover:text-slate-100'
        )
      }
    >
      {children}
    </NavLink>
  );
}

function Logo() {
  return (
    <span className="inline-flex w-7 h-7 items-center justify-center rounded-md bg-accent/20 text-accent shadow-glow">
      <svg viewBox="0 0 20 20" className="w-4 h-4" fill="currentColor" aria-hidden>
        <path d="M3 3h6v6H3zM11 3h6v6h-6zM3 11h6v6H3zM11 11h6v6h-6z" />
      </svg>
    </span>
  );
}
