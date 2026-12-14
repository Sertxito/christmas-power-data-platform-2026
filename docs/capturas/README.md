# Capturas de contingencia

**Son capturas de un ensayo del 2026-12-09, no una ejecución en vivo.** Úsalas como plan B si falla la demo en directo.

| Archivo | Demo | Qué muestra |
|---|---|---|
| `demo1-generar-volcanes-CAPTURA.png` | 1 | Actividad de volcanes generada en el frontend: aviso de demo técnica, experimento `exp-volcanes-001`, materiales, planificación (45/45 min), seguridad, fuentes, Trace ID. |
| `demo2-latencia-3s-CAPTURA.png` | 2 | Traza en Aspire con retraso inducido de 3 s: `tool.search_experiments` 7,57 s frente a `search.experiments.hybrid` 4,55 s. |
| `demo2-error-inducido-CAPTURA.png` | 2 | Traza en Aspire con fallo inducido en `get_experiment_details`: span `tool.get_experiment_details` y raíz en error, respuesta 502 `EXPERIMENT_DETAILS_UNAVAILABLE`. |

Etiquetar siempre el retraso y el fallo como inducidos al enseñarlos.
