import { useState } from 'react';
import { Card } from '@/components/Card';
import { Button } from '@/components/Button';
import { BuildAppDialog } from '@/components/BuildAppDialog';
import { useAuth } from '@/lib/AuthContext';

export function MissionControlPage() {
  const [buildOpen, setBuildOpen] = useState(false);
  const { session } = useAuth();

  return (
    <div className="space-y-10">
      <section className="relative overflow-hidden rounded-3xl border p-10 border-slate-200 bg-gradient-to-br from-accent/10 via-white to-white dark:border-slate-900/80 dark:from-accent/10 dark:via-slate-950 dark:to-slate-950">
        <div className="max-w-3xl space-y-4">
          <p className="text-xs uppercase tracking-[0.3em] text-accent">
            Months of engineering · one day · one click
          </p>
          <h1 className="text-4xl font-semibold tracking-tight">
            Welcome back, {session?.username ?? 'Admin'}.
          </h1>
          <p className="text-slate-600 dark:text-slate-300">
            Describe the product. The factory plans it, builds it, reviews it, and ships it —
            with you watching every transition in real time.
          </p>
          <div className="pt-2">
            <Button onClick={() => setBuildOpen(true)} className="text-base px-6 py-3">
              <SparkleIcon /> Build App
            </Button>
          </div>
        </div>
        <BackgroundOrbs />
      </section>

      <section className="grid md:grid-cols-3 gap-4">
        <PromiseCard
          title="One CTA"
          body="No role switcher, no setup wizard. Hit Build App, watch the pipeline."
        />
        <PromiseCard
          title="Live transparency"
          body="Every phase transition, AI call, and audit log streams into the timeline."
        />
        <PromiseCard
          title="Recoverable by design"
          body="Failing QA routes the fix back to PM or Coder automatically. You override anytime."
        />
      </section>

      <BuildAppDialog open={buildOpen} onClose={() => setBuildOpen(false)} />
    </div>
  );
}

function PromiseCard({ title, body }: { title: string; body: string }) {
  return (
    <Card>
      <h3 className="font-medium">{title}</h3>
      <p className="text-sm text-slate-500 dark:text-slate-400 mt-2 leading-relaxed">{body}</p>
    </Card>
  );
}

function SparkleIcon() {
  return (
    <svg viewBox="0 0 20 20" className="w-4 h-4" fill="currentColor" aria-hidden>
      <path d="M10 1.5l1.6 4.2 4.2 1.6-4.2 1.6L10 13.1 8.4 8.9 4.2 7.3l4.2-1.6L10 1.5zM15.5 12l.8 2 2 .8-2 .8-.8 2-.8-2-2-.8 2-.8.8-2z" />
    </svg>
  );
}

function BackgroundOrbs() {
  return (
    <>
      <div className="absolute -top-20 -right-12 w-72 h-72 rounded-full bg-accent/20 blur-3xl" />
      <div className="absolute bottom-0 left-1/3 w-64 h-64 rounded-full bg-cyan-500/10 blur-3xl" />
    </>
  );
}
