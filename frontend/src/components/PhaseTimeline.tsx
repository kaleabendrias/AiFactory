import { StatusPill } from './StatusPill';
import type { PhaseTransitionLogDto } from '@/lib/types';

export function PhaseTimeline({ transitions }: { transitions: PhaseTransitionLogDto[] }) {
  if (transitions.length === 0) {
    return (
      <p className="text-sm text-slate-500 italic">
        No transitions yet. The factory will populate this as work progresses.
      </p>
    );
  }

  return (
    <ol className="space-y-3">
      {transitions.map((t) => (
        <li
          key={t.id}
          className="flex items-start gap-3 p-3 rounded-lg border bg-white border-slate-200 dark:bg-slate-950/40 dark:border-slate-900/60"
        >
          <div className="mt-1.5 w-2 h-2 rounded-full bg-accent shrink-0" />
          <div className="flex-1 min-w-0">
            <div className="flex items-center gap-2 text-sm">
              <StatusPill status={t.oldStatus} />
              <span className="text-slate-400">→</span>
              <StatusPill status={t.newStatus} />
            </div>
            <p className="text-xs text-slate-500 mt-1 font-mono">
              {new Date(t.changedAtUtc).toLocaleString()} · {t.changedBy}
            </p>
          </div>
        </li>
      ))}
    </ol>
  );
}
