# Arranca el frontend Angular en http://localhost:4200 (CORS de la API admite este origen).
# Usa el CLI local directamente: npx.ps1 falla en algunos entornos de PowerShell.
$ErrorActionPreference = 'Stop'
$frontend = Resolve-Path (Join-Path $PSScriptRoot '..\src\frontend')

Push-Location $frontend
try { & node (Join-Path $frontend 'node_modules\@angular\cli\bin\ng.js') serve --port 4200 }
finally { Pop-Location }
