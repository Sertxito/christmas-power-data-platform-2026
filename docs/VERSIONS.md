# VERSIONS

Matriz de versiones verificada contra los registros oficiales (NuGet y npm) el 2026-12-09.
Cada versión está fijada en `global.json`, `Directory.Packages.props` (NuGet, gestión central) o `package.json` del frontend.

## Entorno local comprobado

| Componente | Versión instalada | Fuente |
|---|---|---|
| .NET SDK | 10.0.401 | `dotnet --list-sdks` |
| Node.js | 24.22.0 | `node --version` |
| npm | 11.19.1 | `npm --version` |
| Azure CLI | 2.80.0 | `az --version` |
| Docker | No disponible (daemon parado) | `docker info` |

## Versiones fijadas (backend)

| Área | Paquete / imagen | Versión fijada | Nota |
|---|---|---|---|
| Runtime | .NET | 10.0 (LTS) | `global.json` con `rollForward: latestFeature` |
| Agente | `Microsoft.Agents.AI` | 1.26.0 | Ver «Desviaciones» |
| Modelo | `Microsoft.Extensions.AI.OpenAI` | 10.10.0 | Línea 10.10.x, igual que Agent Framework 1.26.0 |
| Modelo | `Azure.AI.OpenAI` | 2.1.0 | Última estable publicada |
| Search | `Azure.Search.Documents` | 12.1.0 | Última estable publicada |
| Identidad | `Azure.Identity` | 1.21.0 | Última estable publicada |
| Persistencia | `Microsoft.EntityFrameworkCore.Sqlite` | 10.0.16 | EF Core 10 según el contrato |
| Extensions | `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions`, `Microsoft.Extensions.Options`, `Microsoft.Extensions.Options.ConfigurationExtensions`, `Microsoft.Extensions.Configuration.Abstractions` | 10.0.16 | Línea 10.0.x para .NET 10 |
| OpenAPI | `Microsoft.AspNetCore.OpenApi` | 10.0.16 | Con 10.0.6 aparecía NU1903 (Microsoft.OpenApi 2.0.0); 10.0.16 no |
| Observabilidad | `OpenTelemetry.Extensions.Hosting` | 1.21.0 | |
| Observabilidad | `OpenTelemetry.Exporter.OpenTelemetryProtocol` | 1.21.0 | OTLP/gRPC |
| Observabilidad | `OpenTelemetry.Instrumentation.AspNetCore` | 1.21.0 | |
| Observabilidad | `OpenTelemetry.Instrumentation.Http` | 1.21.0 | |
| Tests | `xunit` / `xunit.runner.visualstudio` / `Microsoft.NET.Test.Sdk` / `coverlet.collector` | 2.9.3 / 3.1.4 / 17.14.1 / 6.0.4 | |
| Dashboard | `mcr.microsoft.com/dotnet/aspire-dashboard` | 9.5 | Tag comprobado en MCR (existen `9.5` y `9.5.2`) |

## Versiones fijadas (frontend)

| Área | Paquete | Versión fijada | Nota |
|---|---|---|---|
| Frontend | `@angular/core` / `@angular/cli` | 22.3.2 / 22.3.0 | Última estable publicada en npm |
| Frontend | `@angular/build` / `@angular/compiler-cli` | 22.3.0 / 22.3.2 | Mismo rango que core; `@angular/build` 22.3.0 es la última publicada |
| Frontend | `typescript` | 6.0.2 | Peer de `@angular/build` 22.3.0: `>=6.0 <6.1` |
| Frontend | `rxjs` / `tslib` | 7.8.2 / 2.8.1 | |
| Frontend | `vitest` / `jsdom` / `prettier` | 5.1.2 / 31.0.1 / 3.10.2 | Runner de `ng test` (scaffold de Angular 22) |
| Frontend | Node compatible con Angular CLI 22.3.0 | `^22.22.3 \|\| ^24.15.0 \|\| >=26.0.0` | Node 24.22.0 cumple |

## Desviaciones respecto al contrato

- **Agent Framework 1.26.0 y no 1.29.0.** El contrato cita 1.13.0. La última publicada (1.29.0) depende de la línea Microsoft.Extensions 11.x, que incluye `net11.0`. Para mantener el stack en .NET 10 LTS se fija 1.26.0, la versión más reciente cuyas dependencias son 10.x.
- **EF Core 10.** EF Core 11 está publicado (11.0.1), pero el contrato exige EF Core 10 sobre .NET 10.
- **Sin `Microsoft.EntityFrameworkCore.Design`.** No se usan migraciones: la base se crea con `EnsureCreated`.

## Recursos Azure (lo que despliega `infra/bicep/main.bicep`)

- Azure AI Search: tier Free, Entra ID habilitado (`aadOrApiKey`, fallo `http403`). El tier por defecto solo aceptaba API key y devolvía 403 a tokens de Entra.
- Azure OpenAI (kind OpenAI, S0, subdominio personalizado, `disableLocalAuth`): despliegues `gpt-4.1` 2025-04-14 (GlobalStandard, capacidad 10) y `text-embedding-3-small` v1 (GlobalStandard, capacidad 50). `Standard` no está disponible para el embedding en swedencentral.
- RBAC para quien despliega: Search Index Data Contributor y Search Service Contributor sobre el servicio de búsqueda; Cognitive Services OpenAI User sobre la cuenta.
- Verificado en el entorno de desarrollo: carga del catálogo (embeddings generados con Entra ID) e índice consultable. El despliegue completo del template en una suscripción nueva aún no se ha probado.

## Pendiente de verificación en ejecución

- Revisión humana: las 30 fichas están `reviewed` con revisor `sergio.hierro.cinos@avanade.com`, según la aprobación del usuario. Las fuentes son páginas de Wikipedia comprobadas con WebFetch; respaldan los conceptos, no los materiales ni la seguridad.
- Aspire Dashboard: ejecutado con Podman 5.8.1 (imagen `9.5`). Las trazas de la API llegan y muestran sus spans.
- Demo 2 (latencia y error inducidos): verificada en la respuesta de la API y en Aspire.
- Frontend: probado en el navegador contra la API real (generar volcanes).
- Capturas de contingencia en `docs/capturas/` (ensayo de 2026-12-09). Pendiente: un ensayo completo con público.

Estos puntos están verificados en el entorno de desarrollo. No se declaran verificados más allá de lo descrito.


