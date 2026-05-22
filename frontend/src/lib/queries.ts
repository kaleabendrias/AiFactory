import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, newIdempotencyKey } from './api';
import type {
  AppIdeaDto,
  AppWorkflowDto,
  DeliveryPhaseDto,
  PhaseTransitionLogDto
} from './types';

export function useAppWorkflow(appId: string | undefined, refetchMs = 2000) {
  return useQuery({
    queryKey: ['app-workflow', appId],
    enabled: !!appId,
    queryFn: () => api.get<AppWorkflowDto>(`/api/orchestration/apps/${appId}`),
    refetchInterval: refetchMs
  });
}

export function usePhaseTransitions(phaseId: string | undefined, refetchMs = 2000) {
  return useQuery({
    queryKey: ['phase-transitions', phaseId],
    enabled: !!phaseId,
    queryFn: () => api.get<PhaseTransitionLogDto[]>(`/api/orchestration/phases/${phaseId}/transitions`),
    refetchInterval: refetchMs
  });
}

export interface BuildAppPayload {
  name: string;
  generalIdea: string;
  phaseTitle: string;
  pmPlan: string;
}

export interface BuildAppResult {
  app: AppIdeaDto;
  phase: DeliveryPhaseDto;
}

export function useBuildApp() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (payload: BuildAppPayload): Promise<BuildAppResult> => {
      const app = await api.post<AppIdeaDto>(
        '/api/orchestration/apps',
        { name: payload.name, generalIdea: payload.generalIdea },
        newIdempotencyKey('build-app')
      );
      const phase = await api.post<DeliveryPhaseDto>(
        '/api/orchestration/phases',
        {
          appIdeaId: app.id,
          phaseNumber: 1,
          title: payload.phaseTitle,
          pmPlan: payload.pmPlan
        },
        newIdempotencyKey('build-phase')
      );
      await api.post(`/api/orchestration/apps/${app.id}/run-pipeline`, {});
      return { app, phase };
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['app-workflow'] });
    }
  });
}

export function useSubmitCoderBuild() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (vars: { phaseId: string; summary: string; passed: boolean }) =>
      api.post<DeliveryPhaseDto>(`/api/orchestration/phases/${vars.phaseId}/coder-submit`, {
        buildSummary: vars.summary,
        buildPassed: vars.passed,
        idempotencyKey: newIdempotencyKey('coder')
      }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['app-workflow'] })
  });
}

export function useSubmitQaReview() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (vars: { phaseId: string; score: number; findings: string }) =>
      api.post<DeliveryPhaseDto>(`/api/orchestration/phases/${vars.phaseId}/qa-review`, {
        score: vars.score,
        findings: vars.findings,
        idempotencyKey: newIdempotencyKey('qa')
      }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['app-workflow'] })
  });
}

export function useAdvancePhase() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (vars: { phaseId: string }) =>
      api.post<DeliveryPhaseDto>(
        `/api/orchestration/phases/${vars.phaseId}/advance`,
        {},
        newIdempotencyKey('advance')
      ),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['app-workflow'] })
  });
}
