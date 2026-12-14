import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivityApiService } from './core/activity-api.service';
import {
  ActivityResponse,
  AdaptActivityRequest,
  GenerateActivityRequest,
  RequestStatus,
  ScientificDepth,
} from './core/activity.models';
import { problemMessage } from './core/problem-message';

const STATUS_LABELS: Record<RequestStatus, string> = {
  preparando: 'Preparando la solicitud…',
  procesando: 'Generando la actividad…',
  completado: 'Actividad generada.',
  error: 'No se pudo completar la solicitud.',
};

@Component({
  selector: 'app-root',
  imports: [ReactiveFormsModule],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly api = inject(ActivityApiService);
  private readonly fb = inject(FormBuilder);

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly depthOptions: { value: ScientificDepth; label: string }[] = [
    { value: 'basic', label: 'Básica' },
    { value: 'intermediate', label: 'Intermedia' },
    { value: 'advanced', label: 'Avanzada' },
  ];

  protected readonly generateForm = this.fb.group({
    topic: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(200)]),
    age: this.fb.nonNullable.control(8, [Validators.required, Validators.min(1)]),
    participants: this.fb.nonNullable.control(20, [Validators.required, Validators.min(1)]),
    durationMinutes: this.fb.nonNullable.control(45, [Validators.required, Validators.min(1)]),
    constraints: this.fb.nonNullable.control(''),
  });

  protected readonly adaptForm = this.fb.group({
    targetAge: this.fb.nonNullable.control(14, [Validators.required, Validators.min(1)]),
    durationMinutes: this.fb.control<number | null>(null, Validators.min(1)),
    scientificDepth: this.fb.nonNullable.control<ScientificDepth>('intermediate'),
    keepExperiment: this.fb.nonNullable.control(true),
  });

  protected readonly activity = signal<ActivityResponse | null>(null);
  protected readonly status = signal<RequestStatus | null>(null);
  protected readonly errorMessage = signal('');
  protected readonly adaptStatus = signal<RequestStatus | null>(null);
  protected readonly adaptError = signal('');

  protected readonly busy = computed(() =>
    this.status() === 'preparando' || this.status() === 'procesando');
  protected readonly adaptBusy = computed(() =>
    this.adaptStatus() === 'preparando' || this.adaptStatus() === 'procesando');
  protected readonly scheduleTotal = computed(() =>
    this.activity()?.schedule.reduce((total, block) => total + block.durationMinutes, 0) ?? 0);

  protected generate(): void {
    if (this.generateForm.invalid) {
      this.generateForm.markAllAsTouched();
      this.errorMessage.set('Revisa los campos marcados antes de generar la actividad.');
      this.status.set('error');
      return;
    }

    const value = this.generateForm.getRawValue();
    const constraints = value.constraints.trim();
    const request: GenerateActivityRequest = {
      topic: value.topic.trim(),
      age: value.age,
      participants: value.participants,
      durationMinutes: value.durationMinutes,
      ...(constraints ? { constraints } : {}),
    };

    this.errorMessage.set('');
    this.status.set('preparando');
    this.status.set('procesando');
    this.api.generate(request).subscribe({
      next: (activity) => {
        this.activity.set(activity);
        this.adaptError.set('');
        this.adaptStatus.set(null);
        this.status.set('completado');
      },
      error: (error: unknown) => {
        this.errorMessage.set(problemMessage(error));
        this.status.set('error');
      },
    });
  }

  protected adapt(): void {
    const current = this.activity();
    if (!current) {
      return;
    }
    if (this.adaptForm.invalid) {
      this.adaptForm.markAllAsTouched();
      this.adaptError.set('Revisa la edad objetivo y la duración antes de adaptar la actividad.');
      this.adaptStatus.set('error');
      return;
    }

    const value = this.adaptForm.getRawValue();
    const request: AdaptActivityRequest = {
      targetAge: value.targetAge,
      scientificDepth: value.scientificDepth,
      keepExperiment: value.keepExperiment,
      ...(value.durationMinutes !== null ? { durationMinutes: value.durationMinutes } : {}),
    };

    this.adaptError.set('');
    this.adaptStatus.set('preparando');
    this.adaptStatus.set('procesando');
    this.api.adapt(current.activityId, request).subscribe({
      next: (adapted) => {
        this.activity.set(adapted);
        this.adaptStatus.set('completado');
      },
      error: (error: unknown) => {
        this.adaptError.set(problemMessage(error));
        this.adaptStatus.set('error');
      },
    });
  }
}
