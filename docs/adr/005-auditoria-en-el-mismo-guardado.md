# ADR-005: El registro de auditoría se escribe en el mismo guardado que el cambio, y es inmutable en tres capas

**Estado:** aceptada (Asignación 4, 2026-11-22; el negocio la usa desde el proyecto final, 2026-11-27).

## Contexto

RF-AUD-01 a 07: cada registro guarda quién, qué, sobre qué, cuándo, el valor anterior y el nuevo; se auditan resoluciones de
solicitudes, documentos, cambios de rol y contraseñas; nadie modifica ni borra el historial; solo el Administrador lo consulta.
La Asignación 4 pide defender en el proyecto final tres cosas: dónde se escribe el registro para que no pueda quedar un cambio
sin él, cómo se representan los valores, y cómo el Core no depende del negocio al auditar.

## Decisión

- **Dónde:** la tabla `auditoria.historial` se mapea en el contexto de cada pieza auditada (Control de acceso, Gestión de
  permisos, Documentos y el negocio) con `MapearHistorialAuditoria()`, y el registro se agrega con
  `HistorialAuditoria.Auditar(...)` antes del mismo `SaveChanges` que el cambio. Solo `AuditoriaDbContext` crea la tabla; las
  otras piezas la excluyen de sus migraciones.
- **Valores:** JSON con nombres de campo y solo lo que cambió; nunca vacío (si no existía, `{"estado":"No existía"}`). Nunca
  una contraseña, su hash ni un código: el campo `contrasena` dice qué pasó con ella.
- **Inmutable en tres capas:** no hay operaciones de edición ni borrado (ni en la pieza ni en la API); el interceptor
  `GuardaHistorial` y `SetAfterSaveBehavior(PropertySaveBehavior.Throw)` en cada columna hacen fallar un guardado que lo
  modifique; y un trigger de PostgreSQL rechaza
  `UPDATE`, `DELETE` y `TRUNCATE`. La migración que lo crea no se puede deshacer.
- **RD-03:** la pieza no depende de ninguna otra; las demás la referencian para escribir. Las entidades del filtro se las pasa
  el host. El negocio audita sus órdenes y ajustes referenciándola él mismo.

## Alternativas descartadas

- **Un servicio de auditoría que guarda aparte, después del cambio.** Si la aplicación cae entre los dos guardados queda un
  cambio sin registro (o un registro de algo que no pasó).
- **Triggers de PostgreSQL que escriben el historial.** No saben quién es el usuario de la sesión ni con qué rol actuó, y la
  regla quedaría fuera del código que se prueba.
- **Que Auditoría dependa de Control de acceso para saber quién actúa.** Control de acceso escribe en Auditoría: sería un
  ciclo. Quien actúa viaja en el propio registro (`QuienActua`).

## Consecuencias

- \+ O se guardan el cambio y su registro, o ninguno; un cambio rechazado no deja registro.
- \+ Ni siquiera con `psql` se puede reescribir la historia.
- − Cada contexto auditado mapea una tabla que no es suya y necesita una migración vacía que solo actualiza el snapshot.
