@echo off
REM iniciar-chunker.bat
REM Arranca el Servicio de Windows de Chunker sin entrar a services.msc.
REM Requiere permisos de administrador (clic derecho > Ejecutar como administrador).

sc start ChunkerApi
echo.
echo Chunker iniciado. Abre http://localhost:5225
echo.
pause
