# Registra la revisión humana de una ficha. El script NO aprueba por iniciativa propia:
# exige el nombre de la persona revisora y una fuente verificable. Después hay que recargar el catálogo.
param(
    [Parameter(Mandatory = $true)][string]$Id,
    [Parameter(Mandatory = $true)][string]$Reviewer,
    [string]$SourceId,
    [string]$SourceTitle,
    [string]$SourceUrl,
    [string]$SourceType = 'verificada'
)

$ErrorActionPreference = 'Stop'
$file = Join-Path (Resolve-Path (Join-Path $PSScriptRoot '..\data\experiments')) "$Id.json"
if (-not (Test-Path $file)) { throw "No existe la ficha $file." }

$record = Get-Content -Raw -Encoding utf8 $file | ConvertFrom-Json

$url = if ($SourceUrl) { $SourceUrl } else { $record.sourceUrl }
if (-not $url -or -not [Uri]::IsWellFormedUriString($url, [UriKind]::Absolute)) {
    throw 'La ficha no tiene una URL de fuente válida. Indícala con -SourceUrl antes de aprobarla.'
}

if ($SourceId) { $record.sourceId = $SourceId }
if ($SourceTitle) { $record.sourceTitle = $SourceTitle }
$record.sourceUrl = $url
$record.sourceType = $SourceType
$record.reviewStatus = 'reviewed'
$record.reviewedBy = $Reviewer
$record.reviewedAt = (Get-Date).ToUniversalTime().ToString('o')

$record | ConvertTo-Json -Depth 10 | Set-Content -Encoding utf8 $file
Write-Output "Ficha $Id marcada como reviewed por $Reviewer. Recarga el catálogo con scripts/load-catalog.ps1."
