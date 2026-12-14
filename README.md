# Science Activity Agent

Generación de actividades científicas a partir de un catálogo revisado, con agente de Microsoft Agent Framework, Azure AI Search, Azure OpenAI y observabilidad con OpenTelemetry en Aspire Dashboard.

Estado: **código compilado y con pruebas unitarias en verde. La integración con Azure AI Search, Azure OpenAI y Aspire Dashboard se ha ejecutado en un entorno de desarrollo**: generación, adaptación, validación, persistencia y trazas comprobadas. El catálogo tiene 30 fichas de ejemplo marcadas como `reviewed`. Esa marca confirma la aprobación de la fuente, no una revisión pedagógica ni de seguridad: materiales, cantidades e instrucciones no están revisados. Es una demo técnica; no usar estas actividades con niños ni en casa.

## Requisitos

- .NET SDK 10.0.401 (fijado en `global.json`).
- Node.js 24.x (Angular CLI 22.3.0 exige `^24.15.0` en la línea 24).
- Azure CLI con sesión iniciada (`az login`). Identidad: `DefaultAzureCredential`.
- Docker Desktop **o Podman** (solo para Aspire Dashboard). Los scripts usan Docker si está instalado y Podman si no.
- Los scripts son `.ps1`: PowerShell 7 (`pwsh`) funciona en Windows, macOS y Linux. Las líneas `$env:VAR = 'valor'` equivalen a `export VAR=valor` en Bash. El flujo está probado en Windows.
- Recursos Azure en tu suscripción: Azure AI Search y Azure OpenAI con los despliegues `gpt-4.1` y `text-embedding-3-small`. Se crean con el template de `infra/bicep/` (ver la siguiente sección).

## Aprovisionamiento de Azure

El template `infra/bicep/main.bicep` crea en tu suscripción:

- Azure AI Search (tier Free, Entra ID habilitado con `http403` ante tokens sin permiso).
- Azure OpenAI (kind OpenAI, S0, solo Entra ID) con `gpt-4.1` 2025-04-14 y `text-embedding-3-small` v1, ambos en GlobalStandard.
- Los roles RBAC para quien despliega: Search Index Data Contributor, Search Service Contributor y Cognitive Services OpenAI User.

```powershell
az login
az account set --subscription "<tu suscripción>"
az group create -n rg-science-activity-demo -l swedencentral
az deployment group create -g rg-science-activity-demo -f infra/bicep/main.bicep -p baseName=sciact

# Salidas: searchEndpoint y openAiEndpoint. Usarlas como variables de entorno:
$env:AzureSearch__Endpoint = '<searchEndpoint>'
$env:AzureOpenAI__Endpoint = '<openAiEndpoint>'
```

Notas:
- Azure AI Search Free: solo una instancia Free por suscripción. Si ya existe, el despliegue falla; usar otra suscripción o cambiar el SKU en el template.
- Los modelos deben tener cuota en GlobalStandard en la región elegida. `swedencentral` es la región con la que se verificó.
- Este template está validado con `az bicep build` y `az bicep lint`. El despliegue completo en una suscripción nueva aún no está probado de extremo a extremo.

## Variables

| Variable | Obligatoria | Ejemplo |
|---|---|---|
| `AzureSearch__Endpoint` | Sí | `https://mi-search.search.windows.net` |
| `AzureSearch__IndexName` | No (`science-experiments-v1`) | |
| `AzureOpenAI__Endpoint` | Sí | `https://mi-openai.openai.azure.com` |
| `AzureOpenAI__ChatDeployment` | No (`gpt-4.1`) | |
| `AzureOpenAI__EmbeddingDeployment` | No (`text-embedding-3-small`) | |
| `ConnectionStrings__Activities` | No (`data/activities.db`) | |
| `OpenTelemetry__Otlp__Endpoint` | No (`http://localhost:4317`) | |
| `DemoFaults__SearchDelayMs` | No (0). Solo Development | `3000` |
| `DemoFaults__FailGetExperimentDetails` | No (false). Solo Development | `true` |

Las variables se pasan por entorno; nunca se guardan en el repositorio.

## Instalación y ejecución

