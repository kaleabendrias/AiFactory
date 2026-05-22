import { Card } from '@/components/Card';
import { useAuth } from '@/lib/AuthContext';

export function SettingsPage() {
  const { session } = useAuth();
  return (
    <div className="space-y-6">
      <header>
        <h1 className="text-3xl font-semibold tracking-tight">Settings</h1>
        <p className="text-slate-500 dark:text-slate-400 mt-1 text-sm">Admin session details.</p>
      </header>

      <Card className="space-y-3">
        <Row label="Username" value={session?.username ?? '—'} />
        <Row label="Roles" value={session?.roles?.join(', ') ?? '—'} />
        <Row
          label="Token expires"
          value={session ? new Date(session.expiresAtUtc).toLocaleString() : '—'}
        />
      </Card>

      <Card className="space-y-2">
        <h2 className="font-medium text-sm uppercase tracking-wider text-slate-500 dark:text-slate-400">
          Production auth notes
        </h2>
        <p className="text-sm text-slate-600 dark:text-slate-400">
          Dev login uses a local HS256 issuer with credentials from{' '}
          <code className="font-mono">Auth:*</code>. In production, swap the issuer for an OIDC
          provider (see <code className="font-mono">docs/RUNBOOK.md</code>) — the frontend
          contract <code className="font-mono">{'POST /api/identity/login → { accessToken, expiresAtUtc, username, roles }'}</code>{' '}
          stays the same.
        </p>
      </Card>
    </div>
  );
}

function Row({ label, value }: { label: string; value: string }) {
  return (
    <div className="grid grid-cols-3 text-sm gap-2 py-1.5 border-b last:border-b-0 border-slate-200 dark:border-slate-900/60">
      <span className="text-slate-500 dark:text-slate-400">{label}</span>
      <span className="col-span-2 font-mono text-slate-900 dark:text-slate-200">{value}</span>
    </div>
  );
}
