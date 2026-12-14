# Arquitectura

## Flujo

Angular → ASP.NET Core API → agente de Microsoft Agent Framework → herramientas de recuperación → Azure AI Search.
El agente llama al modelo de Azure OpenAI. La API valida, persiste y devuelve el resultado. Los componentes instrumentados exportan telemetría por OTLP/gRPC a Aspire Dashboard.

## Proyectos

| Proyecto | Responsabilidad |
|---|---|
| `src/domain` | Modelos (ficha, propuesta, plan, validación) y `ActivityValidator`. Sin dependencias externas. |
| `src/application` | Puertos (`IActivityAgent`, `IExperimentCatalog`, `IEmbeddingService`, `IActivityRepository`), `ActivityService` (orquestación) y `ActivityPlanBuilder`. |
| `src/infrastructure` | Azure AI Search (índice, búsqueda híbrida, carga), embeddings, SQLite con EF Core, cliente de chat, decorador de fallos de demo. |
| `src/agent` | Agente de Agent Framework, herramientas `search_experiments` y `get_experiment_details`, prompt del sistema. |
| `src/observability` | Configuración de OpenTelemetry: recurso, fuentes y exportador OTLP/gRPC. |
| `src/api` | ASP.NET Core minimal API, OpenAPI, CORS, composición de dependencias y comando `--load-catalog`. |
| `src/frontend` | Angular standalone, signals y HttpClient. |
| `tests/unit` | Pruebas del validador y del orquestador con dobles en memoria. |

Dependencias: `api` → `infrastructure`, `agent`, `observability` → `application` → `domain`.

## Decisiones

- **Lo que decide el modelo:** elegir experimento entre los recuperados, proponer la planificación por bloques, redactar objetivos y adaptaciones pedagógicas.
- **Lo que decide el código:** materiales, instrucciones, seguridad y fuentes se copian de la ficha recuperada. La suma de minutos, la edad, el estado de revisión y la existencia de la ficha se comprueban de forma determinista. El modelo nunca redacta materiales, cantidades ni fuentes.
- **Una corrección:** si la propuesta no supera la validación, el agente recibe los errores una vez y se vuelve a validar. Después se rechaza.
- **Máximo 6 llamadas a herramientas por solicitud**, compartidas entre la propuesta y la corrección.
- **Una ejecución activa** por API (`ExecutionGate`). Una segunda petición recibe 409.
- **Timeout global de 60 s** (`Agent:TimeoutSeconds`). Al agotarse, 504 con `traceId`.
- **Sin streaming.**
- **Sin AppHost ni ServiceDefaults.** Aspire Dashboard es un contenedor standalone.
- **SQLite con EF Core 10** para actividades, parámetros, versiones/adaptaciones, `executionId` y `traceId`. `EnsureCreated`, sin migraciones.
- **Identidad:** `DefaultAzureCredential` en desarrollo. Sin claves en código ni en configuración versionada.

## Límites

- Demo local. No hay despliegue público, ni CORS abierto (solo `http://localhost:4200`).
- Catálogo de 2 fichas, ambas pendientes de revisión humana. El contrato pide 30; el resto no está escrito ni tiene fuentes verificadas.
- Sin producción: Aspire Dashboard no es una plataforma de monitorización de producción.
- Los fallos inducidos (`DemoFaults`) solo se registran en Development.
