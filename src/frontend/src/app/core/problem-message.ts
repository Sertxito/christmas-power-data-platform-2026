import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from './activity.models';

// Extrae el mensaje para el usuario de una respuesta ProblemDetails (RFC 9457).
export function problemMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const body = error.error as ProblemDetails | null;
    if (body?.detail) {
      return body.detail;
    }
    if (body?.title) {
      return body.title;
    }
    if (error.status === 0) {
      return 'No se pudo conectar con el servicio. Comprueba que la API está en marcha.';
    }
    return `La API respondió con un error (${error.status}).`;
  }
  return 'Se produjo un error inesperado.';
}
