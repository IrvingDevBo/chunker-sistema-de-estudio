@echo off
REM detener-chunker.bat
REM Detiene el Servicio de Windows de Chunker.
REM Requiere permisos de administrador (clic derecho > Ejecutar como administrador).

sc stop ChunkerApi
echo.
echo Chunker detenido.
echo.
pause