```powershell
# 1. Backend: restaurar y compilar
dotnet build ScienceActivityAgent.slnx

# 2. Pruebas unitarias (sin llamadas externas)
dotnet test tests/unit/ScienceActivityAgent.Tests.Unit.csproj

# 3. Cargar el catálogo en el índice (idempotente; requiere el aprovisionamiento y las variables)
./scripts/load-catalog.ps1

# 4. Arrancar Aspire Dashboard (Docker en marcha)
./scripts/start-dashboard.ps1

# 5. Arrancar API (http://localhost:5080) y frontend (http://localhost:4200)
./scripts/start-api.ps1
./scripts/start-frontend.ps1

# 6. Comprobar el entorno
./scripts/preflight.ps1
```

Frontend: antes del paso 5, instalar sus dependencias una vez: `cd src/frontend && npm ci` (usa el lockfile). `start-frontend.ps1` necesita esa carpeta `node_modules`.

## Reproducir las demos

El guion completo, con las peticiones exactas y los resultados de referencia, está en `docs/DEMO-RUNBOOK.md`. Para un entorno nuevo:

1. Aprovisionar Azure (sección «Aprovisionamiento de Azure») y definir `AzureSearch__Endpoint` y `AzureOpenAI__Endpoint`.
2. `./scripts/load-catalog.ps1` (debe cargar 30 documentos).
3. `./scripts/start-dashboard.ps1`, `./scripts/start-api.ps1` y `./scripts/start-frontend.ps1`.
4. `./scripts/preflight.ps1` sin ERROR.
5. Demo 1 y demo 2 según el runbook. Los fallos de la demo 2 son inducidos: `./scripts/start-api.ps1 -Mode latency` o `-Mode error`, o las variables `DemoFaults__*` directamente.

## Revisión humana de fichas

Ninguna ficha se marca `reviewed` por iniciativa del modelo ni de los scripts. Tras revisar una ficha con una persona:

```powershell
./scripts/approve-experiment.ps1 -Id exp-volcanes-001 -Reviewer "Nombre de la persona" -SourceId "..." -SourceTitle "..." -SourceUrl "https://..."
./scripts/load-catalog.ps1
```

El script se niega si la ficha no tiene una URL de fuente válida.

## Endpoints

- `POST /api/activities` — generar.
- `POST /api/activities/{id}/adapt` — adaptar (`keepExperiment: true` conserva el experimento).
- `GET /api/activities/{id}` — consultar una actividad persistida.
- `GET /api/health`, `GET /api/health/dependencies`.
- OpenAPI: `http://localhost:5080/openapi/v1.json`.

## Troubleshooting

- **`Azure AI Search índice ... 403`**: la identidad no tiene rol de lectura sobre el índice. Asignar Search Index Data Reader.
- **`El índice ... tiene N dimensiones`**: el índice fue creado con otro modelo de embeddings. Requiere migración controlada: índice nuevo y recarga.
- **502 con `traceId`**: fallo de una dependencia. Buscar el `traceId` en Aspire Dashboard.
- **422 con errores de validación**: la propuesta no cumple las reglas (suma de minutos, edad, ficha sin revisar). Ver `errors` en la respuesta.
- **409**: ya hay una actividad generándose. Esperar a que termine.
- **`403` justo después del aprovisionamiento**: los roles RBAC tardan unos minutos en aplicarse. Esperar y volver a intentar.
- **`dotnet`, `node` o `az` no se reconocen**: instalar la herramienta y abrir una terminal nueva para que cargue el PATH.
- **`start-frontend.ps1` no arranca o no encuentra `node_modules`**: ejecutar `npm ci` en `src/frontend`.
- **`Falta AzureSearch__Endpoint`**: definir las variables de la sección anterior en la sesión que lanza el script.

## Documentación

- `docs/ARCHITECTURE.md` — decisiones, componentes, flujo y límites.
- `docs/FUNCTIONAL.md` — casos de uso, contratos y validaciones.
- `docs/SEARCH.md` — índice, embeddings, carga y búsqueda.
- `docs/OBSERVABILITY.md` — instrumentación, atributos, OTLP y diagnóstico.
- `docs/DEMO-RUNBOOK.md` — guion de las dos demos.
- `docs/VERSIONS.md` — versiones verificadas y desviaciones.
- [`docs/Encontré_el_experimento_perfecto.pdf`](docs/Encontr%C3%A9_el_experimento_perfecto.pdf) — sesión de presentación del experimento.
