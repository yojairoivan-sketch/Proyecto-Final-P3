# ADR-007: Los permisos aprobados se leen en cada petición

**Estado:** aceptada (Asignación 2, 2026-10-19; consulta del negocio en la Práctica 3, 2026-10-31).

## Contexto

RF-GP-05: «tras la aprobación, el solicitante puede ejecutar la acción que pidió, sin ninguna intervención manual adicional».
Gestión de permisos y Control de acceso son piezas distintas (ADR-001), sin una transacción común.

## Decisión

- Los permisos otorgados viven en Control de acceso (`control_acceso.permisos_otorgados`), que es quien responde «¿qué puede
  hacer este usuario?». Gestión de permisos los otorga por `IOtorgamientoPermisos` al aprobar.
- La sesión se valida en **cada petición** (`ServicioSesiones.ValidarAsync`) y los permisos se cargan ahí como claims: un
  permiso aprobado sirve en la siguiente petición, con la misma sesión, sin volver a entrar.
- Aprobar es Pendiente → Aprobada (se guarda), otorgar, y Aprobada → Aplicada (el sistema). Si la aplicación cae en medio, la
  solicitud queda Aprobada y `AplicarAprobadasAsync` la termina al arrancar. `Version` es token de concurrencia para que dos
  aprobaciones simultáneas no pasen las dos.
- El negocio no lee nada de eso: para `AjustarExistencia` pregunta a Gestión de permisos con `IPermisosConcedidos`, que
  responde sí o no.

## Alternativas descartadas

- **Meter los permisos en un token firmado (JWT).** El permiso recién aprobado no serviría hasta emitir otro token: hay que
  volver a iniciar sesión, que es justo la «intervención manual» que RF-GP-05 prohíbe.
- **Que Gestión de permisos escriba en las tablas de Control de acceso.** Dos piezas compartiendo tablas son una sola.

## Consecuencias

- \+ Aprobar surte efecto de inmediato, y desactivar un usuario o cerrar su sesión también.
- − Una consulta a la base por petición para validar la sesión; con el volumen de un negocio pequeño no se nota.
- − Sin transacción entre piezas, hace falta la recuperación al arrancar para las solicitudes que quedaron Aprobadas.
