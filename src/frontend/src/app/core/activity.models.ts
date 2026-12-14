// Contrato de la API (JSON camelCase). Espejo de los DTO del backend.

export type ScientificDepth = 'basic' | 'intermediate' | 'advanced';

export interface GenerateActivityRequest {
  topic: string;
  age: number;
  participants: number;
  durationMinutes: number;
  constraints?: string;
}

export interface AdaptActivityRequest {
  targetAge: number;
  durationMinutes?: number;
  scientificDepth: ScientificDepth;
  keepExperiment: boolean;
}

export interface MaterialItem {
  name: string;
  quantity: string;
  unit: string;
  notes: string;
  sourceReference: string;
}

export interface ScheduleBlock {
  name: string;
  durationMinutes: number;
  description: string;
  objective: string;
}

export interface PedagogicalAdaptation {
  language: string;
  scientificDepth: string;
  questions: string[];
  dynamics: string[];
}

export interface SafetyInfo {
  precautions: string[];
  supervision: string;
  restrictions: string[];
}

export interface SourceReference {
  id: string;
  title: string;
  url: string;
  section: string;
}

export interface ValidationError {
  code: string;
  message: string;
}

export interface ValidationInfo {
  status: 'ok' | 'warning' | 'error';
  warnings: string[];
  errors: ValidationError[];
  humanReviewRequired: boolean;
}

export interface ActivityResponse {
  activityId: string;
  title: string;
  topic: string;
  age: number;
  participants: number;
  durationMinutes: number;
  experimentId: string;
  learningObjectives: string[];
  materials: MaterialItem[];
  instructions: string[];
  schedule: ScheduleBlock[];
  pedagogicalAdaptation: PedagogicalAdaptation;
  safety: SafetyInfo;
  sources: SourceReference[];
  validation: ValidationInfo;
  executionId: string;
  traceId: string;
  durationMs: number;
  status: 'completed' | 'failed';
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
}

// Estados verificables de la interfaz. No se añaden etapas internas.
export type RequestStatus = 'preparando' | 'procesando' | 'completado' | 'error';
