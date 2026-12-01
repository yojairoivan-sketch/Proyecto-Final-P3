# Matriz de trazabilidad

Cada requisito de los Requerimientos del Core y de la Práctica 1 (RF-CA-14 a 22), con **dónde vive en el código**, **qué pruebas lo cubren** y **cómo se provoca** siguiendo el [README](../README.md). Lo que no tiene prueba automática o no está hecho aparece en la [lista de huecos](#huecos) del final, con cómo se cierra.

**Cómo leerla**

- **Código:** el archivo donde está la regla. Las rutas son relativas a `backend/src/`.
- **Pruebas:** la clase y el método de una prueba representativa, y entre paréntesis cuántos métodos de prueba llevan ese requisito. Todas corren con el comando de [Pruebas](../README.md#pruebas). Cada una lleva `[Trait("Requisito", "…")]` con el requisito que comprueba, así que se pueden correr las de uno solo:

  ```bash
  docker compose -f docker-compose.pruebas.yml run --rm --build pruebas --filter "Requisito=RF-NEG-04"
  ```

- **Cómo provocarlo:** la sección del README que lo muestra con la aplicación levantada.

## Requisitos de diseño (RD)

| ID | Requisito | Dónde se cumple | Pruebas | Cómo provocarlo |
|---|---|---|---|---|
| RD-01 | Cada pieza es un componente con una responsabilidad y una interfaz explícita | Un proyecto por pieza (`Inventario.Core.*`, `Inventario.Negocio`), cada uno con su `DbContext` y su esquema; las piezas solo se hablan por interfaces (`IUsuarioActual`, `INotificador`, `IPermisosConcedidos`…) | Una suite por pieza que reemplaza a las demás por dobles (`Entorno.cs` de cada suite) | README, [Diagrama de componentes](../README.md#diagrama-de-componentes) (tabla «Interfaz que ofrece a las demás») |
| RD-02 | La lógica de negocio no vive en la presentación ni en el manejador de la petición | Los servicios devuelven `Resultado`; los endpoints solo lo traducen a HTTP (`Inventario.Api/Acceso/RespuestasHttp.cs`) | Todas las suites prueban los servicios sin HTTP | Leer cualquier `Endpoints*.cs` de `Inventario.Api` |
| RD-03 | El Core no depende del módulo de negocio | Ningún `Inventario.Core.*.csproj` referencia `Inventario.Negocio`; el host arma lo que el Core necesita saber (`Operaciones.cs`, `Program.cs`) | `ArquitecturaPruebas.NingunProyectoDelCoreReferenciaAlNegocioNiDirectaNiIndirectamente` (2), en la suite de integración: revisa los `.csproj` y los ensamblados compilados | `grep -r "Inventario.Negocio" backend/src/Inventario.Core.*/*.csproj` no encuentra nada |
| RD-04 | Las transiciones se resuelven en un solo punto | `Inventario.Core.GestionPermisos/Solicitudes/TransicionesSolicitud.cs` y `Inventario.Negocio/Ordenes/TransicionesOrdenCompra.cs` | `TransicionesOrdenCompraPruebas.SoloUnaOrdenEnBorradorAdmiteLineasNuevas` (2), más las de RF-GP-06 y RF-NEG-03/04 | [`docs/maquina-de-estados.md`](maquina-de-estados.md); README §8, funcionalidad 4, y §9 |
| RD-05 | Contraseñas con hash | `Inventario.Core.ControlAcceso/Seguridad/Secretos.cs` (hash con sal; tokens y códigos como SHA-256) | `SecretosPruebas.ElHashNoContieneLaContrasena`, `LaMismaContrasenaDaHashesDistintos`, `ElTokenSeGuardaComoSha256` (3) | README §2 (leer la tabla con `psql`) |
| RD-06 | Autorización en el servidor en cada operación | `Inventario.Api/Acceso/Operaciones.cs` + `ExigenciaDeRol.cs` (la API no arranca si un endpoint no declara `.Requiere(...)`); las reglas de dueño viven en los servicios | `DocumentosPruebas.OtroEstandarRecibeUnRechazoAlDescargar` (9), más las de RF-NEG-06 y RF-NOT-05 | README §4 (petición armada a mano por un Estándar) |
| RD-07 | Toda entrada externa se valida | `Inventario.Core.ControlAcceso/Validacion/ValidacionEntrada.cs`, `Inventario.Negocio/ValidacionNegocio.cs`, `RangoFechas.cs`, `ErroresControlados.cs` (JSON roto → 400), `Inventario.Api/OpcionesJson.cs` (un texto con U+0000 → 400) | `ConsultaAuditoriaPruebas.UnFiltroInvalidoSeRechazaConUnMensajeQueDiceQueCorregir` (20), `ValidacionEntradaPruebas.RechazaCorreosVaciosOMalFormados`, `EntradaJsonPruebas.UnTextoConElCaracterNuloSeRechazaAlLeerLaPeticion` (integración) | README §1, §8 y [Auditoría](../README.md#auditoría), paso 14 |
| RD-08 | Errores comprensibles sin detalles internos | `Inventario.Api/Errores/ErroresControlados.cs` (ProblemDetails con mensaje, sin traza) | `TasasExchangeRateApiPruebas.UnaClaveQueLaApiNoAceptaSeRechazaConUnMensajeQueNoMuestraLaClave` (6) | README, [API externa](../README.md#api-externa) (clave inválida y API caída) |
| RD-09 | Los datos persisten fuera del proceso | PostgreSQL en el volumen `datos-postgres` y archivos en `documentos` (`docker-compose.yml`) | Infraestructura: se comprueba con la aplicación levantada | README §7 y Auditoría, paso 19 (`down` + `up`) |
| RD-10 | Credenciales y claves desde variables de entorno | `.env` fuera de git; `.env.example` con valores de ejemplo; `docker-compose.yml` las pasa (`${VAR:?}`) | `TasasExchangeRateApiPruebas.SinClaveSeRechazaSinLlamarALaApi` (5) | README, [Variables de entorno](../README.md#variables-de-entorno); `git log --all -p` no tiene ninguna |
| RD-11 | Fechas con el mismo criterio en todo el sistema | `Inventario.Api/RelojDelSistema.cs` (un solo `TimeProvider`, UTC en microsegundos); los días son de Santo Domingo en `Inventario.Core.Reportes/RangoFechas.cs`; las pantallas muestran cada instante en hora de Santo Domingo con `frontend/src/fechas.ts` | `HistorialPruebas.LaFechaYHoraSeGuardaEnUtcYEsElMismoInstanteDelCambio` (1), `RangoFechasPruebas.ElRangoIncluyeCompletosElPrimerYElUltimoDiaEnHoraDelNegocio` | Auditoría, paso 1 (`fechaHora` = `resueltaEn`) |
| RD-12 | Cada pieza se prueba sin levantar la aplicación | 9 suites con SQLite en memoria y dobles; ninguna levanta la API ni PostgreSQL | Las 9 suites | [Pruebas](../README.md#pruebas): un solo comando |

## Pieza 1 — Control de acceso (RF-CA)

Las pruebas de esta suite son de la Práctica 1; el `Trait` de requisito se les agregó en el proyecto final (hueco H1, cerrado).

| ID | Requisito | Código (`Inventario.Core.ControlAcceso/`) | Pruebas | Cómo provocarlo |
|---|---|---|---|---|
| RF-CA-01 | Registro con correo único | `Cuentas/ServicioCuentas.cs` | `RegistroYActivacionPruebas.RechazaUnCorreoYaRegistrado` | README §1 |
| RF-CA-02 | Contraseña con hash, nunca en texto plano | `Seguridad/Secretos.cs` | `SecretosPruebas.ElHashNoContieneLaContrasena` | README §2 |
| RF-CA-03 | Inicio de sesión que entrega una credencial | `Sesiones/ServicioSesiones.cs` | `SesionPruebas.LaCredencialIdentificaAlUsuarioYCerrarlaLaInvalida`, `LosRechazosNoRevelanQueDatoFallo` | README §3 |
| RF-CA-04 | Dos roles, uno por usuario | `Rol.cs`, `Usuario.cs` | `RegistroYActivacionPruebas.ElUsuarioNaceEstandarEInactivoYElEnlaceSalePorLaCola` | README §4 |
| RF-CA-05 | Cada operación declara su rol | `Inventario.Api/Acceso/Operaciones.cs` (el único punto), `ExigenciaDeRol.cs` | La API no arranca si falta (`ExigenciaDeRol.cs`, `InvalidOperationException`) | README §4 |
| RF-CA-06 | Un Estándar recibe rechazo explícito en una operación de Administrador | `Inventario.Api/Acceso/Operaciones.cs` (`LaPuedeEjecutar`) + `RespuestasHttp.cs` (403 que nombra operación y roles) | Se comprueba por HTTP | README §4 |
| RF-CA-07 | Consulta del usuario autenticado y su rol | `IUsuarioActual.cs`, `Inventario.Api/Acceso/EndpointsSesion.cs` (`/api/yo`) | `SesionPruebas.LaCredencialIdentificaAlUsuarioYCerrarlaLaInvalida` | README §3 |
| RF-CA-08 | Cambio de rol, solo Administrador | `Usuarios/ServicioUsuarios.cs` | `AdministracionPruebas.CambiaElRolYRechazaUnRolDesconocido`, `NoSeLeQuitaElRolAlUltimoAdministrador` | README §4 |
| RF-CA-09/10 | Recuperación con el correo; respuesta idéntica exista o no | `Contrasenas/ServicioContrasenas.cs` | `ContrasenasPruebas.LaRecuperacionRespondeIgualExistaONoElCorreo` | README §5 |
| RF-CA-11 | Código de un solo uso con vencimiento, por la cola | `Contrasenas/CodigoRecuperacion.cs`, `Correos.cs` | `ContrasenasPruebas.ElCodigoCambiaLaContrasenaUnaSolaVezYCierraLasSesiones`, `UnCodigoVencidoNoCambiaLaContrasena` | README §5 |
| RF-CA-12 | Con el código se define una contraseña nueva; las sesiones anteriores caen | `Contrasenas/ServicioContrasenas.cs`, `Sesiones/RevocacionSesiones.cs` | `ContrasenasPruebas.ElCodigoCambiaLaContrasenaUnaSolaVezYCierraLasSesiones` | README §5 |
| RF-CA-13 | Restablecimiento forzado por un Administrador | `Contrasenas/ServicioContrasenas.cs` | `ContrasenasPruebas.ElRestablecimientoForzadoInvalidaLaContrasenaYEncolaUnCodigo` | README §5 |
| RF-CA-14 | Política: 8 caracteres, letras y números | `Validacion/PoliticaContrasena.cs` | `PoliticaContrasenaPruebas.RechazaLasQueNoCumplen`, `ContrasenasPruebas.LaContrasenaNuevaPasaPorLaPolitica` | README §1 |
| RF-CA-15/16 | Nace inactivo; el enlace de activación es de un solo uso y vence | `Cuentas/TokenActivacion.cs`, `Cuentas/ServicioCuentas.cs` | `RegistroYActivacionPruebas.ElEnlaceActivaLaCuentaUnaSolaVez`, `UnEnlaceVencidoSeRechazaYLaCuentaNoCambia` | README §1 |
| RF-CA-17 | Reenvío del enlace, respuesta idéntica | `Cuentas/ServicioCuentas.cs` | `RegistroYActivacionPruebas.ElReenvioRespondeIgualEInvalidaElEnlaceAnterior` | README §1 |
| RF-CA-18 | Cierre de sesión | `Sesiones/ServicioSesiones.cs` | `SesionPruebas.LaCredencialIdentificaAlUsuarioYCerrarlaLaInvalida` | README §3 |
| RF-CA-19 | Bloqueo de 15 min tras 5 fallos seguidos | `Sesiones/ServicioSesiones.cs` | `SesionPruebas.ElQuintoFalloBloqueaAunqueLuegoLaContrasenaSeaCorrecta`, `UnInicioCorrectoPoneElContadorEnCero` | README §3 |
| RF-CA-20 | Desactivar y reactivar; nadie se desactiva a sí mismo | `Usuarios/ServicioUsuarios.cs` | `AdministracionPruebas.DesactivarCierraLasSesionesEImpideEntrarHastaReactivar`, `UnAdministradorNoPuedeDesactivarseASiMismo` | README §4 |
| RF-CA-21 | Listado de usuarios sin datos sensibles | `Usuarios/ServicioUsuarios.cs` | `AdministracionPruebas.ElListadoMuestraRolYEstado`, `ElListadoNoTieneCamposParaHashesNiTokens` | README §4 |
| RF-CA-22 | Cambio de la propia contraseña con la actual | `Contrasenas/ServicioContrasenas.cs` | `ContrasenasPruebas.ElCambioConSesionExigeLaContrasenaActual`, `ElCambioConSesionCierraTodasLasSesiones` | README §5 |

## Pieza 2 — Gestión de permisos (RF-GP)

Código en `Inventario.Core.GestionPermisos/Solicitudes/`. La máquina de estados es `TransicionesSolicitud.cs`.

| ID | Requisito | Código | Pruebas | Cómo provocarlo |
|---|---|---|---|---|
| RF-GP-01 | Un Estándar crea una solicitud; nace Pendiente | `ServicioSolicitudes.cs`, `SolicitudPermiso.cs` | `SolicitudesPruebas.UnEstandarCreaUnaSolicitudQueNaceEnPendiente` (4) | README §9 |
| RF-GP-02 | El Administrador consulta las pendientes; un Estándar no ve las de otros | `ServicioSolicitudes.cs` (una ajena responde 404) | `SolicitudesPruebas.ElAdministradorVeSoloLasSolicitudesPendientes`, `UnEstandarNoPuedeConsultarLaSolicitudDeOtroUsuario` (4) | README §9 |
| RF-GP-03 | Aprobar deja registrado quién y cuándo | `TransicionesSolicitud.cs` (`Registrar`) | `SolicitudesPruebas.AprobarDejaGuardadoQuienAproboYCuando` (2) | README §9 |
| RF-GP-04 | Rechazar exige un motivo escrito | `TransicionesSolicitud.cs` | `TransicionesPruebas.RechazarSinMotivoNoSeCompletaYLaSolicitudSiguePendiente` (5) | README §9 |
| RF-GP-05 | Al aprobar, el sistema aplica el permiso sin otro paso | `ServicioSolicitudes.cs` → `IOtorgamientoPermisos` (Control de acceso) | `SolicitudesPruebas.AlAprobarElSistemaOtorgaElPermisoAlSolicitanteSinOtroPaso` (8); integración `AjusteConPermisoPruebas.AlAprobarElPermisoTambienQuedaOtorgadoEnControlDeAcceso` | README §9 |
| RF-GP-06 | Solo las transiciones de la tabla | `TransicionesSolicitud.cs` (lo que no está en la tabla da 409 y no cambia nada) | `TransicionesPruebas.PasarDeRechazadaAAplicadaSeRechazaYElEstadoNoCambia` (8) | README §9 |
| RF-GP-07 | Nadie resuelve su propia solicitud | `TransicionesSolicitud.cs` | `SolicitudesPruebas.UnAdministradorNoPuedeAprobarSuPropiaSolicitud` (5) | README §9 |

Los conteos por requisito y la tabla completa de transiciones están en [Gestión de permisos](../README.md#gestión-de-permisos-86-pruebas), dentro de Pruebas. Los seis defectos de la Práctica 2 (`practica-2-defecto-1..6`) comprueban que la suite los detecta.

## Pieza 3 — Manejador de documentos (RF-DOC)

Código en `Inventario.Core.Documentos/`.

| ID | Requisito | Código | Pruebas | Cómo provocarlo |
|---|---|---|---|---|
| RF-DOC-01 | Subir registrando nombre, tipo, tamaño, fecha y quién | `ServicioDocumentos.cs`, `Documento.cs` | `DocumentosPruebas` (5) | README §10 |
| RF-DOC-02 | Listar solo lo permitido, sin eliminados | `ServicioDocumentos.cs` | (5) | README §10 |
| RF-DOC-03 | Descargar: solo el dueño o un Administrador | `ServicioDocumentos.cs` | `DocumentosPruebas.OtroEstandarRecibeUnRechazoAlDescargar` (6) | README §10 |
| RF-DOC-04 | Eliminación lógica | `Documento.cs`, `ServicioDocumentos.cs` | `DocumentosPruebas.EliminarEsLogicoElRegistroYElArchivoSiguenGuardados` (4) | README §10 |
| RF-DOC-05 | El archivo vive en un volumen fuera de la imagen | `AlmacenArchivos.cs` (`DOCUMENTOS_CARPETA`), volumen `documentos` en `docker-compose.yml` | Infraestructura | README §7 (`down` + `up`) |
| RF-DOC-06 | Subida y eliminación auditadas | `AuditoriaDocumentos.cs`, `ServicioDocumentos.cs` | Ver RF-AUD-03 | Auditoría, pasos 3 y 4 |

## Pieza 4 — Notificaciones y cola de correos (RF-NOT)

Código en `Inventario.Core.Notificaciones/` y `Inventario.Core.ColaCorreos/`. Los criterios de aceptación escritos antes de delegar están en [`criterios-notificaciones-reportes.md`](criterios-notificaciones-reportes.md).

| ID | Requisito | Código | Pruebas | Cómo provocarlo |
|---|---|---|---|---|
| RF-NOT-01 | Crear una solicitud avisa a los Administradores | `Notificador.cs` (`NotificarAdministradoresAsync`), llamado desde `ServicioSolicitudes.cs` | `AvisosPruebas.CrearUnaSolicitudAvisaSoloALosAdministradoresConElSolicitanteYElPermiso` (5) | README, [Notificaciones](../README.md#notificaciones) |
| RF-NOT-02 | Resolverla avisa al solicitante, con el motivo | `ServicioSolicitudes.cs` → `INotificador` | `AvisosPruebas.RechazarAvisaAlSolicitanteQueFueRechazadaYElMotivo` (4) | Notificaciones |
| RF-NOT-03 | Un evento del negocio avisa | Dos eventos: recibir una orden (`Inventario.Negocio/Ordenes/ServicioOrdenes.cs`) y el stock bajo al cruzar el punto de reorden (`Inventario.Negocio/Existencias/ServicioExistencias.cs`, criterios N-16 a N-20) | `AvisosNegocioPruebas.RecibirUnaOrdenAvisaALosAdministradoresConLaOrdenYElProveedor` (3), `AvisoStockBajoPruebas.UnaSalidaQueDejaElProductoPorDebajoDelPuntoAvisaALosAdministradores` (8) | Notificaciones |
| RF-NOT-04 | Cada uno ve solo las suyas, leídas o no | `ServicioNotificaciones.cs` | `NotificacionesPruebas.ConsultarDevuelveSoloLasNotificacionesPropiasConSiEstanLeidas` (4) | Notificaciones; pantalla `/notificaciones` |
| RF-NOT-05 | Marcar como leída; la de otro se rechaza | `ServicioNotificaciones.cs` | `NotificacionesPruebas.MarcarLaNotificacionDeOtroSeRechazaComoSiNoExistieraYLaDelOtroSigueSinLeer` (3) | Notificaciones |
| RF-NOT-06 | Dos canales: bandeja y correo | `Notificador.cs` (guarda y encola) | `NotificacionesPruebas.ConElCorreoActivoLaNotificacionTambienSeEncolaAlCorreoDelDestinatarioConElMismoAsunto` (1) | Notificaciones; Mailpit en `/correo/` |
| RF-NOT-07 | Apagar el correo sin perder la bandeja | `ServicioNotificaciones.cs` (preferencias) | `NotificacionesPruebas.ConElCorreoDesactivadoLaNotificacionQuedaDentroDelSistemaYNoSeEncolaNingunCorreo` (7) | Notificaciones |
| RF-NOT-08 | Los correos se encolan, no se envían en la operación | `IColaCorreos.cs`, `CorreoEnCola.cs` | `ColaCorreosPruebas.EncolarSoloGuardaElCorreoPendienteSinIntentos` (1) | README §6 (Mailpit apagado) |
| RF-NOT-09 | Un proceso independiente envía los pendientes | `Inventario.Enviador/Program.cs` + `ProcesadorCola.cs` | **Sin prueba automática**: el procesador usa SQL de PostgreSQL (`FOR UPDATE SKIP LOCKED`) que SQLite no tiene → [hueco H3](#huecos) | README, [Cola de correos: procesador, reintentos y máximo de intentos](../README.md#cola-de-correos-procesador-reintentos-y-máximo-de-intentos) (`docker compose run --rm enviador --una-vez`) |
| RF-NOT-10 | Reintentos limitados y luego Fallido | `ProcesadorCola.cs`, `CorreoEnCola.cs` (`COLA_MAX_INTENTOS`) | `ColaCorreosPruebas.AlLlegarAlMaximoDeIntentosElCorreoQuedaFallidoConElUltimoError` (6) | README, [Cómo provocar un fallo de envío](../README.md#cómo-provocar-un-fallo-de-envío) |
| RF-NOT-11 | Estado, intentos, fechas y último error; el Administrador consulta la cola | `ConsultaCola.cs`, `Inventario.Api/Notificaciones/EndpointsColaCorreos.cs` | `ColaCorreosPruebas.LaConsultaMuestraEstadoIntentosFechasYUltimoErrorDeCadaCorreo` (3) | `GET /api/cola-correos`; pantalla `/notificaciones` (Administrador) |
| RF-NOT-12 | Un correo enviado no se vuelve a enviar | `ProcesadorCola.cs` (cada correo se bloquea con `FOR UPDATE SKIP LOCKED` y el Enviado no se vuelve a tomar) | **Sin prueba automática** → [hueco H3](#huecos) | README, [Cómo provocar un fallo de envío](../README.md#cómo-provocar-un-fallo-de-envío) (el enviador dos veces seguidas) |
| RF-NOT-13 | Credenciales SMTP desde variables de entorno | `ConfiguracionSmtp.cs` | **Sin prueba automática** (configuración) | README, [Variables de entorno](../README.md#variables-de-entorno) y [Correo real (Gmail)](../README.md#correo-real-gmail) |

## Pieza 5 — Reportes (RF-REP)

El rango de fechas vive en `Inventario.Core.Reportes/RangoFechas.cs`; cada reporte vive junto a sus datos: `Inventario.Core.GestionPermisos/Solicitudes/ReporteSolicitudes.cs` (Core) e `Inventario.Negocio/Reportes/ReporteCompras.cs` (negocio).

| ID | Requisito | Código | Pruebas | Cómo provocarlo |
|---|---|---|---|---|
| RF-REP-01 | Reporte del Core: solicitudes por mes y estado | `ReporteSolicitudes.cs` | `ReporteSolicitudesPruebas.ElAdministradorVeLasSolicitudesAgrupadasPorMesYEstadoConMenosFilasQueSolicitudes` (1) | README, [Reportes](../README.md#reportes); pantalla `/reportes` |
| RF-REP-02 | Reporte del negocio: compras por proveedor | `ReporteCompras.cs` | `ReporteComprasPruebas.ElAdministradorVeCuantoSeLeComproACadaProveedorSoloConLasOrdenesRecibidas` (1) | Reportes |
| RF-REP-03 | Agregación real (menos filas que registros) | `GROUP BY` en la base, en los dos reportes | Las de RF-REP-01 y 02 (2): el reporte tiene menos filas que solicitudes u órdenes | Reportes |
| RF-REP-04 | Un Estándar no obtiene datos de otros | Los dos reportes filtran por el usuario actual si es Estándar | `ReporteComprasPruebas.UnEstandarSoloCuentaLasOrdenesQueElCreo` (2) | Reportes |
| RF-REP-05 | Filtrables por rango de fechas | `RangoFechas.cs` (días de Santo Domingo) | `ReporteComprasPruebas.DosRangosDistintosDanResultadosDistintosSobreLasMismasCompras` (11) | Reportes |

## Pieza 6 — Auditoría (RF-AUD)

Código en `Inventario.Core.Auditoria/`. Cada pieza auditada escribe el registro en su propio guardado con `HistorialAuditoria.Auditar`.

| ID | Requisito | Código | Pruebas | Cómo provocarlo |
|---|---|---|---|---|
| RF-AUD-01 | Usuario, acción, entidad, id, fecha y hora, valor anterior y nuevo | `RegistroAuditoria.cs`, `HistorialAuditoria.cs` | `HistorialPruebas.UnRegistroGuardaQuienQueAccionEntidadIdentificadorFechaValorAnteriorYNuevo` (2) | [Auditoría](../README.md#auditoría), pasos 1 a 8 |
| RF-AUD-02 | Toda resolución de solicitud | `Inventario.Core.GestionPermisos/AuditoriaSolicitudes.cs` | `AuditoriaSolicitudesPruebas` (5) | Auditoría, pasos 1 y 2 |
| RF-AUD-03 | Toda subida y eliminación de documento | `Inventario.Core.Documentos/AuditoriaDocumentos.cs` | `AuditoriaDocumentosPruebas` (3) | Auditoría, pasos 3 y 4 |
| RF-AUD-04 | Todo cambio de rol (y de estado) | `Inventario.Core.ControlAcceso/AuditoriaUsuarios.cs` | `AuditoriaUsuariosPruebas` (4) | Auditoría, pasos 5 y 6 |
| RF-AUD-05 | Todo restablecimiento de contraseña, sin la contraseña ni el código | `AuditoriaUsuarios.cs`, `Contrasenas/ServicioContrasenas.cs` | `AuditoriaUsuariosPruebas` (5) | Auditoría, pasos 7 a 9 |
| RF-AUD-06 | No se modifica ni se borra | `GuardaHistorial.cs` (interceptor), `AfterSaveBehavior.Throw`, trigger en la migración de `AuditoriaDbContext` | `HistorialPruebas.LaPiezaNoTieneNingunaOperacionDeEdicionNiDeBorradoNiSiquieraOculta` (4) | Auditoría, paso 16 |
| Rastro del negocio | Cada cambio de estado de una orden y cada ajuste de existencia (diapositiva 8 del diseño de componentes) | `Inventario.Negocio/AuditoriaNegocio.cs`, `Ordenes/ServicioOrdenes.cs`, `Existencias/ServicioExistencias.cs`; el host agrega las entidades en `Inventario.Api/Program.cs` | `AuditoriaNegocioPruebas.RecibirUnaOrdenRegistraLoQueEntroAlInventario` (8) | Auditoría, pasos 17 y 18 |
| RF-AUD-07 | Consulta filtrable, solo Administrador | `ConsultaAuditoria.cs`, `Inventario.Api/Auditoria/EndpointsAuditoria.cs` | `ConsultaAuditoriaPruebas` (12) | Auditoría, pasos 10 a 15; pantalla `/auditoria` |

## Módulo de negocio (RF-NEG)

Código en `Inventario.Negocio/`.

| ID | Requisito | Código | Pruebas | Cómo provocarlo |
|---|---|---|---|---|
| RF-NEG-01 | Cuatro entidades relacionadas | `Proveedores/Proveedor.cs`, `Productos/Producto.cs`, `Ordenes/OrdenDeCompra.cs`, `Ordenes/LineaOrdenCompra.cs`, `Existencias/MovimientoExistencia.cs`; claves foráneas en `InventarioDbContext.cs` y sus migraciones | Las suites del negocio crean las relaciones | `docker compose exec db psql -U inventario -d inventario -c '\d inventario.lineas_orden_compra'` muestra las claves foráneas |
| RF-NEG-02 | Cinco funcionalidades separables | 8 funcionalidades: `ServicioProveedores`, `ServicioProductos` (con stock bajo), `ServicioOrdenes`, `ServicioExistencias` (salidas y ajuste), `ServicioCotizaciones` | `CatalogoPruebas`, `OrdenesPruebas`, `ExistenciasPruebas` (12), `CotizacionesPruebas` | README §8, funcionalidades 1 a 8 |
| RF-NEG-03 | Máquina propia, estados en un solo lugar | `Ordenes/EstadoOrdenCompra.cs` (4 estados), `Ordenes/TransicionesOrdenCompra.cs` | `TransicionesOrdenCompraPruebas.LaOrdenTieneLosCuatroEstadosDelDocumento` (14) | README §8, funcionalidad 4 |
| RF-NEG-04 | Transición prohibida explícita | `TransicionesOrdenCompra.Prohibidas` (3) | `TransicionesOrdenCompraPruebas.LasProhibidasExplicitasSonLasTresDelDocumento` (8) | README §8, funcionalidad 4 |
| RF-NEG-05 | Estado terminal | `TransicionesOrdenCompra.Terminales` (Recibida y Cancelada) | `TransicionesOrdenCompraPruebas.DeUnEstadoTerminalNoSeSaleYLaOrdenNoCambia` (2) | README §8, funcionalidad 4 |
| RF-NEG-06 | Operaciones protegidas por Control de acceso | `Operaciones.cs` (sesión), rol por transición en la tabla, `ServicioExistencias.AjustarAsync` pregunta a Gestión de permisos | `ExistenciasPruebas.UnEstandarSinElPermisoAprobadoNoAjustaLaExistencia` (14), integración `AjusteConPermisoPruebas` | README §8, funcionalidad 6 |
| RF-NEG-07 | Dispara una notificación propia | Ver RF-NOT-03 | `AvisosNegocioPruebas` (3) | Notificaciones |
| RF-NEG-08 | Alimenta un reporte con agregación | Ver RF-REP-02 | `ReporteComprasPruebas` | Reportes |
| RF-NEG-09 | Su máquina es independiente de la de Gestión de permisos | `TransicionesOrdenCompra.cs` no usa nada de `TransicionesSolicitud` ni de `EstadoSolicitud` | Estructural: sin prueba automática | Leer los `using` de `TransicionesOrdenCompra.cs` |
| RF-NEG-10 | Adjuntar documentos a una entidad del negocio (opcional) | **No implementado** (es opcional) → [hueco H5](#huecos) | — | — |

## Huecos

Lo que la matriz encontró sin prueba automática, sin el `Trait` que permite filtrarlo o sin hacer, y cómo se cierra.

| # | Hueco | Qué falta | Cómo se cierra |
|---|---|---|---|
| H1 | ~~Pruebas sin `Trait("Requisito")`~~ | **Cerrado.** Las 34 de Control de acceso, la de cotizar sin sesión (RF-NEG-06) y RF-REP-03 en las dos de agregación llevan su `Trait`; ninguna prueba cambió. `--filter "Requisito!~R"` ya no encuentra ninguna sin requisito en las nueve suites. | — |
| H2 | ~~RD-03 sin prueba~~ | **Cerrado.** `ArquitecturaPruebas` (suite de integración) revisa los `.csproj` del Core, siguiendo sus referencias, y los ensamblados compilados. Se comprobó con dos mutantes en `Core.Documentos`: una referencia a `Inventario.Negocio` sin usar y otra usando un tipo del negocio. | — |
| H3 | RF-NOT-09 y RF-NOT-12 sin prueba automática | El procesador usa SQL de PostgreSQL; hoy se comprueban con la aplicación | Queda declarado: se demuestra con el enviador dos veces seguidas. Probarlo exigiría PostgreSQL en las pruebas, que RD-12 deja fuera |
| H4 | ~~Rastro del negocio y aviso de stock bajo~~ | **Cerrado.** El negocio deja rastro en Auditoría (fila «Rastro del negocio») y avisa a los Administradores al cruzar el punto de reorden (RF-NOT-03, criterios N-16 a N-20). | — |
| H5 | RF-NEG-10 (opcional) | Adjuntar documentos a una orden | Queda declarado: es opcional y no se hizo. El diagrama del README ya no dibuja esa flecha y lo dice debajo |
| H6 | ~~README, Auditoría, paso 8~~ | **Cerrado.** El fragmento esperado incluye `"usuarioRol":"Administrador"`. | — |
