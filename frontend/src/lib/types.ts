export type PhaseStatus =
  | 'Planned'
  | 'Built'
  | 'NeedsCoderFix'
  | 'NeedsFix'
  | 'QaPassed'
  | 'Completed';

export interface AppIdeaDto {
  id: string;
  name: string;
  generalIdea: string;
  createdAtUtc: string;
}

export interface DeliveryPhaseDto {
  id: string;
  appIdeaId: string;
  phaseNumber: number;
  title: string;
  pmPlan: string;
  status: PhaseStatus;
  coderBuildSummary: string | null;
  coderBuildPassed: boolean;
  qaScore: number | null;
  qaFindings: string | null;
  needsFixBy: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface AppWorkflowDto {
  appIdea: AppIdeaDto;
  phases: DeliveryPhaseDto[];
}

export interface PhaseTransitionLogDto {
  id: string;
  phaseId: string;
  oldStatus: string;
  newStatus: string;
  changedBy: string;
  changedAtUtc: string;
}
