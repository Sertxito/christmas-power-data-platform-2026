# Funcional

## Casos de uso

1. **Generar actividad.** Entrada: tema, edad (3–18), participantes (1–40), duración (10–240 min), restricciones opcionales. Salida: plan completo con `executionId`, `traceId`, duración y estado.
2. **Adaptar actividad.** Entrada: edad objetivo, duración opcional, profundidad (`basic`, `intermediate`, `advanced`), `keepExperiment`. Con `keepExperiment: true`, el experimento, los materiales y las instrucciones se conservan.
3. **Consultar actividad.** Devuelve la actividad persistida con su validación.

## Contrato de respuesta

Campos principales: `activityId`, `title`, `topic`, `age`, `participants`, `durationMinutes`, `experimentId`, `learningObjectives`, `materials` (nombre, cantidad, unidad, notas, referencia), `instructions`, `schedule` (bloques con nombre, duración, descripción, objetivo), `pedagogicalAdaptation`, `safety`, `sources`, `validation` (estado, advertencias, errores, `humanReviewRequired`), `executionId`, `traceId`, `durationMs`, `status`.

Errores: ProblemDetails (RFC 9457) con `traceId` y, cuando aplica, `executionId`, `code`, `errors` y `warnings`.

| HTTP | Cuándo |
|---|---|
| 200 | Actividad generada o adaptada (puede llevar advertencias). |
| 400 | Entrada fuera de rango. |
| 404 | Actividad no encontrada. |
| 409 | Ya hay una ejecución activa. |
| 422 | La propuesta no supera la validación. Incluye `errors`. |
| 502 | Fallo de dependencia externa o de la ficha. Incluye `traceId`. |
| 504 | Timeout de 60 s. Incluye `traceId`. |

## Validaciones (deterministas, `ActivityValidator`)

- Experimento existente y con `reviewStatus = reviewed`.
- La propuesta apunta al experimento recuperado.
- Con `keepExperiment`, el experimento no cambia.
- Edad dentro del rango del experimento (`minimumAge`–`maximumAge`).
- Participantes entre 1 y 40; duración entre 10 y 240 minutos.
- Cada bloque de planificación con duración positiva, y **la suma de bloques igual a la duración exacta**.
- Objetivos presentes; en adaptación, preguntas presentes.
- Materiales, recomendaciones de seguridad y fuente verificable presentes en la ficha.
- Si la duración solicitada difiere de la del experimento aislado, es una **advertencia**, no un error: la duración corresponde a la actividad completa.
- `humanReviewRequired` es siempre `true`.

## Adaptación

Con `keepExperiment: true`, la propuesta debe usar el mismo `experimentId` (error `EXPERIMENT_CHANGED` si no). Los materiales y las instrucciones se toman de la misma ficha. Si la edad objetivo queda fuera del rango del experimento, la validación lo indica como error explicado (`AGE_OUT_OF_RANGE`). No se cambia de experimento en silencio.

## Estados de la interfaz

`preparando`, `procesando`, `completado`, `error`. No se muestran etapas internas.
