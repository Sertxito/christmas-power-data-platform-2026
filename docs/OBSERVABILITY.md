# Observabilidad

## Instrumentación

- **ASP.NET Core y HttpClient:** `AddAspNetCoreInstrumentation` y `AddHttpClientInstrumentation`. Las llamadas HTTP a Azure AI Search y Azure OpenAI aparecen como spans cliente.
- **Microsoft Agent Framework:** `UseOpenTelemetry(sourceName: "ScienceActivityAgent", EnableSensitiveData = false)` sobre el agente. Spans de la ejecución del agente.
- **Spans propios** (`ActivitySource "ScienceActivityAgent"`):
  - `activity.generate` / `activity.adapt`: operación de negocio, `activity.execution_id`, `activity.id`, `activity.experiment_id`.
  - `agent.propose`: correcciones, `agent.tool_calls`, experimento obligatorio, `agent.correction`.
  - `tool.search_experiments` / `tool.get_experiment_details`: nombre, presupuesto, `tool.result_count`, `tool.experiment_id`, errores.
  - `search.experiments.hybrid` / `search.experiments.get_by_id`: índice, top, edad, `search.results`, `search.document_ids`, `search.found`.
  - `embeddings.create`: modelo, dimensiones, longitud de entrada.
  - `catalog.index.upsert`: documentos cargados.
- Fallos inducidos: `demo.induced_delay_ms` (retraso) y `demo.induced_failure` (fallo), en el span de la herramienta.

No se crean spans ficticios. Un span solo existe si la operación ocurrió.

## Recurso y exportación

- `service.name = science-activity-api`.
- Exportación OTLP/gRPC a `OpenTelemetry:Otlp:Endpoint` (por defecto `http://localhost:4317`).
- Aspire Dashboard standalone: UI en `http://localhost:18888`; OTLP del host 4317 → contenedor 18889.

## Atributos seguros

Permitidos: IDs de ejecución, operación, herramienta, modelo, duración, estado, tipo de error, número de resultados, IDs de documentos.

No se registran: prompts completos, respuestas completas del modelo, claves, endpoints ni la pregunta del usuario. `EnableSensitiveData` está en `false`.

## Diagnóstico desde la respuesta

1. La respuesta de la API incluye `traceId` (y `executionId`).
2. En Aspire Dashboard, buscar el `traceId`.
3. Revisar en la traza: la petición HTTP, `agent.propose`, las llamadas al modelo, `tool.*`, `search.*`, `embeddings.create` y los errores (eventos `exception`).

## Limitaciones

- Aspire Dashboard no es una plataforma de monitorización de producción.
- Las convenciones GenAI pueden cambiar; no se dependen de nombres de span no garantizados.
- **No verificado:** que el span del agente y el del cliente de chat no se dupliquen, y que todos los spans de Azure AI Search aparezcan en la traza real. Esto requiere una ejecución con Azure y Docker.
