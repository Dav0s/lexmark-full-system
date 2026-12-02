# Lexmark Full System

Sistema para monitorear impresoras Lexmark en red: estado de insumos, contador de impresiones
(por usuario y totales), compras de insumos y reparaciones.

- **LexmarkMonitor** – servicio de consola. Consulta cada impresora (cada 5 min o al recibir señal), guarda estado, historial de contadores y trabajos por usuario.
- **LexmarkDashboard** – web ASP.NET Core MVC (Inicio, Impresoras, Insumos, Impresiones, Reparaciones).

## Requisitos
.NET 10 SDK/runtime. Ambos proyectos deben usar la **misma carpeta de datos**.

## Carpeta de datos
Variable de entorno `LEXMARK_DATA_DIR` o clave `DataDir` en `appsettings.json` (por defecto `%ProgramData%\LexmarkSystem`).
Contiene `printers.json`, `supplies.json`, `repairs.json`, `uploads/` y `Logs/` (`dashboard.json`, `counters.jsonl`, `jobs.jsonl`).

## Ejecutar
```
set LEXMARK_DATA_DIR=C:\Proyectos\LexmarkMonitor
dotnet run --project LexmarkMonitor
dotnet run --project LexmarkDashboard
```

## Contador de impresiones por usuario
1. En el servidor de impresión: `wevtutil sl Microsoft-Windows-PrintService/Operational /e:true`
2. Ejecutar el Monitor como administrador: lee el evento 307 (usuario, documento, impresora, páginas) y lo asocia a la impresora por IP/nombre.
3. Alternativa: importar un CSV (usuario, páginas, fecha, impresora) desde la pantalla *Impresiones*.

El total por equipo se lee del contador de la propia impresora (si el firmware lo expone) y se guarda en un historial para calcular páginas por periodo.
