import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Button } from './Button';
import { useBuildApp } from '@/lib/queries';
import { ApiError } from '@/lib/api';

interface Props {
  open: boolean;
  onClose: () => void;
}

export function BuildAppDialog({ open, onClose }: Props) {
  const navigate = useNavigate();
  const buildApp = useBuildApp();
  const [name, setName] = useState('');
  const [idea, setIdea] = useState('');

  if (!open) return null;

  const minIdeaLength = 200;
  const ideaShort = idea.trim().length < minIdeaLength;

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    if (!name.trim() || ideaShort) return;
    try {
      const result = await buildApp.mutateAsync({
        name: name.trim(),
        generalIdea: idea.trim(),
        phaseTitle: 'Phase 1 — bootstrap',
        pmPlan: 'Auto-generated bootstrap plan for the AiFactory pipeline.'
      });
      onClose();
      navigate(`/apps/${result.app.id}`);
    } catch {
      /* keep dialog open; error rendered below */
    }
  }

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center px-4 bg-slate-900/30 backdrop-blur-sm dark:bg-slate-950/80">
      <form
        onSubmit={handleSubmit}
        className="w-full max-w-2xl rounded-2xl border bg-white border-slate-200 p-8 shadow-2xl space-y-6 dark:bg-slate-950 dark:border-slate-800"
      >
        <div>
          <h2 className="text-xl font-semibold tracking-tight">Build a new app</h2>
          <p className="text-sm text-slate-500 mt-1 dark:text-slate-400">
            One submit triggers the entire factory: PM planning → Coder build → QA review.
          </p>
        </div>

        <label className="block">
          <span className="text-xs uppercase tracking-wider text-slate-500 dark:text-slate-400">App name</span>
          <input
            value={name}
            onChange={(e) => setName(e.target.value)}
            placeholder="Inventory tracker for warehouses"
            className="mt-2 w-full rounded-lg bg-white border border-slate-200 px-3 py-2 text-sm focus:border-accent focus:outline-none dark:bg-slate-900/80 dark:border-slate-800"
            maxLength={200}
            autoFocus
          />
        </label>

        <label className="block">
          <span className="text-xs uppercase tracking-wider text-slate-500 dark:text-slate-400">
            What should it do? <span className="text-slate-400">({idea.trim().length}/{minIdeaLength})</span>
          </span>
          <textarea
            value={idea}
            onChange={(e) => setIdea(e.target.value)}
            placeholder="Describe the app, its users, key flows, and success criteria. Be specific — this drives the entire factory."
            rows={8}
            className="mt-2 w-full rounded-lg bg-white border border-slate-200 px-3 py-2 text-sm font-mono focus:border-accent focus:outline-none dark:bg-slate-900/80 dark:border-slate-800"
            maxLength={12000}
          />
          {ideaShort && idea.length > 0 && (
            <p className="text-xs text-amber-600 dark:text-amber-400 mt-1">
              Add more detail — the backend requires at least {minIdeaLength} characters.
            </p>
          )}
        </label>

        {buildApp.error instanceof ApiError && (
          <div className="rounded-lg border p-3 text-sm border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-700/40 dark:bg-rose-950/40 dark:text-rose-200">
            {buildApp.error.body || buildApp.error.message}
          </div>
        )}

        <div className="flex justify-end gap-2">
          <Button type="button" variant="ghost" onClick={onClose} disabled={buildApp.isPending}>
            Cancel
          </Button>
          <Button
            type="submit"
            disabled={buildApp.isPending || !name.trim() || ideaShort}
          >
            {buildApp.isPending ? 'Building…' : 'Build App'}
          </Button>
        </div>
      </form>
    </div>
  );
}
