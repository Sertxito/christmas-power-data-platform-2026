import { HttpErrorResponse } from '@angular/common/http';
import { problemMessage } from './problem-message';

describe('problemMessage', () => {
  it('prefers the ProblemDetails detail', () => {
    const error = new HttpErrorResponse({
      status: 422,
      error: { title: 'Validación fallida', detail: 'El experimento no está revisado.' },
    });
    expect(problemMessage(error)).toBe('El experimento no está revisado.');
  });

  it('falls back to the ProblemDetails title', () => {
    const error = new HttpErrorResponse({ status: 500, error: { title: 'Error interno' } });
    expect(problemMessage(error)).toBe('Error interno');
  });

  it('explains a connection failure when there is no status', () => {
    const error = new HttpErrorResponse({ status: 0, error: null });
    expect(problemMessage(error)).toContain('No se pudo conectar');
  });

  it('returns a generic message for unknown errors', () => {
    expect(problemMessage(new Error('boom'))).toBe('Se produjo un error inesperado.');
  });
});
