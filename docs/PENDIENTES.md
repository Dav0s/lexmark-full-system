# Pendientes

Actualizado: 2026-12-02

## Impresiones por usuario desde los PC (unos 30 equipos)

**Enfoque elegido:** sin agente ni scripts nuevos. Endpoint Central prepara los PC y el Monitor lee a
distancia el registro de impresión de cada uno. Aún **no está probado**.

**Detenido porque:** no hay un segundo PC disponible para la prueba. El equipo del Monitor no sirve,
porque no comprueba la lectura remota.

- [ ] Elegir un PC de prueba.
- [ ] Crear una cuenta de dominio sin privilegios de administrador para la lectura.
- [ ] Endpoint Central, configuración **Registry** (Computer), solo para el PC de prueba:
  - Nombre: `Impresiones - habilitar registro`
  - Acción `Write Value`, `HKEY_LOCAL_MACHINE`
  - Sub-Key: `SOFTWARE\Microsoft\Windows\CurrentVersion\WINEVT\Channels\Microsoft-Windows-PrintService/Operational`
  - `REG_DWORD`, `Enabled` = `1`
  - Destino: dominio, filtrado por **un solo** equipo. Usar **Deploy** y reiniciar el PC.
  - El formulario se llenó pero **no se guardó ni se desplegó**.
- [ ] **Group Management:** agregar la cuenta al grupo local *Lectores del registro de eventos*.
- [ ] **Firewall:** permitir *Administración remota de registros de eventos* solo desde la IP del equipo
      del Monitor. Si la consola no permite limitarlo, hacerlo por GPO.
- [ ] Verificar la lectura remota con `Get-WinEvent -ComputerName <PC> -Credential (Get-Credential)`.
- [ ] Programar en el Monitor la lectura de una lista de PC (estado por equipo, tolerar equipos apagados,
      sin guardar el nombre del documento).
- [ ] Comparar las páginas registradas con lo realmente impreso (copias, doble cara).
- [ ] Extender al resto con un **Custom Group**.

## Código
- [ ] Reiniciar el Monitor para que use la versión con SNMP.
- [ ] Revisar la visibilidad del repositorio y los archivos de datos versionados.
