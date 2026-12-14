# Carga idempotente del catálogo en Azure AI Search.
# Requiere AzureSearch__Endpoint y AzureOpenAI__Endpoint, y az login (DefaultAzureCredential).
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')

if (-not $env:AzureSearch__Endpoint) { throw 'Falta AzureSearch__Endpoint. Ver README.md, sección Variables.' }
if (-not $env:AzureOpenAI__Endpoint) { throw 'Falta AzureOpenAI__Endpoint. Ver README.md, sección Variables.' }

Push-Location $root
try {
    dotnet run --project src/api/ScienceActivityAgent.Api.csproj -- --load-catalog
    if ($LASTEXITCODE -ne 0) { throw "La carga del catálogo terminó con código $LASTEXITCODE." }
}
finally {
    Pop-Location
}
