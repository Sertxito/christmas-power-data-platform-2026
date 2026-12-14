# Preflight de la demo. Estados: OK, WARN, ERROR. No inventa resultados: lo que no se puede comprobar aquí se marca WARN.
$ErrorActionPreference = 'Continue'
$results = New-Object System.Collections.Generic.List[object]

function Add-Check($name, $status, $detail) {
    $results.Add([pscustomobject]@{ Check = $name; Status = $status; Detail = $detail })
}

function Test-Command($name) {
    $cmd = Get-Command $name -ErrorAction SilentlyContinue
    if ($cmd) { Add-Check $name 'OK' $cmd.Source } else { Add-Check $name 'ERROR' 'No está en PATH.' }
}

function Test-Port($port) {
    foreach ($hostName in '127.0.0.1', 'localhost') {
        $client = New-Object System.Net.Sockets.TcpClient
        try {
            $async = $client.BeginConnect($hostName, $port, $null, $null)
            if ($async.AsyncWaitHandle.WaitOne(1000) -and $client.Connected) { return $true }
        }
        catch { }
        finally { $client.Close() }
    }
    return $false
}

Test-Command 'dotnet'
Test-Command 'node'
Test-Command 'az'

$engine = if (Get-Command docker -ErrorAction SilentlyContinue) { 'docker' } elseif (Get-Command podman -ErrorAction SilentlyContinue) { 'podman' } elseif (Test-Path 'C:\Program Files\RedHat\Podman\podman.exe') { 'C:\Program Files\RedHat\Podman\podman.exe' } else { $null }
if ($engine) {
    & $engine info --format '{{.Host.OS}}' *> $null
    if ($LASTEXITCODE -eq 0) { Add-Check 'contenedores' 'OK' "$engine activo." } else { Add-Check 'contenedores' 'WARN' "$engine instalado pero no responde. Aspire Dashboard no arrancará." }
}
else { Add-Check 'contenedores' 'WARN' 'Ni Docker ni Podman instalados. Aspire Dashboard no arrancará.' }

try {
    $account = az account show --query user.name -o tsv 2>$null
    if ($LASTEXITCODE -eq 0 -and $account) { Add-Check 'az login' 'OK' $account } else { Add-Check 'az login' 'ERROR' 'Ejecuta az login.' }
}
catch { Add-Check 'az login' 'ERROR' 'Azure CLI no responde.' }

foreach ($var in 'AzureSearch__Endpoint', 'AzureOpenAI__Endpoint') {
    if (Get-Item "env:$var" -ErrorAction SilentlyContinue) { Add-Check "env $var" 'OK' 'Definida.' } else { Add-Check "env $var" 'ERROR' 'No definida.' }
}

try {
    $health = Invoke-RestMethod -Uri 'http://localhost:5080/api/health' -TimeoutSec 5
    Add-Check 'API /api/health' 'OK' "status=$($health.status)"
}
catch { Add-Check 'API /api/health' 'ERROR' 'La API no responde en http://localhost:5080. Ejecuta scripts/start-api.ps1.' }

try {
    $deps = Invoke-RestMethod -Uri 'http://localhost:5080/api/health/dependencies' -TimeoutSec 60
    $search = $deps.azureAiSearch
    if ($search.status -eq 'ok') {
        Add-Check 'Azure AI Search índice' 'OK' "$($search.index): $($search.documents) documentos, $($search.fields) campos."
        if ($search.documents -lt 1) { Add-Check 'Catálogo cargado' 'ERROR' 'El índice está vacío. Ejecuta scripts/load-catalog.ps1.' }
    }
    else { Add-Check 'Azure AI Search índice' 'ERROR' "Estado: $($search.status) $($search.code)$($search.type). Revisa la identidad (Search Index Data Reader) y el índice." }
    Add-Check 'SQLite' $deps.sqlite.status ''
    Add-Check 'Azure OpenAI configuración' $(if ($deps.azureOpenAi.status -eq 'configured') { 'OK' } else { 'ERROR' }) "chat=$($deps.azureOpenAi.chatDeployment), embeddings=$($deps.azureOpenAi.embeddingDeployment)"
}
catch { Add-Check 'API /api/health/dependencies' 'ERROR' 'No se pudo consultar.' }

Add-Check 'Modelo y embeddings (llamada real)' 'WARN' 'No probado por este script. Comprobar generando una actividad desde la API.'

if (Test-Port 4200) { Add-Check 'Frontend :4200' 'OK' 'Escuchando.' } else { Add-Check 'Frontend :4200' 'WARN' 'No escucha. Ejecuta scripts/start-frontend.ps1.' }
if (Test-Port 4317) { Add-Check 'OTLP gRPC :4317' 'OK' 'Escuchando.' } else { Add-Check 'OTLP gRPC :4317' 'WARN' 'Sin receptor OTLP. Las trazas no llegarán a Aspire.' }
if (Test-Port 18888) { Add-Check 'Aspire Dashboard :18888' 'OK' 'Escuchando.' } else { Add-Check 'Aspire Dashboard :18888' 'WARN' 'No escucha. Ejecuta scripts/start-dashboard.ps1.' }

Add-Check 'Traza correlacionada en Aspire' 'WARN' 'No probado automáticamente. Verificar: copiar traceId de una respuesta y buscarlo en http://localhost:18888.'

$results | Format-Table -AutoSize
$errors = @($results | Where-Object { $_.Status -eq 'ERROR' }).Count
if ($errors -gt 0) { Write-Output "$errors comprobación(es) en ERROR."; exit 1 }
Write-Output 'Sin errores bloqueantes. Revisa los WARN antes de la demo.'
