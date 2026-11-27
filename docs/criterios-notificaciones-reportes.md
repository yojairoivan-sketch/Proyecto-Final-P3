# Criterios de aceptación — Notificaciones, cola de correos y reportes (Práctica 5)

Escritos **antes** de delegar. El trabajo del agente se acepta solo si cada criterio se cumple. Cada uno se
comprueba con la API (`http://localhost:8080/api`, con la sesión en `Authorization: Bearer <token>`), con
Mailpit (`/correo/`) o con la base (`docker compose exec db psql -U inventario -d inventario`).

Usuarios de referencia: **A1** y **A2** son Administradores activos; **E1** y **E2** son Estándar activos;
**AX** es un Administrador desactivado.

## Notificaciones (pieza 4)

| # | Requisito | Dado | Cuando | Entonces |
|---|---|---|---|---|
| N-01 | RF-NOT-01 | A1, A2, AX, E1 y E2 | E1 crea una solicitud de permiso | A1 y A2 tienen cada uno **una** notificación nueva sin leer que nombra a E1 y el permiso; AX, E1 y E2 no tienen ninguna nueva. |
| N-02 | RF-NOT-02 | una solicitud Pendiente de E1 | A1 la aprueba | E1 tiene una notificación nueva sin leer que dice «aprobada» y el permiso; A1, A2 y E2 no reciben ninguna por esto. |
| N-03 | RF-NOT-02 | una solicitud Pendiente de E1 | A1 la rechaza con el motivo «No aplica» | E1 tiene una notificación nueva que dice «rechazada» e incluye el texto «No aplica». |
| N-04 | RF-NOT-02 | una solicitud que A1 intenta resolver | la resolución se rechaza (por ejemplo, rechazar sin motivo, o una transición fuera de la tabla) | nadie recibe una notificación nueva. |
| N-05 | RF-NOT-03 | una orden de compra en estado Enviada | E1 la pasa a Recibida | A1 y A2 tienen una notificación nueva que dice el número de la orden, el proveedor y que se recibió; E1 y E2 no. Los pasos para provocarlo están en la sección «Notificaciones» del README. |
| N-06 | RF-NOT-04 | E1 tiene 2 notificaciones y E2 tiene 1 | E1 consulta `GET /api/notificaciones` | recibe exactamente sus 2, cada una con `leida` (true/false); ninguna es de E2. Con `?estado=NoLeidas` solo vienen las no leídas y con `?estado=Leidas` solo las leídas. |
| N-07 | RF-NOT-04 | — | se consulta `GET /api/notificaciones` sin sesión | responde 401 y no devuelve datos. |
| N-08 | RF-NOT-05 | una notificación sin leer de E1 | E1 hace `POST /api/notificaciones/{id}/leida` | responde 200, la notificación queda `leida: true` con su fecha de lectura y ya no sale en `?estado=NoLeidas`. Repetirlo responde 200 y no cambia la fecha. |
| N-09 | RF-NOT-05 | una notificación de E2 | E1 hace `POST /api/notificaciones/{id}/leida` con ese id | responde 404 («La notificación no existe») y la notificación de E2 sigue sin leer. Lo mismo si el que lo intenta es un Administrador. |
| N-10 | RF-NOT-06 | E1 con el canal de correo activo (por defecto) | se le genera una notificación (N-02) | además de la notificación interna, en `cola_correos.correos_en_cola` hay un correo nuevo para el correo de E1 con el mismo asunto, y después de que corre el enviador llega a Mailpit. |
| N-11 | RF-NOT-07 | E1 hace `PUT /api/notificaciones/preferencias` con `{"correo": false}` | se le genera una notificación | la notificación interna aparece en su bandeja y **no** se encola ningún correo para E1 (la cantidad de filas de la cola para su correo no cambia). `GET /api/notificaciones/preferencias` responde `{"correo": false}`. |
| N-12 | RF-NOT-07 | E1 tiene el correo desactivado | A1 recibe una notificación por la misma solicitud | A1 sí recibe su correo: la preferencia es por usuario. |
| N-13 | RD-06 | — | cualquiera de las operaciones de notificaciones sin sesión | 401. |
| N-14 | RF-NOT-01, RF-GP-01 | E1 sin solicitudes | E1 manda **dos** `POST /api/solicitudes` iguales **a la vez** (`curl -Z`) | una responde 201 y la otra 409; E1 tiene **una** solicitud; A1 y A2 reciben **un** aviso y **un** correo cada uno. *(Agregado en la Asignación 3, hallazgo 2.)* |
| N-15 | RF-NOT-07, RD-07 | E1 nunca cambió sus preferencias | E1 manda dos `PUT /api/notificaciones/preferencias` a la vez | las dos responden 200 (nunca 500) y queda una sola preferencia. *(Agregado en la Asignación 3, hallazgo 4.)* |
| N-16 | RF-NOT-03, RF-NEG-07 | un producto con existencia 8 y punto de reorden 5 | E1 registra una salida de 4 (queda 4, por debajo del punto) | A1 y A2 tienen cada uno **una** notificación nueva sin leer que nombra el producto, su SKU, la existencia que queda (4) y el punto de reorden (5); AX, E1 y E2 no tienen ninguna nueva. El aviso llega también por correo (N-10). *(Agregado en el proyecto final: aviso de stock bajo.)* |
| N-17 | RF-NOT-03 | un producto que **ya** está por debajo de su punto (existencia 4, punto 5), y ya se avisó | E1 registra otra salida de 1 | nadie recibe una notificación nueva: se avisa al **cruzar** el punto, no en cada salida mientras siga bajo. |
| N-18 | RF-NOT-03, RD-07 | un producto con existencia 8 y punto 5 | E1 intenta una salida que se rechaza (de 20, mayor que la existencia; o de 0) | la existencia no cambia y nadie recibe una notificación nueva. |
| N-19 | RF-NOT-03 | un producto con existencia 8 y punto 5 | A1 lo ajusta a 2 (conteo físico); después lo ajusta a 10; después una salida lo deja en 3 | el primer ajuste avisa (cruza hacia abajo), el segundo no (sube), y la salida avisa otra vez (vuelve a cruzar). Recibir una orden que sube la existencia nunca avisa. |
| N-20 | RF-NOT-03, RF-NOT-01 | un producto con existencia 8 y punto 5 | E1 y E2 registran **a la vez** una salida de 4 cada uno | una se guarda y la otra se rechaza con 409 (la existencia cambió mientras tanto); la existencia queda en 4 y A1 y A2 reciben **un** aviso cada uno, nunca dos. |

