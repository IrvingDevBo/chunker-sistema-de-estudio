# deploy.ps1
# ---------------------------------------------------------------------------
# QUE:  despliega Chunker en modo "siempre encendido" local, en un comando:
#       1) compila y copia el frontend (reusa build-web.ps1)
#       2) detiene el Servicio de Windows
#       3) publica el backend en Release
#       4) reinicia el servicio
# POR QUE: dejar el ciclo "aplicar mis cambios a la version de uso diario"
#          en un solo paso reproducible (coherente con COMANDOS.md).
# REQUISITO: el servicio 'ChunkerApi' ya debe existir (ver instrucciones de
#            registro con sc create). Ejecutar en PowerShell COMO ADMINISTRADOR
#            (start/stop de servicios lo exige).
# USO:  (admin) .\scripts\deploy.ps1
# ---------------------------------------------------------------------------

$ErrorActionPreference = "Stop"

# --- Config editable ---
$servicio = "ChunkerApi"                 # nombre del Servicio de Windows
$destino  = "C:\chunker\publish"         # carpeta donde se publica el backend
# -----------------------

$raiz    = Split-Path -Parent $PSScriptRoot                 # -> <repo>
$backend = Join-Path $raiz "backend\Chunker.Api"

# 1) build del frontend + copia a wwwroot (reusa el otro script)
Write-Host "==> [1/4] Compilando frontend..." -ForegroundColor Cyan
& (Join-Path $PSScriptRoot "build-web.ps1")

# 2) detener el servicio si esta corriendo (ignora error si ya estaba parado)
Write-Host "==> [2/4] Deteniendo servicio '$servicio'..." -ForegroundColor Cyan
sc.exe stop $servicio | Out-Null
Start-Sleep -Seconds 2

# 3) publicar el backend en Release
Write-Host "==> [3/4] Publicando backend en $destino..." -ForegroundColor Cyan
dotnet publish $backend -c Release -o $destino

# 4) reiniciar el servicio
Write-Host "==> [4/4] Iniciando servicio '$servicio'..." -ForegroundColor Cyan
sc.exe start $servicio | Out-Null

Write-Host "OK: desplegado. Abre http://localhost:5225" -ForegroundColor Green
