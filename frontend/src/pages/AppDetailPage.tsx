import { useParams } from 'react-router-dom';
import { useMemo, useState } from 'react';
import { Card } from '@/components/Card';
import { Button } from '@/components/Button';
import { StatusPill } from '@/components/StatusPill';
import { PhaseTimeline } from '@/components/PhaseTimeline';
import {
  useAdvancePhase,
  useAppWorkflow,
  usePhaseTransitions,
  useSubmitCoderBuild,
  useSubmitQaReview
} from '@/lib/queries';
import type { DeliveryPhaseDto, PhaseStatus } from '@/lib/types';
import { ApiError } from '@/lib/api';

const ACTIVE_STATUSES: PhaseStatus[] = ['Planned', 'Built', 'NeedsCoderFix', 'NeedsFix', 'QaPassed'];

export function AppDetailPage() {
  const { appId } = useParams<{ appId: string }>();
  const workflow = useAppWorkflow(appId);

  // All hooks must run on every render — keep them above any early returns.
  const phases = useMemo<DeliveryPhaseDto[]>(() => {
    if (!workflow.data) return [];
    const seen = new Set<string>();
    const list: DeliveryPhaseDto[] = [];
    for (const p of workflow.data.phases) {
      if (seen.has(p.id)) continue;
      seen.add(p.id);
      list.push(p);
    }
    list.sort((a, b) => a.phaseNumber - b.phaseNumber);
    return list;
  }, [workflow.data]);

  if (workflow.isLoading) return <SkeletonShell />;
  if (workflow.isError)
    return (
      <Card>
        <p className="text-rose-700 dark:text-rose-300 text-sm">
          Failed to load app: {(workflow.error as Error).message}
        </p>
      </Card>
    );
  if (!workflow.data) return null;

  const { appIdea } = workflow.data;
  const activePhase = phases.find((p) => ACTIVE_STATUSES.includes(p.status)) ?? phases[phases.length - 1];
  const pipelineRunning = phases.some((p) => ACTIVE_STATUSES.includes(p.status));

  return (
    <div className="space-y-8">
      <header className="space-y-2">
        <p className="text-xs uppercase tracking-[0.3em] text-accent-soft">App workflow</p>
        <h1 className="text-3xl font-semibold tracking-tight">{appIdea.name}</h1>
        <p className="text-slate-400 max-w-3xl whitespace-pre-wrap leading-relaxed">
          {appIdea.generalIdea}
        </p>
      </header>

      {pipelineRunning ? (
        <Card className="bg-accent/5 border-accent/30 dark:border-accent/20">
          <div className="flex items-center gap-3">
            <span className="relative flex w-2.5 h-2.5">
              <span className="animate-ping absolute inset-0 rounded-full bg-accent opacity-60" />
              <span className="relative rounded-full w-2.5 h-2.5 bg-accent" />
            </span>
            <p className="text-sm text-slate-700 dark:text-slate-200">
              <span className="font-medium">Build pipeline is running.</span> PM → Coder → QA execute autonomously
              across phases. The page refreshes every 2&nbsp;seconds.
            </p>
          </div>
        </Card>
      ) : (
        <Card className="bg-emerald-50 border-emerald-200 dark:bg-emerald-500/5 dark:border-emerald-500/20">
          <p className="text-sm text-emerald-800 dark:text-emerald-200">
            <span className="font-medium">All phases complete.</span> Generated artifacts are on disk under
            the configured output root; the per-app{' '}
            <code className="font-mono">BUILD_REPORT.md</code> summarises every phase.
          </p>
        </Card>
      )}

      <section className="grid lg:grid-cols-3 gap-6">
        <Card className="lg:col-span-1 space-y-4">
          <h2 className="font-medium text-sm uppercase tracking-wider text-slate-500 dark:text-slate-400">All phases</h2>
          <ul className="space-y-2">
            {phases.map((p) => (
              <li
                key={p.id}
                className="flex items-center justify-between p-2 rounded-lg bg-slate-50 dark:bg-slate-900/40"
              >
                <span className="text-sm">Phase {p.phaseNumber} · {p.title}</span>
                <StatusPill status={p.status} />
              </li>
            ))}
          </ul>
        </Card>

        {activePhase && (
          <Card className="lg:col-span-2 space-y-4">
            <div className="flex items-center justify-between gap-2 flex-wrap">
              <h2 className="font-medium">
                Phase {activePhase.phaseNumber} · {activePhase.title}
              </h2>
              <StatusPill status={activePhase.status} />
            </div>
            <PhasePlanBlock label="PM plan" body={activePhase.pmPlan} />
            {activePhase.coderBuildSummary && (
              <PhasePlanBlock label="Coder build" body={activePhase.coderBuildSummary} />
            )}
            {activePhase.qaFindings && (
              <PhasePlanBlock
                label={`QA review · score ${activePhase.qaScore ?? '—'}`}
                body={activePhase.qaFindings}
              />
            )}
            <PhaseActions phase={activePhase} pipelineRunning={pipelineRunning} />
          </Card>
        )}
      </section>

      {activePhase && (
        <Card>
          <h2 className="font-medium mb-4 text-sm uppercase tracking-wider text-slate-500 dark:text-slate-400">
            Transition timeline · Phase {activePhase.phaseNumber}
          </h2>
          <PhaseTimelineSection phaseId={activePhase.id} />
        </Card>
      )}
    </div>
  );
}

