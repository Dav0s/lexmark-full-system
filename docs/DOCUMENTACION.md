# Lexmark Full System

## 1. Objetivo

Sistema para administrar las impresoras Lexmark de la oficina: estado de insumos, contador de
impresiones, compras de insumos y reparaciones.

## 2. Alcance

### Incluido

| Función | Estado |
|---|---|
| Estado de insumos (tóner, fusor, unidad de imagen, transferencia, desecho), según el modelo | Implementado |
| Alta y baja de impresoras | Implementado |
| Contador total de páginas por impresora (SNMP, con lectura web como respaldo) | Implementado; probado en equipos CX y MX |
| Páginas por periodo según el contador del equipo | Implementado; acumula desde que se guardan lecturas |
| Registro de compras de insumos con factura adjunta | Implementado |
| Registro de reparaciones con documento adjunto | Implementado |
| Stock por empresa, modelo y componente, y registro de componentes usados por equipo | Implementado |
| Detección automática de reemplazos, con confirmación | Implementado; falta comprobarlo con un cambio real |
| Impresiones por usuario desde el equipo donde corre el Monitor (evento 307) | Implementado |
| Importación de impresiones por usuario desde CSV | Implementado |
| Exportación a CSV (estado de impresoras e impresiones) | Implementado |
| Impresiones por usuario leyendo otros PC de la red | **Pendiente** (ver [PENDIENTES.md](PENDIENTES.md)) |

### Fuera de alcance
- Usuario de las fotocopias hechas directamente en la impresora (solo cuentan en el total).
- Cuotas, liberación de impresión con PIN o tarjeta, y cobro.
- Inicio de sesión y roles en el dashboard.
- Captura del tráfico de red hacia las impresoras.

### Modelos
CX725dhe, CX735adse y MX511de. El MX511de usa un lector propio; los demás usan el lector general.

## 3. Tecnologías

| Componente | Tecnología |
|---|---|
| Plataforma | .NET 10 (C#), Windows |
| `LexmarkMonitor` | Aplicación de consola con `BackgroundService` (`Microsoft.Extensions.Hosting` 10.0.10) |
| `LexmarkDashboard` | ASP.NET Core MVC con vistas Razor |
| Interfaz | HTML, CSS (estilo Windows 11), Bootstrap, jQuery |
| Comunicación con impresoras | HTTP (páginas web del equipo) y SNMP v1 (UDP 161) |
| Impresiones por usuario | Registro de eventos de Windows `Microsoft-Windows-PrintService/Operational` |
| Almacenamiento | Archivos JSON y JSON Lines; no usa base de datos |
| Desarrollo | Visual Studio Code (extensión C#), Git |

## 4. Arquitectura

```
Impresoras --HTTP/SNMP--> LexmarkMonitor --archivos--> Carpeta de datos <--> LexmarkDashboard --> Navegador
Registro de impresión --> LexmarkMonitor
```

- El Monitor consulta al iniciar, cada 5 minutos y cuando el Dashboard crea `Logs/update.trigger`.
- Los dos programas deben usar la **misma carpeta de datos**.

### Carpeta de datos
Se toma de la variable `LEXMARK_DATA_DIR`; si no existe, de la clave `DataDir` de `appsettings.json`;
si está vacía, `%ProgramData%\LexmarkSystem`.

| Archivo | Contenido |
|---|---|
| `printers.json` | Impresoras: nombre, empresa, modelo, IP y ubicación |
| `supplies.json` | Compras de insumos |
| `repairs.json` | Reparaciones |
| `movements.json` | Componentes usados y detecciones descartadas |
| `Logs/levels.json` | Último nivel válido de cada componente |
| `Logs/detections.jsonl` | Cambios detectados por el Monitor |
| `uploads/` | Facturas y documentos adjuntos |
| `Logs/dashboard.json` | Último estado de cada impresora |
| `Logs/counters.jsonl` | Historial del contador de páginas |
| `Logs/jobs.jsonl` | Trabajos de impresión por usuario |
| `Logs/jobs.state` | Fecha del último evento leído |

## 5. Instalación y uso

### Requisitos
- SDK de .NET 10: `winget install --id Microsoft.DotNet.SDK.10`
- Acceso por red a las impresoras (TCP 80 y UDP 161).
- SNMP habilitado en las impresoras, con comunidad de lectura `public`.

### Ejecutar
- **Opción simple:** `iniciar.bat`.
- **VS Code:** *Ejecutar y depurar* → **Monitor + Dashboard**.
- **Consola:**
  ```
  dotnet run --project LexmarkMonitor
  dotnet run --project LexmarkDashboard
  ```

Con `iniciar.bat` o VS Code el dashboard queda en http://localhost:5080. Con `dotnet run` se usa el
puerto de `launchSettings.json` (http://localhost:5142).

### Pantallas

| Pantalla | Uso |
|---|---|
| Inicio | Estado de las impresoras y exportación a CSV |
| Impresoras | Agregar o eliminar equipos (nombre, modelo, IP, ubicación) |
| Insumos | Registrar compras (indicando el tipo de componente) y adjuntar facturas |
| Componentes | Confirmar cambios detectados, ver stock y componentes usados por equipo |
| Impresiones | Filtrar por fecha, usuario e impresora; importar y exportar CSV |
| Reparaciones | Registrar, cerrar y eliminar reparaciones |

### Componentes y stock
- Si un nivel sube 20 puntos o más, queda un cambio **por confirmar**.
- Cada impresora y cada compra pertenecen a una empresa del grupo; cada una usa su propio stock.
- Si la empresa del equipo está en 0, un cambio detectado puede tomarse **prestado** de otra. Queda registrado
  quién debe a quién y se salda devolviendo una unidad o marcándolo como saldado.
- Al confirmar se descuenta una unidad de la compra más antigua de la misma empresa, modelo y componente.
- Sin stock no se puede confirmar: primero hay que registrar el insumo y su proveedor.
- Solo suman al stock los insumos con tipo de componente.
- El contenedor de desecho y otros repuestos no se detectan: se cargan manualmente.

### Impresiones por usuario (equipo local)
1. Habilitar el registro (como administrador):
   `wevtutil sl Microsoft-Windows-PrintService/Operational /e:true`
2. Ejecutar el Monitor con permiso para leer ese registro.
3. La impresora se asocia si el puerto de la cola contiene su IP, o si la cola se llama igual que en `printers.json`.

### Importar CSV
Debe tener columnas de usuario y páginas. Fecha, impresora y documento son opcionales.

## 6. Problemas frecuentes

| Síntoma | Causa y solución |
|---|---|
| `Path to shell executable "...\dotnet" does not exist` | Falta el SDK o VS Code no tomó el PATH: instalar y reiniciar VS Code |
| No se puede compilar porque un archivo está en uso | Hay un Monitor o Dashboard en ejecución: detenerlo |
| Contador de páginas vacío | Revisar que SNMP esté habilitado y que UDP 161 no esté bloqueado |
| No aparecen impresiones por usuario | Registro deshabilitado, sin permisos o los trabajos no pasan por ese equipo |

## 7. Seguridad y privacidad
- El dashboard **no tiene inicio de sesión**: mantenerlo en `localhost`. No abrirlo a la red sin agregar autenticación.
- Los archivos adjuntos se sirven en `/files` a quien pueda acceder al dashboard.
- SNMP v1 con comunidad `public` viaja sin cifrar; se usa solo para lectura.
- El registro por usuario puede incluir nombres de documentos. Informar a los usuarios y limitar quién ve esos datos.
- **No publicar datos internos** (IP, números de serie, registros) en un repositorio público.
