# Arranca Aspire Dashboard standalone. UI en 18888; OTLP/gRPC del host 4317 -> contenedor 18889.
# Usa Docker si está disponible; si no, Podman. Acceso sin autenticación solo para demo local.
$ErrorActionPreference = 'Stop'

$engine = if (Get-Command docker -ErrorAction SilentlyContinue) { 'docker' } elseif (Get-Command podman -ErrorAction SilentlyContinue) { 'podman' } elseif (Test-Path 'C:\Program Files\RedHat\Podman\podman.exe') { 'C:\Program Files\RedHat\Podman\podman.exe' } else { throw 'No hay Docker ni Podman instalados.' }

& $engine info *> $null
if ($LASTEXITCODE -ne 0) { throw "$engine no responde. Si usas Podman: podman machine start podman-machine-default" }

& $engine rm -f science-aspire-dashboard *> $null

& $engine run --rm -d --name science-aspire-dashboard `
    -p 18888:18888 `
    -p 4317:18889 `
    -e ASPIRE_DASHBOARD_UNSECURED_ALLOW_ANONYMOUS=true `
    mcr.microsoft.com/dotnet/aspire-dashboard:9.5
if ($LASTEXITCODE -ne 0) { throw "$engine run terminó con código $LASTEXITCODE. ¿Está el motor de contenedores en marcha?" }
Write-Output "Aspire Dashboard ($engine): http://localhost:18888"