## Cola de correos

| # | Requisito | Dado | Cuando | Entonces |
|---|---|---|---|---|
| C-01 | RF-NOT-08 | Mailpit detenido (`docker compose stop mailpit`) | E1 crea una solicitud | la operación responde 201 en menos de 2 s y los correos quedan en la cola como `Pendiente`. |
| C-02 | RF-NOT-09 | correos `Pendiente` | corre el enviador (servicio `enviador`, o `docker compose run --rm enviador` para una pasada) | quedan `Enviado` con su fecha de envío, sin repetir la operación que los creó. |
| C-03 | RF-NOT-10 | Mailpit detenido y un correo `Pendiente` | el enviador hace pasadas | cada pasada suma 1 a `intentos` y guarda `ultimo_error`; al llegar al máximo declarado en el README (`COLA_MAX_INTENTOS`, 5 por defecto) el correo queda `Fallido` y no se vuelve a intentar en las pasadas siguientes. El correo no se borra. |
| C-04 | RF-NOT-10 | un correo con 2 intentos fallidos | Mailpit vuelve a estar arriba y corre el enviador | el correo queda `Enviado` con `intentos = 3`. |
| C-05 | RF-NOT-11 | la cola con correos en los tres estados | A1 consulta `GET /api/cola-correos` | recibe cada correo con destinatario, asunto, estado (`Pendiente`, `Enviado` o `Fallido`), intentos, fecha de creación, fecha de envío o del último intento y último error. Con `?estado=Fallido` solo vienen los fallidos. |
| C-06 | RF-NOT-11 | — | E1 consulta `GET /api/cola-correos` | responde 403 y no devuelve datos. |
| C-07 | RF-NOT-12 | correos `Pendiente` | el enviador corre dos veces seguidas | cada correo llega una sola vez a Mailpit y la segunda pasada informa 0 enviados. |
| C-08 | RF-NOT-13 | el repositorio en el tag | se busca la contraseña SMTP o la clave de la API en `git log --all -p` | no aparecen; `.env` no está en ningún commit. |
| C-09 | RF-NOT-10, 11 | — | se encola un correo para una dirección que el transporte no puede leer (por ejemplo, alguien se registra con `prueba.@ejemplo.com`) | el correo queda `Fallido` enseguida, con `intentos = 0` y un `ultimo_error` que dice que el destinatario no es válido; el enviador nunca lo intenta. Los reintentos son solo para errores que pueden pasar (el servidor no responde). *(Agregado en la Asignación 3, hallazgo 1.)* |

