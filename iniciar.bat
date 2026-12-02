@echo off
rem Inicia Monitor y Dashboard y abre el navegador.
rem Para usar tus datos anteriores, quita "rem" de la siguiente linea:
rem set LEXMARK_DATA_DIR=C:\Proyectos\LexmarkMonitor

cd /d "%~dp0"
set ASPNETCORE_URLS=http://localhost:5080

echo Compilando...
dotnet build LexmarkMonitor -v q --nologo || goto :error
dotnet build LexmarkDashboard -v q --nologo || goto :error

start "Lexmark Monitor" cmd /k dotnet run --no-build --project LexmarkMonitor
start "Lexmark Dashboard" cmd /k dotnet run --no-build --project LexmarkDashboard

echo Esperando a que arranque el dashboard...
powershell -NoProfile -Command "for ($i=0; $i -lt 60; $i++) { try { Invoke-WebRequest -UseBasicParsing http://localhost:5080 -TimeoutSec 2 | Out-Null; break } catch { Start-Sleep -Seconds 1 } }"
start "" http://localhost:5080
exit /b 0

:error
echo.
echo Error al compilar. Revisa los mensajes de arriba.
pause
exit /b 1