function PhaseTimelineSection({ phaseId }: { phaseId: string }) {
  const { data } = usePhaseTransitions(phaseId);
  return <PhaseTimeline transitions={data ?? []} />;
}

function PhasePlanBlock({ label, body }: { label: string; body: string }) {
  return (
    <details className="group" open>
      <summary className="cursor-pointer text-xs uppercase tracking-wider text-slate-500 dark:text-slate-400 hover:text-slate-900 dark:hover:text-slate-200">
        {label}
      </summary>
      <pre className="mt-2 max-h-72 overflow-auto scrollbar-thin text-xs font-mono whitespace-pre-wrap rounded-lg p-3 bg-slate-50 text-slate-800 dark:bg-slate-900/60 dark:text-slate-200">
        {body}
      </pre>
    </details>
  );
}

function PhaseActions({ phase, pipelineRunning }: { phase: DeliveryPhaseDto; pipelineRunning: boolean }) {
  const coder = useSubmitCoderBuild();
  const qa = useSubmitQaReview();
  const advance = useAdvancePhase();
  const [qaScore, setQaScore] = useState(85);
  const [qaFindings, setQaFindings] = useState('Looks good.');

  const canSubmitCoder = phase.status === 'Planned' || phase.status === 'NeedsCoderFix';
  const canSubmitQa = phase.status === 'Built' || phase.status === 'NeedsFix';
  const canAdvance = phase.status === 'QaPassed';
  const anyAction = canSubmitCoder || canSubmitQa || canAdvance;

  if (phase.status === 'Completed') {
    return (
      <p className="text-sm text-slate-500 pt-2 border-t border-slate-200 dark:border-slate-900/60">
        Phase complete — no further actions available.
      </p>
    );
  }

  return (
    <div className="space-y-3 pt-2 border-t border-slate-200 dark:border-slate-900/60">
      <div className="flex items-center justify-between flex-wrap gap-2">
        <h3 className="text-sm font-medium">Manual override</h3>
        {pipelineRunning && (
          <span className="text-xs text-amber-600 dark:text-amber-300">
            Pipeline is running — manual actions are disabled while a job is in flight.
          </span>
        )}
      </div>

      <div className="flex flex-wrap items-center gap-2">
        {canSubmitCoder && (
          <Button
            variant="ghost"
            onClick={() =>
              coder.mutate({
                phaseId: phase.id,
                summary: 'Coder build completed via Mission Control.',
                passed: true
              })
            }
            disabled={coder.isPending || pipelineRunning}
          >
            Submit coder build
          </Button>
        )}

        {canSubmitQa && (
          <>
            <input
              type="number"
              value={qaScore}
              onChange={(e) => setQaScore(Number(e.target.value))}
              className="w-16 rounded-lg bg-white border border-slate-200 px-2 py-1 text-sm dark:bg-slate-900/80 dark:border-slate-800"
              min={0}
              max={100}
              aria-label="QA score"
              disabled={pipelineRunning}
            />
            <input
              value={qaFindings}
              onChange={(e) => setQaFindings(e.target.value)}
              placeholder="QA findings"
              className="flex-1 min-w-[12rem] rounded-lg bg-white border border-slate-200 px-2 py-1 text-sm dark:bg-slate-900/80 dark:border-slate-800"
              disabled={pipelineRunning}
            />
            <Button
              variant="ghost"
              onClick={() =>
                qa.mutate({ phaseId: phase.id, score: qaScore, findings: qaFindings })
              }
              disabled={qa.isPending || pipelineRunning}
            >
              Submit QA review
            </Button>
          </>
        )}

        {canAdvance && (
          <Button
            onClick={() => advance.mutate({ phaseId: phase.id })}
            disabled={advance.isPending || pipelineRunning}
          >
            Advance phase
          </Button>
        )}

        {!anyAction && (
          <span className="text-xs text-slate-500">
            No manual action applies to status <code className="font-mono">{phase.status}</code>.
          </span>
        )}
      </div>

      <ErrorLine mutation={coder} label="Coder build" />
      <ErrorLine mutation={qa} label="QA review" />
      <ErrorLine mutation={advance} label="Advance" />
    </div>
  );
}

function ErrorLine({ mutation, label }: { mutation: { error: unknown }; label: string }) {
  if (!mutation.error) return null;
  const msg = mutation.error instanceof ApiError ? mutation.error.body : (mutation.error as Error).message;
  return <p className="text-xs text-rose-700 dark:text-rose-300">{label}: {msg}</p>;
}

function SkeletonShell() {
  return (
    <div className="space-y-4 animate-pulse">
      <div className="h-8 w-64 rounded-md bg-slate-200 dark:bg-slate-900/80" />
      <div className="h-24 rounded-2xl bg-slate-100 dark:bg-slate-900/60" />
      <div className="h-48 rounded-2xl bg-slate-100 dark:bg-slate-900/60" />
    </div>
  );
}