## Reportes (pieza 5)

| # | Requisito | Dado | Cuando | Entonces |
|---|---|---|---|---|
| R-01 | RF-REP-01, 03 | 6 solicitudes de 3 usuarios, en 2 meses y 3 estados | A1 consulta `GET /api/reportes/solicitudes?desde=...&hasta=...` | recibe filas agrupadas por mes y estado con la cantidad, y un total; hay menos filas que solicitudes y la suma de las cantidades es igual a las solicitudes del rango. |
| R-02 | RF-REP-02, 03 | órdenes recibidas de 2 proveedores (3 de uno, 1 del otro) y otras en Borrador | A1 consulta `GET /api/reportes/compras-por-proveedor?desde=...&hasta=...` | recibe una fila por proveedor con la cantidad de órdenes recibidas y el monto total comprado (suma de cantidad × costo de sus líneas); las órdenes que no están Recibidas no cuentan. Responde «¿cuánto le compramos a cada proveedor en el período?». |
| R-03 | RF-REP-03 | — | se revisa el código de los dos reportes | la agrupación y las sumas se hacen en PostgreSQL (`GROUP BY` generado por la consulta), no trayendo todos los registros a memoria ni en la interfaz. |
| R-04 | RF-REP-04 | E1 tiene 2 solicitudes y E2 tiene 3 | E1 consulta el reporte de solicitudes | los totales solo cuentan las 2 de E1. |
| R-05 | RF-REP-04 | E1 creó 1 orden recibida y A1 creó 2 | E1 consulta el reporte de compras | solo cuenta la orden de E1. A1 ve las 3. |
| R-06 | RF-REP-05 | los datos de R-01 | se consulta con dos rangos distintos (un mes y el otro) | los resultados son distintos y cada uno solo cuenta lo de su rango. `desde` y `hasta` son fechas `AAAA-MM-DD` del **calendario del negocio (hora de Santo Domingo, UTC−4)** y los dos días se incluyen completos. Las fechas se guardan en UTC; el reporte convierte los límites. *(Corregido en la Asignación 3, hallazgo 3: antes decía «en UTC», y eso cortaba los días a las 20:00 de Santo Domingo.)* |
| R-07 | RF-REP-05, RD-07 | — | se consulta con `desde` posterior a `hasta`, o con una fecha que no es fecha | responde 400 con un mensaje que dice qué corregir; nunca 500. |
| R-08 | RD-06 | — | cualquiera de los dos reportes sin sesión | 401. |
| R-09 | RF-REP-05, RD-11 | una orden recibida el 31 de octubre a las **22:30 en Santo Domingo** (02:30 UTC del 1 de noviembre) | se consultan octubre y noviembre | cuenta en octubre y no en noviembre. La pantalla `/reportes`, abierta el 30 de noviembre a las 21:00, propone el rango 2026-11-01 a 2026-11-30. *(Agregado en la Asignación 3, hallazgo 3.)* |

## Para todo lo anterior
- **Casos de borde que se prueban siempre** (agregado en la Asignación 3): dos peticiones iguales a la vez en cada operación
  que crea o cambia algo (`curl -Z`); entradas vacías, mal formadas y fuera de rango; un correo a una dirección rara; un rango
  sin datos; el último día del mes después de las 20:00 en Santo Domingo; y el sistema sin ningún Administrador activo.
- Cada criterio tiene al menos una prueba automática con `[Trait("Requisito", ...)]`, en el comando de Pruebas del README.
- Los seis frentes de la revisión acumulada siguen funcionando y todas las suites anteriores siguen pasando.
- El README tiene las secciones **Notificaciones** (cómo provocar cada evento, cómo ejecutar el procesador, cómo provocar
  un fallo de envío y el máximo de intentos) y **Reportes** (qué pregunta responde el del negocio y cómo consultar los dos con un rango de fechas).
