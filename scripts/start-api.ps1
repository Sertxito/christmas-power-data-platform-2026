# Arranca la API en http://localhost:5080 (Development).
# Modos: normal (por defecto), latency (retraso de 3 s en la búsqueda), error (fallo inducido en el detalle).
# Para reiniciar en otro modo: Ctrl+C en la terminal de la API y volver a lanzar este script.
param(
    [ValidateSet('normal', 'latency', 'error')]
    [string]$Mode = 'normal'
)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')

$env:ASPNETCORE_URLS = 'http://localhost:5080'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
if (-not $env:AzureSearch__Endpoint) { throw 'Falta AzureSearch__Endpoint. Ver README.md, sección Variables.' }
if (-not $env:AzureOpenAI__Endpoint) { throw 'Falta AzureOpenAI__Endpoint. Ver README.md, sección Variables.' }

$env:DemoFaults__SearchDelayMs = if ($Mode -eq 'latency') { '3000' } else { '0' }
$env:DemoFaults__FailGetExperimentDetails = if ($Mode -eq 'error') { 'true' } else { 'false' }
Write-Output "API en modo '$Mode' (http://localhost:5080)"

Push-Location $root
try { dotnet run --project src/api/ScienceActivityAgent.Api.csproj }
finally { Pop-Location }
