# build-web.ps1
# ---------------------------------------------------------------------------
# QUE:  compila el frontend (Vite) y copia el resultado a wwwroot del backend.
# POR QUE: en el modo "siempre encendido" el backend sirve la web ya compilada
#          desde un solo proceso/puerto (decision D-31 del PRD Fase 5). Asi
#          basta con tener el backend vivo (como Servicio de Windows) para
#          usar Chunker; no hace falta levantar Vite.
# USO:  desde cualquier carpeta ->  .\scripts\build-web.ps1
# ---------------------------------------------------------------------------

$ErrorActionPreference = "Stop"   # si cualquier paso falla, detener el script

# Rutas calculadas a partir de la ubicacion del script.
# Se asume que este archivo vive en <repo>\scripts\build-web.ps1
$raiz     = Split-Path -Parent $PSScriptRoot          # -> <repo>
$frontend = Join-Path $raiz "frontend"
$wwwroot  = Join-Path $raiz "backend\Chunker.Api\wwwroot"

Write-Host "==> Compilando frontend (npm run build)..." -ForegroundColor Cyan
Push-Location $frontend
try {
    npm run build
}
finally {
    Pop-Location
}

# npm no detiene el script con $ErrorActionPreference: un build roto solo deja
# $LASTEXITCODE distinto de 0. Sin este corte, se seguiria limpiando wwwroot y
# copiando un dist viejo, y el mensaje "OK" seria mentira.
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: el build del frontend fallo (codigo $LASTEXITCODE). wwwroot no se toco." -ForegroundColor Red
    exit 1
}

Write-Host "==> Limpiando wwwroot anterior..." -ForegroundColor Cyan
if (Test-Path $wwwroot) {
    Remove-Item -Recurse -Force "$wwwroot\*"
}
else {
    New-Item -ItemType Directory -Path $wwwroot | Out-Null
}

Write-Host "==> Copiando build (dist) a wwwroot..." -ForegroundColor Cyan
Copy-Item -Recurse -Force "$frontend\dist\*" $wwwroot

Write-Host "OK: frontend compilado y copiado a wwwroot." -ForegroundColor Green
Write-Host "    Ahora el backend en http://localhost:5225 sirve la web." -ForegroundColor Green
