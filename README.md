# Sistema de Inventario para Negocio Pequeño

Proyecto Final — **Programación III**
Instituto Tecnológico de las Américas (ITLA) — Cuatrimestre **2026-C-3**

| Campo | Valor |
|---|---|
| Estudiante | Yojairo Rodriguez |
| Asignatura | Programación III |
| Período | 2026-C-3 |
| Repositorio | https://github.com/yojairoivan-sketch/Proyecto-Final-P3 |
| Proyecto del catálogo | **#6 — Inventario para negocio pequeño** |

Aplicación web para que un negocio pequeño lleve el control de su inventario: **órdenes de compra** a proveedores, **movimientos de stock** y **alertas de stock bajo**. Como todos los proyectos del curso, tiene dos partes: el **Core** (la misma especificación para los 25 proyectos) y el **módulo de negocio** (inventario).

## Estado: Proyecto final

Las **seis piezas del Core** y el **módulo de negocio** están construidas, conectadas y probadas. Se entrega en la etiqueta `proyecto-final`.

- **El negocio:** se registran proveedores y productos, se arman órdenes de compra y se llevan por su ciclo (Borrador → Enviada → Recibida, o Cancelada), se registran las salidas del día y se ajusta la existencia por conteo físico. Recibir una orden suma su mercancía a la existencia. Cuando un producto baja de su punto de reorden, los Administradores reciben el aviso de **stock bajo** en la bandeja y por correo. Una orden se puede cotizar en otra moneda con una API externa.
- **El Core:** Control de acceso (registro con activación por correo, sesión, dos roles y recuperación de contraseña), Gestión de permisos (un Estándar pide `AjustarExistencia` y un Administrador lo aprueba), Notificaciones con su cola de correos y reintentos, Manejador de documentos, Reportes con agregación por rango de fechas y un historial de auditoría que nadie puede modificar.
- **Lo que agregó el proyecto final** sobre la Asignación 4: las pantallas del negocio (el inicio con el resumen, proveedores, productos y órdenes), el rastro del negocio en Auditoría (cambios de estado de las órdenes y ajustes de existencia), el aviso de stock bajo, los [datos de demostración](#datos-de-demostración), la [matriz de trazabilidad](docs/trazabilidad.md), las [decisiones de diseño](docs/adr/README.md) (ADR) y una prueba de que el Core no depende del negocio (RD-03).
- **Pruebas:** 469 en nueve suites, con [un solo comando](#pruebas). Cada prueba lleva el requisito que comprueba, así que se pueden correr las de uno solo.

### Cómo levantarlo

Con Docker Desktop iniciado ([Requisitos](#requisitos)), desde la carpeta del repositorio:

```bash
cp .env.example .env
docker compose up --build -d
```

La primera vez tarda unos minutos. Abre **http://localhost:8080** y entra como Administrador. Para mostrarla con datos, en Git Bash: `bash scripts/datos-demo.sh` (unos 30 segundos, ver [Datos de demostración](#datos-de-demostración)). Los correos que envía la aplicación se ven en http://localhost:8080/correo/. El detalle de los contenedores está en [Contenedor](#contenedor).

### Usuarios de demostración

| Correo | Contraseña | Rol | Qué tiene |
|---|---|---|---|
| `admin@inventario.local` | `Admin12345` | Administrador | Se crea al arrancar con los datos de `.env` (estos son los de `.env.example`). Registra proveedores y productos, envía órdenes, aprueba permisos y ve la auditoría y los reportes de todos. Tiene los avisos de stock bajo. |
| `marta@ejemplo.com` | `demo1234` | Estándar | Una orden en Borrador armada por ella y una solicitud de `AjustarExistencia` esperando que el Administrador la apruebe. |
| `julio@ejemplo.com` | `demo1234` | Estándar | Ningún permiso extra: si intenta ajustar la existencia, se le rechaza con el motivo y un enlace a Permisos para pedirlo. |

Marta y Julio los crea `scripts/datos-demo.sh`; con la base vacía solo existe el Administrador.

### Pantallas

| Dirección | Qué se hace | Quién |
|---|---|---|
| `/` | Resumen: productos en stock bajo, órdenes por estado y notificaciones sin leer. | Con sesión |
| `/proveedores` | Ver los proveedores y registrar uno nuevo. | Ver: con sesión. Registrar: Administrador |
| `/productos` | El catálogo con su existencia y el stock bajo marcado; registrar salidas, ajustar por conteo físico y ver los movimientos de cada producto. | Con sesión. Registrar productos: Administrador. Ajustar: Administrador o quien tenga el permiso aprobado |
| `/ordenes` | Armar una orden, agregarle líneas, llevarla por su ciclo (solo aparecen los botones que la máquina de estados permite a tu rol) y cotizarla en otra moneda. | Con sesión |
| `/permisos` | Pedir un permiso y ver tus solicitudes; el Administrador aprueba o rechaza las pendientes. | Con sesión |
| `/notificaciones` | La bandeja, marcar como leída y el canal de correo; el Administrador ve además la cola de correos. | Con sesión |
| `/reportes` | Solicitudes por mes y estado, y compras por proveedor, con su rango de fechas. Un Estándar solo cuenta lo suyo. | Con sesión |
| `/documentos` | Subir, descargar y eliminar documentos. | Con sesión (cada uno los suyos; el Administrador, todos) |
| `/usuarios` | Usuarios con su rol y estado: cambiar el rol, desactivar, reactivar y forzar el restablecimiento de la contraseña. | Administrador (o el permiso `ListarUsuarios` para verlos) |
| `/auditoria` | El historial de auditoría, con filtros por usuario, entidad y fechas. | Administrador |
| `/cuenta` | Los datos propios, el rol y los permisos otorgados; cambiar la contraseña y cerrar la sesión. | Con sesión |

Además están las de cuenta, sin sesión: `/registro`, `/activar`, `/reenviar-activacion`, `/iniciar-sesion`, `/recuperar` y `/restablecer`.

### Dónde se comprueba cada parte

Cada sección se sigue con la aplicación recién levantada y la base vacía: crea sus propios usuarios y datos (Reportes usa los que deja Notificaciones, como dice su sección), y sus comandos se copian tal cual en Git Bash. Las pruebas de cada parte se corren agregando el filtro al [comando de Pruebas](#pruebas).

| Parte | Dónde | Pruebas de esa parte |
|---|---|---|
| Control de acceso y Gestión de permisos | [Registro con activación](#1-registro-y-activación-rf-ca-01-02-04-14-15-16-y-17), [sesión](#3-sesión-rf-ca-03-07-18-y-19), [rechazo por rol](#4-roles-y-administración-rf-ca-04-05-06-08-20-y-21-rd-06), [recuperación de contraseña](#5-contraseñas-recuperación-cambio-y-restablecimiento-rf-ca-09-a-13-y-22) y [solicitudes de permiso con sus transiciones](#9-gestión-de-permisos-rf-gp-01-a-07) | `--filter "Requisito~RF-CA"` (35) y `--filter "Requisito~RF-GP"` (66) |
| Módulo de negocio | [Sección 8](#8-módulo-de-negocio-inventario-rf-neg-02-a-06-y-09): ocho funcionalidades con sesión, la transición prohibida y el estado terminal rechazados, y el ajuste rechazado hasta que un Administrador aprueba el permiso. En pantalla: `/productos` y `/ordenes` | `--filter "Requisito~RF-NEG"` (91) |
| Documentos, contenedor y API externa | [Contenedor](#contenedor), [documentos con su dueño y el Administrador](#10-manejador-de-documentos-rf-doc-01-a-05), [persisten tras `docker compose down`](#7-reinicio-y-persistencia-rd-09-y-rf-doc-05) y [API externa](#api-externa) (clave desde `.env`; sin clave, 503 controlado) | `--filter "Requisito~RF-DOC"` (26) |
| Notificaciones y reportes | [Notificaciones](#notificaciones) (los tres eventos en la bandeja y por correo, y apagar el correo), [cola con reintentos limitados](#cómo-provocar-un-fallo-de-envío) y [dos reportes con agregación, rango de fechas y rol](#reportes) | `--filter "Requisito~RF-NOT\|Requisito~RF-REP"` (81) |
| Auditoría | [Los 19 pasos](#cómo-provocar-cada-evento-y-consultar-el-historial): cada evento, el restablecimiento con quién lo inició, que no se edita ni se borra, los filtros y el rechazo al Estándar | `--filter "Requisito~RF-AUD"` (55) |
| Pruebas | [Pruebas](#pruebas): un comando desde un clon limpio, 469 pruebas en nueve suites, con Gestión de permisos, la máquina de estados del negocio, la integración entre los dos y las demás piezas | el comando completo |
| Historial y documentación | `git log`, [historial de entregas](#historial-de-entregas), [`docs/maquina-de-estados.md`](docs/maquina-de-estados.md), [`.env.example`](.env.example) y la [matriz de trazabilidad](docs/trazabilidad.md) (cada requisito con su código, su prueba y cómo provocarlo) | — |

### Documentación

| Documento | Qué tiene |
|---|---|
| [`docs/trazabilidad.md`](docs/trazabilidad.md) | Cada requisito con dónde vive en el código, qué pruebas lo cubren y cómo se provoca; al final, lo que queda sin prueba automática y por qué. |
| [`docs/adr/`](docs/adr/README.md) | Siete decisiones de diseño, con su contexto y las alternativas que se descartaron. |
| [`docs/maquina-de-estados.md`](docs/maquina-de-estados.md) | La máquina de estados de la orden de compra y qué prueba cubre cada fila. |
| [`docs/criterios-notificaciones-reportes.md`](docs/criterios-notificaciones-reportes.md) | Los criterios dado / cuando / entonces de notificaciones, cola, reportes y el aviso de stock bajo. |
| Bitácoras [1](docs/bitacora-asignacion-1.md), [2](docs/bitacora-asignacion-2.md), [3](docs/bitacora-asignacion-3.md) y [4](docs/bitacora-asignacion-4.md) | Las sesiones de trabajo con el agente de código, con lo que se corrigió en cada una. |
| [`AGENTS.md`](AGENTS.md) | El contexto para el agente de código: cómo correr, probar y qué no tocar. |

El historial de cada entrega del curso, con su etiqueta, está al final: [Historial de entregas](#historial-de-entregas).

## Diagrama de componentes

Las seis piezas del Core y el módulo de negocio viven dentro de la API (los contenedores están en [Contenedor](#contenedor)). Cada flecha va de la pieza que **requiere** a la que **provee**, y la etiqueta dice para qué. El Core nunca apunta al módulo de negocio (RD-03).

```mermaid
flowchart LR
    subgraph Core["Core: misma especificación para los 25 proyectos"]
        ACC["<b>Control de acceso</b><br/>¿quién eres y qué rol tienes?<br/>✅ Práctica 1"]
        NOTI["<b>Notificaciones</b><br/>bandeja interna y cola de correos<br/>✅ Práctica 5"]
        PERM["<b>Gestión de permisos</b><br/>solicitud → aprobación<br/>✅ Asignación 2"]
        DOC["<b>Manejador de documentos</b><br/>subir, listar, borrado lógico<br/>✅ Práctica 4"]
        REP["<b>Reportes</b><br/>agregación filtrada por rol<br/>✅ Práctica 5"]
        AUD["<b>Auditoría</b><br/>quién cambió qué y cuándo<br/>✅ Asignación 4"]
    end
    subgraph Negocio["Módulo de negocio"]
        MOD["<b>Inventario</b><br/>proveedores, productos, órdenes de compra y existencias<br/>✅ Práctica 3 y proyecto final"]
    end

    ACC -->|"deja cada cambio de rol, estado y contraseña"| AUD
    PERM -->|"deja cada resolución"| AUD
    DOC -->|"deja cada subida y eliminación"| AUD
    ACC -->|"encola los correos de activación y recuperación"| NOTI
    PERM -->|"pregunta quién es y aplica el permiso aprobado"| ACC
    PERM -->|"avisa a los Administradores y al solicitante"| NOTI
    NOTI -->|"pregunta quiénes son los Administradores activos"| ACC
    PERM -->|"reporte de solicitudes con su rango de fechas"| REP
    DOC -->|"pregunta quién es y qué rol tiene"| ACC
    REP -->|"filtra según el rol de quien consulta"| ACC
    MOD -->|"pregunta quién es y qué rol tiene"| ACC
    MOD -->|"pregunta si un permiso está aprobado"| PERM
    MOD -->|"dispara avisos del negocio"| NOTI
    MOD -->|"alimenta un reporte"| REP
    MOD -->|"deja cada cambio de estado de una orden y cada ajuste"| AUD
```

Las seis piezas están construidas (✅). Auditoría no requiere a nadie: las piezas que se auditan (tres del Core y el negocio) la referencian para dejar sus registros, y el host le pasa lo que necesita saber (las entidades auditadas y el día del negocio). Por eso no tiene flechas que salgan de ella. Adjuntar documentos a una orden (RF-NEG-10) es opcional y no está implementado, así que el negocio no tiene flecha hacia el Manejador de documentos.

| Pieza | Proyecto | Interfaz que ofrece a las demás |
|---|---|---|
| Control de acceso | `backend/src/Inventario.Core.ControlAcceso` | `IUsuarioActual` («¿quién es y qué rol?»), `IOtorgamientoPermisos` («desde ahora este usuario puede ejecutar esta operación»), `IDirectorioUsuarios` («¿quiénes son los Administradores activos?»), `IServicioCuentas`, `IServicioSesiones`, `IServicioContrasenas`, `IServicioUsuarios` |
| Gestión de permisos | `backend/src/Inventario.Core.GestionPermisos` | `IServicioSolicitudes` (pedir, consultar, aprobar y rechazar), `IPermisosConcedidos` («¿este usuario tiene aprobado este permiso?») y la máquina de estados `TransicionesSolicitud` |
| Notificaciones | `backend/src/Inventario.Core.Notificaciones` | `INotificador` («avísale a este usuario» o «a los Administradores») e `IServicioNotificaciones` (bandeja, marcar leída, preferencias). Requiere `IDirectorioUsuarios` de Control de acceso e `IColaCorreos` |
| Cola de correos | `backend/src/Inventario.Core.ColaCorreos` | `IColaCorreos.EncolarAsync`, `IConsultaCola` (estado de cada correo) y `ProcesadorCola` (reintentos hasta `COLA_MAX_INTENTOS`) |
| Reportes | `backend/src/Inventario.Core.Reportes` | `RangoFechas` (el rango y su validación). Los reportes: `IReporteSolicitudes` en Gestión de permisos e `IReporteCompras` en el negocio |
| Manejador de documentos | `backend/src/Inventario.Core.Documentos` | `IServicioDocumentos` (subir, listar, consultar, descargar y eliminar) e `IAlmacenArchivos` (dónde vive el contenido de cada archivo) |
| Auditoría | `backend/src/Inventario.Core.Auditoria` | `HistorialAuditoria.Auditar` («deja este cambio en el historial», en el contexto de quien cambia), `MapearHistorialAuditoria` y `ProtegerHistorialAuditoria` (para ese contexto) e `IConsultaAuditoria` (consulta con filtros, solo para el Administrador). No requiere a ninguna otra pieza |
| Módulo de negocio | `backend/src/Inventario.Negocio` | `IServicioProveedores`, `IServicioProductos`, `IServicioOrdenes`, `IServicioExistencias`, `IServicioCotizaciones` y la máquina de estados `TransicionesOrdenCompra`. Requiere `ITasasDeCambio`, que implementa el cliente de la API externa |
| Host de la API | `backend/src/Inventario.Api` | Endpoints HTTP delgados y la tabla de roles por operación (`Acceso/Operaciones.cs`) |
| Enviador | `backend/src/Inventario.Enviador` | Proceso aparte que entrega la cola por SMTP |

Cada pieza tiene su propio esquema en PostgreSQL (`control_acceso`, `gestion_permisos`, `cola_correos`, `notificaciones`, `documentos`, `auditoria` e `inventario`). Ninguna lee las tablas de otra: todo pasa por interfaces. La única tabla que comparten es `auditoria.historial`, y solo para agregarle filas: cada pieza auditada la mapea en su contexto para guardar el registro junto con el cambio ([Auditoría](#decisiones-de-diseño)). Por ejemplo, Gestión de permisos pregunta quién es el usuario con `IUsuarioActual` y otorga el permiso aprobado con `IOtorgamientoPermisos`; nunca toca las tablas de Control de acceso. Del mismo modo, el negocio le pregunta a Gestión de permisos con `IPermisosConcedidos` si un usuario tiene aprobado un permiso, sin conocer los estados de una solicitud. Ningún proyecto `Inventario.Core.*` referencia a `Inventario.Negocio`.

## Requisitos

- **Docker Desktop** con Docker Compose v2 (`docker compose version`), ya iniciado.
- **Git**. Los comandos de abajo funcionan en Git Bash y en PowerShell, salvo los de `curl`, que están escritos para **Git Bash** (en Windows PowerShell 5.1, `curl` es otro comando).
- El puerto **8080** libre. Es el único que publica el proyecto: PostgreSQL, la API y Mailpit solo se ven dentro de la composición, así que no chocan con otros que tengas instalados. Si el 8080 está ocupado, cambia `WEB_PUERTO` y `URL_PUBLICA` en `.env`.

No hace falta instalar .NET, Node ni PostgreSQL: todo se compila y corre dentro de Docker.

## Contenedor

El proyecto completo corre en contenedores y arranca con **un solo comando**. Desde un clon limpio:

```bash
git clone https://github.com/yojairoivan-sketch/Proyecto-Final-P3.git
cd Proyecto-Final-P3
git checkout proyecto-final
cp .env.example .env
docker compose up --build
```

Copiar `.env.example` a `.env` es el único paso previo: trae un valor de ejemplo para cada variable (en PowerShell, `Copy-Item .env.example .env`). La primera vez tarda unos minutos, porque descarga las imágenes y compila. Está listo cuando el registro de `api` dice `Now listening on: http://[::]:8080`. Si quieres recuperar la terminal, agrega `-d`: `docker compose up --build -d`.

| Qué | Dirección |
|---|---|
| **La aplicación** (React) | **http://localhost:8080** |
| La API | http://localhost:8080/api (por ejemplo, http://localhost:8080/api/salud) |
| La bandeja del correo de pruebas (Mailpit) | http://localhost:8080/correo/ |

La portada dice «API: conectada». El primer Administrador se crea al arrancar con los datos de `.env`; con los de ejemplo, entra con **`admin@inventario.local`** y **`Admin12345`**.

**Para detenerlo:** `Ctrl+C` en la terminal de `up` (o `docker compose stop`), y luego `docker compose down`. `down` borra los contenedores, pero no los volúmenes: los datos y los documentos vuelven en el siguiente `docker compose up`. Solo `docker compose down -v` borra los volúmenes.

**La receta.** [`Dockerfile`](Dockerfile), en la raíz, construye la imagen de la aplicación en etapas: `api`, `web`, `enviador` y `pruebas`, y cada servicio elige la suya con `target`. [`.dockerignore`](.dockerignore) deja fuera el historial de git, `.env`, `node_modules`, `bin`, `obj` y `dist`.

**La composición** ([`docker-compose.yml`](docker-compose.yml)). Los servicios se encuentran por su nombre (`db`, `api`, `mailpit`), nunca por `localhost`. No hay pasos a mano: la API crea o actualiza sus tablas al arrancar.

| Servicio | Qué hace | Puerto publicado |
|---|---|---|
| `web` | nginx con la aplicación React. Reenvía `/api/` a `api` y `/correo/` a `mailpit`. | `8080` (o `WEB_PUERTO`) |
| `api` | La API (.NET 10), con las piezas del Core y el negocio. Al arrancar crea las tablas y el primer Administrador. | ninguno |
| `db` | PostgreSQL 17. | ninguno |
| `enviador` | Proceso aparte que entrega la cola de correos cada 5 segundos y reintenta los que fallan hasta `COLA_MAX_INTENTOS` (RF-NOT-09, 10). | ninguno |
| `mailpit` | Servidor SMTP de pruebas: recibe los correos y no envía nada afuera. | ninguno |

| Volumen | Qué guarda |
|---|---|
| `datos-postgres` | La base de datos: usuarios, sesiones, solicitudes, inventario y los registros de los documentos (RD-09). |
| `documentos` | El contenido de los documentos subidos, montado en `/datos/documentos` del servicio `api` (RF-DOC-05). Nunca queda dentro de la imagen. |

Los registros se ven con `docker compose logs api` (o `web`, `enviador`). Para leer la base: `docker compose exec db psql -U inventario -d inventario`.

### Variables de entorno

Todas van en `.env`, que nunca se sube al repositorio (`.gitignore` lo excluye). [`.env.example`](.env.example) las trae todas, cada una con un valor de ejemplo con el que el proyecto arranca. Para un uso real, cambia las contraseñas y pon tu clave de la API.

| Variable | Para qué | Valor de ejemplo |
|---|---|---|
| `POSTGRES_DB` | Nombre de la base de datos. | `inventario` |
| `POSTGRES_USER` | Usuario de la base de datos. | `inventario` |
| `POSTGRES_PASSWORD` | Contraseña de ese usuario. | `clave-de-ejemplo-123` |
| `URL_PUBLICA` | Dirección con la que se abre la aplicación; con ella se arman los enlaces de los correos. | `http://localhost:8080` |
| `WEB_PUERTO` | Puerto de tu equipo en el que responde la aplicación. Si lo cambias, cambia también `URL_PUBLICA`. | `8080` |
| `ADMIN_NOMBRE` | Nombre del primer Administrador, que se crea al arrancar si no existe. | `Administrador` |
| `ADMIN_CORREO` | Correo con el que entra ese Administrador. | `admin@inventario.local` |
| `ADMIN_CONTRASENA` | Su contraseña (8 a 128 caracteres, con letras y números). | `Admin12345` |
| `SMTP_HOST` | Servidor de correo saliente. | `mailpit` |
| `SMTP_PUERTO` | Puerto de ese servidor. | `1025` |
| `SMTP_SEGURIDAD` | `Ninguna`, `StartTls` o `SslAlConectar`. | `Ninguna` |
| `SMTP_USUARIO` | Usuario del servidor de correo. Mailpit acepta cualquiera. | `inventario` |
| `SMTP_CONTRASENA` | Su contraseña (en Gmail, una contraseña de aplicación). | `clave-de-ejemplo` |
| `SMTP_REMITENTE` | Dirección que aparece como remitente. | `inventario@inventario.local` |
| `COLA_MAX_INTENTOS` | Cuántas veces se intenta un correo antes de dejarlo Fallido (1 a 100). Opcional: si falta, 5. | `5` |
| `TASA_CAMBIO_API_CLAVE` | Clave de ExchangeRate-API (ver [API externa](#api-externa)). Con el valor de ejemplo, la cotización se rechaza con un mensaje y lo demás funciona. | `clave-de-ejemplo` |

Si falta una variable obligatoria, `docker compose` se detiene y dice cuál. Solo el enviador recibe las variables `SMTP_*`, así que una operación de la API nunca habla con el servidor de correo; y solo la API recibe `TASA_CAMBIO_API_CLAVE`.

### Datos de demostración

Con la aplicación recién levantada no hay datos de negocio. Para mostrarla con datos, en Git Bash y desde la carpeta del repositorio:

```bash
bash scripts/datos-demo.sh
```

El script ([`scripts/datos-demo.sh`](scripts/datos-demo.sh)) usa **solo la API**, con las mismas reglas que la aplicación: no escribe en la base. Crea dos usuarios Estándar, Marta (`marta@ejemplo.com`) y Julio (`julio@ejemplo.com`), los dos con la contraseña `demo1234`, y los activa con el enlace que les llega a Mailpit. Después crea 3 proveedores, 8 productos y 5 órdenes de compra (2 Recibidas, 1 Enviada, 1 en Borrador armada por Marta y 1 Cancelada), registra ventas que dejan el aceite y los espaguetis por debajo de su punto de reorden (los Administradores reciben el aviso), hace un ajuste de la sal y deja a Marta pidiendo el permiso `AjustarExistencia`. Tarda unos 30 segundos y al final dice con qué usuarios entrar.

Se puede correr otra vez: si los datos ya están, lo dice y no toca nada. Si cambiaste el Administrador o el puerto en `.env`, pásalos: `ADMIN_CORREO=… ADMIN_CONTRASENA=… BASE=http://localhost:8080 bash scripts/datos-demo.sh`. Para volver a empezar con la base vacía: `docker compose down -v` y `docker compose up -d`.

Las secciones de abajo («Cómo provocar cada criterio…», Auditoría, Notificaciones) crean sus propios datos y suponen una base vacía: no las mezcles con los datos de demostración.

### Correo real (Gmail)

Para que los correos lleguen a una bandeja real (por ejemplo, al registrarte con tu propio correo), usa una cuenta de Gmail con verificación en dos pasos:

1. En https://myaccount.google.com/apppasswords crea una contraseña de aplicación (16 letras).
2. En `.env` pon:
   - `SMTP_HOST=smtp.gmail.com`
   - `SMTP_PUERTO=587`
   - `SMTP_SEGURIDAD=StartTls`
   - `SMTP_USUARIO` y `SMTP_REMITENTE`: tu dirección de Gmail.
   - `SMTP_CONTRASENA`: la contraseña de aplicación, sin espacios.
3. Aplica el cambio con `docker compose up -d`, que vuelve a crear el enviador con las variables nuevas. Desde ahí, cada correo llega a la bandeja del destinatario en unos segundos y su enlace abre `URL_PUBLICA`.

## API externa

| | |
|---|---|
| **Qué API es** | [ExchangeRate-API](https://www.exchangerate-api.com), tasas de cambio entre monedas. Exige una clave; el plan gratis la da al registrarse. |
| **Qué operación la usa** | **Cotizar una orden de compra en otra moneda** (funcionalidad 8 del negocio): `GET /api/ordenes/{id}/cotizacion?moneda=USD`. Los costos del inventario se registran en pesos dominicanos (DOP). La operación toma el total de la orden, le pide a la API la tasa DOP → moneda y devuelve el total convertido, redondeado a 2 decimales. Sirve, por ejemplo, para pagarle en dólares a un proveedor del exterior. |
| **Variable** | `TASA_CAMBIO_API_CLAVE`, en `.env`. Compose se la pasa solo a `api`, y el código la lee de la variable de entorno (RD-10). |
| **Código** | [`TasasExchangeRateApi.cs`](backend/src/Inventario.Negocio/Cotizaciones/TasasExchangeRateApi.cs) (el cliente de la API) y [`ServicioCotizaciones.cs`](backend/src/Inventario.Negocio/Cotizaciones/ServicioCotizaciones.cs) (la operación). |

La clave no está en el código, ni en el `Dockerfile`, ni en `docker-compose.yml`, ni en la imagen, ni en ningún commit: solo en tu `.env`, que `.gitignore` excluye. La API la recibe en la ruta de la URL, así que esa URL nunca se escribe en el registro.

**Para usar tu clave:** regístrate gratis en https://www.exchangerate-api.com, confirma tu correo, copia la clave que te dan y ponla en `.env` (`TASA_CAMBIO_API_CLAVE=tu-clave`). Después corre `docker compose up -d`, que vuelve a crear `api` con la variable nueva.

**Un ejemplo real.** Esta es la orden de la [sección 8](#funcionalidad-3-armar-una-orden-de-compra) (10 sacos de arroz a 850 DOP y 24 botellas de aceite a 210.50 DOP), cotizada en dólares:

```bash
curl -s "$API/ordenes/$ORDEN/cotizacion?moneda=USD" -H "$E"
```

Respuesta obtenida el 9 de noviembre de 2026, hora de República Dominicana (formateada para leerla):

```json
{
  "mensaje": "La orden 3 suma 13,552.00 DOP, unos 222.79 USD con la tasa de ExchangeRate-API.",
  "cotizacion": {
    "ordenId": 3,
    "proveedor": "Molinos del Norte",
    "estado": "Borrador",
    "monedaOrden": "DOP",
    "total": 13552,
    "moneda": "USD",
    "tasa": 0.01644,
    "totalConvertido": 222.79,
    "tasaActualizadaEn": "2026-11-10T00:00:01+00:00",
    "fuente": "ExchangeRate-API"
  }
}
```

Para esa cotización, ExchangeRate-API respondió esto a `GET https://v6.exchangerate-api.com/v6/<clave>/pair/DOP/USD` (sin la clave):

```json
{
  "result": "success",
  "documentation": "https://www.exchangerate-api.com/docs",
  "terms_of_use": "https://www.exchangerate-api.com/terms",
  "time_last_update_unix": 1794268801,
  "time_last_update_utc": "Tue, 10 Nov 2026 00:00:01 +0000",
  "time_next_update_unix": 1794355201,
  "time_next_update_utc": "Wed, 11 Nov 2026 00:00:01 +0000",
  "base_code": "DOP",
  "target_code": "USD",
  "conversion_rate": 0.01644
}
```

La cuenta: 13 552 DOP × 0.01644 = 222.79 USD, redondeado a 2 decimales.

**Sin clave o con la API caída (RD-07, RD-08).** La cotización responde **503** con un mensaje que se entiende, y el resto del proyecto sigue funcionando:

| Situación | Respuesta |
|---|---|
| La clave de ejemplo de `.env.example` | 503: «El servicio de tasas de cambio no aceptó la clave de TASA_CAMBIO_API_CLAVE (respondió «invalid-key»). Pon en .env tu clave de exchangerate-api.com, con la cuenta ya confirmada.» Para una clave inventada, la API a veces responde `inactive-account` en vez de `invalid-key`; el mensaje es el mismo. |
| `TASA_CAMBIO_API_CLAVE` vacía o sin definir | 503: «La cotización en otra moneda no está disponible: falta la clave de la API de tasas de cambio (variable TASA_CAMBIO_API_CLAVE en .env).» No se llama a la API. |
| La API no responde (sin red, caída o más de 10 s) | 503: «El servicio de tasas de cambio no respondió. Intenta de nuevo en unos minutos.» |
| Se agotaron las consultas del mes | 503: «Se agotaron las consultas del mes en el servicio de tasas de cambio…» |

Lo que pasa cuando la API no responde se comprueba en las pruebas, sin internet: `SiLaApiNoRespondeSeRechazaSinExcepcion` y `SiLaApiTardaDemasiadoSeRechazaSinExcepcion` ([Pruebas](#pruebas)). Para verlo en la aplicación, apaga la red del equipo y repite la cotización. Las filas para provocar cada caso están en la [funcionalidad 8](#funcionalidad-8-cotizar-una-orden-en-otra-moneda-api-externa).

## Notificaciones

Pieza 4 del Core ([`Inventario.Core.Notificaciones`](backend/src/Inventario.Core.Notificaciones)). Cada aviso queda en la **bandeja interna** del destinatario y, si no desactivó el correo, también se **encola un correo** con el mismo asunto (RF-NOT-06). La pieza nunca habla con el servidor de correo: el correo sale después por la cola (RF-NOT-08). Los criterios con los que se aceptó están en [`docs/criterios-notificaciones-reportes.md`](docs/criterios-notificaciones-reportes.md).

| Evento | Quién recibe | Dónde se dispara |
|---|---|---|
| Se crea una solicitud de permiso (RF-NOT-01) | Cada Administrador **activo**, y nadie más | `ServicioSolicitudes.CrearAsync` (Gestión de permisos) |
| Se aprueba o se rechaza una solicitud (RF-NOT-02) | El solicitante: «aprobada» o «rechazada» y, si se rechazó, el motivo | `ServicioSolicitudes.AprobarAsync` y `RechazarAsync` |
| **Evento del negocio:** se recibe una orden de compra, Enviada → Recibida (RF-NOT-03, RF-NEG-07) | Cada Administrador activo: número de la orden, proveedor, productos y total. La existencia ya cambió. | `ServicioOrdenes.CambiarEstadoAsync` (módulo de negocio) |
| **Evento del negocio:** un producto queda por debajo de su punto de reorden por una salida o un ajuste (RF-NOT-03, RF-NEG-07, criterios N-16 a N-20) | Cada Administrador activo: «Stock bajo: …», quién lo dejó así, cuánto queda y el punto de reorden. Se avisa al **cruzar** el punto, no en cada salida mientras siga bajo; si se repone y vuelve a bajar, avisa otra vez. | `ServicioExistencias.RegistrarSalidaAsync` y `AjustarAsync` (módulo de negocio) |

Una operación que se rechaza (por ejemplo, rechazar sin motivo, o una salida mayor que la existencia) no avisa a nadie. Si dos salidas llegan a la vez, una se guarda y la otra recibe 409 (la existencia cambió mientras tanto), así que el aviso de stock bajo sale una sola vez. Quiénes son los Administradores activos se le pregunta a Control de acceso con `IDirectorioUsuarios`; las otras piezas avisan con `INotificador`.

| Operación | Endpoint | Quién |
|---|---|---|
| Ver mis notificaciones, con `noLeidas` y cada una con `leida` (RF-NOT-04) | `GET /api/notificaciones` (`?estado=NoLeidas` o `?estado=Leidas` para filtrar) | Cualquiera con sesión; solo ve las suyas |
| Marcar una como leída (RF-NOT-05) | `POST /api/notificaciones/{id}/leida` | Solo el destinatario. Una ajena responde 404 «La notificación no existe», también para un Administrador |
| Ver y cambiar el canal de correo (RF-NOT-07) | `GET` y `PUT /api/notificaciones/preferencias` con `{"correo": false}` o `true` | Cada uno el suyo. El canal interno no se puede apagar |
| Consultar la cola de correos (RF-NOT-11) | `GET /api/cola-correos` (`?estado=Pendiente`, `Enviado` o `Fallido`) | Solo Administrador; un Estándar recibe 403 |

Sin sesión, todas responden 401. Las notificaciones viven en el esquema `notificaciones` de PostgreSQL (`notificaciones` y `preferencias`).

**En la interfaz:** enlace «Notificaciones» de la barra (`/notificaciones`). Muestra cuántas tienes sin leer, la lista (las no leídas en negrita) con el filtro «todas / solo las no leídas / solo las leídas», el botón «Marcar como leída» y la casilla «Recibir también un correo por cada notificación». Un Administrador ve además la «Cola de correos»: cuántos hay en cada estado y cada correo con su estado, intentos, fechas y último error.

### Cola de correos: procesador, reintentos y máximo de intentos

- **El procesador** es el servicio `enviador` de compose (un proceso aparte, RF-NOT-09): cada 5 segundos toma los correos Pendientes y los entrega. Para ejecutarlo a mano, una sola pasada: `docker compose stop enviador` y después `docker compose run --rm enviador --una-vez` (escribe «Enviados: N…» o «No hay correos pendientes.»). Vuelve a dejarlo vigilando con `docker compose start enviador`.
- **Máximo de intentos: 5** (variable `COLA_MAX_INTENTOS` en `.env`, de 1 a 100). Cada pasada intenta una vez cada correo Pendiente. Si falla, el correo sigue Pendiente con `intentos` + 1, la fecha del intento y `ultimo_error`; en el quinto fallo queda **Fallido** y no se vuelve a intentar, pero no se borra (RF-NOT-10). Un correo cuyo destinatario no es una dirección que se pueda entregar (por ejemplo `prueba.@ejemplo.com`) no gasta intentos: queda Fallido al encolarse, con `intentos` 0 y el motivo en `ultimo_error` (hallazgo 1 de la [Asignación 3](docs/bitacora-asignacion-3.md)).
- **Un correo Enviado no se repite** (RF-NOT-12): cada correo se toma con `FOR UPDATE SKIP LOCKED` y pasa a Enviado en la misma transacción, así que correr el procesador dos veces (o dos procesadores a la vez) no lo manda dos veces.
- **Credenciales** (RF-NOT-13): las `SMTP_*` solo están en `.env` y solo las recibe el enviador.

### Cómo provocar cada evento

**Preparación.** Además del Administrador de `.env` hacen falta dos usuarios Estándar, Elena y Pablo, y un segundo Administrador, Rosa (se registra como Estándar y el Administrador le cambia el rol). La función `cuenta` registra una cuenta, espera su correo de activación en Mailpit y la activa. En Git Bash:

```bash
API=http://localhost:8080/api; J='Content-Type: application/json'
token() { curl -s $API/acceso/sesion -H "$J" -d "{\"correo\":\"$1\",\"contrasena\":\"$2\"}" | sed -nE 's/.*"token":"([^"]+)".*/\1/p'; }
cuenta() {
  curl -s $API/acceso/registro -H "$J" -d "{\"nombre\":\"$1\",\"correo\":\"$2\",\"contrasena\":\"clave1234\"}"; echo
  for i in $(seq 60); do ID=$(curl -s "http://localhost:8080/correo/api/v1/search?query=to:$2" | grep -o '"ID":"[^"]*"' | head -1 | cut -d'"' -f4); [ -n "$ID" ] && break; sleep 1; done
  curl -s $API/acceso/activar -H "$J" -d "{\"token\":\"$(curl -s http://localhost:8080/correo/view/$ID.txt | grep -o 'token=[A-Za-z0-9_-]*' | cut -d= -f2)\"}"; echo
}
primer_id() { tee /dev/stderr | grep -o '"id":[0-9]*' | head -1 | cut -d: -f2; }
bandeja() { curl -s "$API/notificaciones${2:-}" -H "Authorization: Bearer $1"; echo; }
cuenta Elena elena@ejemplo.com; cuenta Pablo pablo@ejemplo.com; cuenta Rosa rosa@ejemplo.com
TOKEN_ADMIN=$(token admin@inventario.local Admin12345); AD="Authorization: Bearer $TOKEN_ADMIN"
ROSA_ID=$(curl -s $API/yo -H "Authorization: Bearer $(token rosa@ejemplo.com clave1234)" | grep -o '"id":[0-9]*' | cut -d: -f2)
curl -s -X PUT $API/usuarios/$ROSA_ID/rol -H "$AD" -H "$J" -d '{"rol":"Administrador"}'; echo
TOKEN_ROSA=$(token rosa@ejemplo.com clave1234); TOKEN_ELENA=$(token elena@ejemplo.com clave1234); TOKEN_PABLO=$(token pablo@ejemplo.com clave1234)
EL="Authorization: Bearer $TOKEN_ELENA"; PA="Authorization: Bearer $TOKEN_PABLO"
echo "$TOKEN_ADMIN / $TOKEN_ROSA / $TOKEN_ELENA / $TOKEN_PABLO"
```

Se ven tres «Cuenta activada. Ya puedes iniciar sesión.», el cambio de rol de Rosa y los cuatro tokens. `primer_id` muestra la respuesta y guarda el primer `id`; `bandeja <token> [filtro]` muestra las notificaciones de ese usuario. Sigue las filas en orden: cada una usa lo que dejó la anterior.

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Crear una solicitud avisa a los Administradores (RF-NOT-01) | `SOL=$(curl -s $API/solicitudes -H "$EL" -H "$J" -d '{"permiso":"ListarUsuarios","justificacion":"Revisar cuentas"}' \| primer_id); echo; echo $SOL` | 201 «Solicitud creada…». El número queda en `SOL`. |
| …los dos la tienen sin leer | `bandeja $TOKEN_ADMIN; bandeja $TOKEN_ROSA` | Cada uno: `"noLeidas":1` y una notificación «Nueva solicitud de permiso: ListarUsuarios», «Elena (elena@ejemplo.com) pidió el permiso ListarUsuarios…», `"leida":false`. |
| …y nadie más | `bandeja $TOKEN_ELENA; bandeja $TOKEN_PABLO` | Los dos: `{"noLeidas":0,"notificaciones":[]}`. |
| Rechazar avisa al solicitante con el motivo (RF-NOT-02) | `curl -s -X POST $API/solicitudes/$SOL/rechazar -H "$AD" -H "$J" -d '{"motivo":"No aplica"}'; echo; bandeja $TOKEN_ELENA` | «Solicitud rechazada…», y en la bandeja de Elena: «Tu solicitud de permiso fue rechazada: ListarUsuarios», «… Motivo: No aplica». |
| Aprobar avisa al solicitante (RF-NOT-02) | `SOL2=$(curl -s $API/solicitudes -H "$PA" -H "$J" -d '{"permiso":"ListarUsuarios"}' \| primer_id); echo; curl -s -X POST $API/solicitudes/$SOL2/aprobar -H "$AD"; echo; bandeja $TOKEN_PABLO` | «Solicitud aprobada…», y en la bandeja de Pablo: «Tu solicitud de permiso fue aprobada: ListarUsuarios». |
| Llega también por correo (RF-NOT-06) | Abre http://localhost:8080/correo/ | Hay un correo para elena@ejemplo.com «Tu solicitud de permiso fue rechazada: ListarUsuarios» y uno para pablo@ejemplo.com «…fue aprobada…», con el mismo texto que la notificación. Los Administradores tienen el de «Nueva solicitud de permiso». |
| El evento del negocio (RF-NOT-03): Elena recibe una orden | `PROV=$(curl -s $API/proveedores -H "$AD" -H "$J" -d '{"nombre":"Molinos del Norte","telefono":"809-555-0101","correo":"ventas@molinos.com"}' \| primer_id); echo; PROD=$(curl -s $API/productos -H "$AD" -H "$J" -d '{"nombre":"Arroz","sku":"ARR-N1","unidadMedida":"saco","puntoReorden":5}' \| primer_id); echo; ORD=$(curl -s $API/ordenes -H "$EL" -H "$J" -d "{\"proveedorId\":$PROV}" \| primer_id); echo` | Tres respuestas 201: el proveedor, el producto y la orden en Borrador (su número queda en `ORD`). |
| …le agrega una línea, se envía y Elena la recibe | `curl -s $API/ordenes/$ORD/lineas -H "$EL" -H "$J" -d "{\"productoId\":$PROD,\"cantidad\":10,\"costoUnitario\":850}"; echo; curl -s $API/ordenes/$ORD/estado -H "$AD" -H "$J" -d '{"hacia":"Enviada"}'; echo; curl -s $API/ordenes/$ORD/estado -H "$EL" -H "$J" -d '{"hacia":"Recibida"}'; echo` | La orden pasa a Enviada y luego a Recibida, con `"recibidaEn"`. |
| …y los Administradores se enteran | `bandeja $TOKEN_ROSA "?estado=NoLeidas"; bandeja $TOKEN_ELENA "?estado=NoLeidas"` | Rosa: «Orden de compra N recibida», «Elena recibió la orden de compra N de Molinos del Norte: 1 producto(s) por un total de 8500 DOP…». Elena: ninguna nueva por esto (`"noLeidas":1`, la del rechazo). |
| Solo se ven las propias (RF-NOT-04) | `bandeja $TOKEN_ELENA "?estado=NoLeidas"; bandeja $TOKEN_PABLO "?estado=Leidas"; curl -s -w ' [%{http_code}]\n' $API/notificaciones` | Elena: solo la suya del rechazo. Pablo: `"notificaciones":[]` (todavía no leyó nada). Sin sesión: 401. |
| Marcar la de otro se rechaza (RF-NOT-05) | `NOTI=$(bandeja $TOKEN_ELENA \| primer_id); curl -s -w ' [%{http_code}]\n' -X POST $API/notificaciones/$NOTI/leida -H "$PA"; curl -s -w ' [%{http_code}]\n' -X POST $API/notificaciones/$NOTI/leida -H "$AD"` | Pablo y el Administrador: 404 «La notificación no existe.» La de Elena sigue `"leida":false`. |
| Marcar la propia (RF-NOT-05) | `curl -s -X POST $API/notificaciones/$NOTI/leida -H "$EL"; echo; bandeja $TOKEN_ELENA "?estado=NoLeidas"` | `"leida":true` con su `"leidaEn"`, y la bandeja de no leídas queda `{"noLeidas":0,"notificaciones":[]}`. Repetirlo responde 200 y no cambia la fecha. |
| Desactivar el correo (RF-NOT-07) | `curl -s -X PUT $API/notificaciones/preferencias -H "$EL" -H "$J" -d '{"correo":false}'; echo; curl -s $API/cola-correos -H "$AD" \| grep -o '"destinatario":"elena@ejemplo.com"' \| wc -l` | «Recibirás tus notificaciones solo dentro del sistema…» `"correo":false`. El número es la cantidad de correos que Elena tiene en la cola (por ejemplo 2: la activación y el rechazo). |
| …le llega otra notificación | `SOL3=$(curl -s $API/solicitudes -H "$EL" -H "$J" -d '{"permiso":"ReactivarUsuario"}' \| primer_id); echo; curl -s -X POST $API/solicitudes/$SOL3/rechazar -H "$AD" -H "$J" -d '{"motivo":"Tampoco"}'; echo; bandeja $TOKEN_ELENA "?estado=NoLeidas"` | En su bandeja: «…fue rechazada: ReactivarUsuario», «… Motivo: Tampoco». |
| …y no se encoló ningún correo para ella | `curl -s $API/cola-correos -H "$AD" \| grep -o '"destinatario":"elena@ejemplo.com"' \| wc -l` | El mismo número de antes. Los Administradores sí recibieron su correo de «Nueva solicitud de permiso: ReactivarUsuario»: la preferencia es de cada usuario. |
| Consultar la cola (RF-NOT-11) | `curl -s $API/cola-correos -H "$AD"; echo; curl -s -w ' [%{http_code}]\n' $API/cola-correos -H "$EL"` | Administrador: `{"pendientes":…,"enviados":…,"fallidos":…,"correos":[{"id":…,"destinatario":…,"asunto":…,"estado":"Enviado","intentos":1,"creadoEn":…,"ultimoIntentoEn":…,"enviadoEn":…,"ultimoError":null},…]}`, sin el cuerpo de los correos. Elena: 403. |
| **Aviso de stock bajo** (RF-NOT-03, criterio N-16): Pablo saca 6 de los 10 sacos de arroz (punto de reorden 5) | `curl -s $API/productos/$PROD/salidas -H "$PA" -H "$J" -d '{"cantidad":6,"motivo":"Venta"}' \| grep -o '"mensaje":"[^"]*"'; bandeja $TOKEN_ROSA "?estado=NoLeidas" \| grep -o '"titulo":"Stock bajo[^"]*","mensaje":"[^"]*"'` | «Salida registrada. Existencia de Arroz: 4.» y, en la bandeja de Rosa (y en la del Administrador), «Stock bajo: Arroz», «Pablo registró una salida de 6 saco (Venta). Quedan 4 saco de Arroz (ARR-N1) y su punto de reorden es 5: hay que pedirlo.» Pablo y Elena no reciben nada. |
| …mientras siga bajo no se repite (N-17) | `curl -s $API/productos/$PROD/salidas -H "$PA" -H "$J" -d '{"cantidad":1,"motivo":"Venta"}' \| grep -o '"mensaje":"[^"]*"'; bandeja $TOKEN_ROSA \| grep -o '"titulo":"Stock bajo' \| wc -l` | «Salida registrada. Existencia de Arroz: 3.» y `1`: sigue habiendo un solo aviso de stock bajo. |
| …y vuelve a avisar si se repone y baja otra vez (N-19) | `curl -s $API/productos/$PROD/ajuste -H "$AD" -H "$J" -d '{"existenciaContada":10,"motivo":"Conteo"}' \| grep -o '"mensaje":"[^"]*"'; curl -s $API/productos/$PROD/salidas -H "$PA" -H "$J" -d '{"cantidad":8,"motivo":"Venta"}' \| grep -o '"mensaje":"[^"]*"'; bandeja $TOKEN_ROSA \| grep -o '"titulo":"Stock bajo' \| wc -l` | «Existencia ajustada. Existencia de Arroz: 10.» (subir no avisa), «Salida registrada. Existencia de Arroz: 2.» y `2`: volvió a cruzar el punto. |

### Cómo provocar un fallo de envío

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| La operación no depende del servidor de correo (RF-NOT-08) | `docker compose stop mailpit` y después `curl -s -w ' [%{http_code}]\n' $API/solicitudes -H "$PA" -H "$J" -d '{"permiso":"ReactivarUsuario"}'` | 201 enseguida. Los correos para los Administradores («Nueva solicitud de permiso: ReactivarUsuario») quedan en la cola. |
| Se reintenta (RF-NOT-10) | Unos 20 segundos después: `curl -s "$API/cola-correos?estado=Pendiente" -H "$AD"` | Esos correos siguen Pendientes con `"intentos"` de 1 en adelante y `"ultimoError":"SocketException: Name or service not known"` (el nombre `mailpit` ya no existe en la red). Cada intento fallido tarda unos segundos, así que una pasada con varios correos tarda más que 5 s. |
| Agotados los 5 intentos queda Fallido (RF-NOT-10) | Con Mailpit apagado, unos dos minutos después: `curl -s "$API/cola-correos?estado=Fallido" -H "$AD"` y `docker compose logs enviador` | Cada uno con `"estado":"Fallido","intentos":5` y su `"ultimoError"`, y `"pendientes":0`. El enviador escribió «Fallidos (agotaron los 5 intentos): N» en la pasada del quinto intento. |
| Un Fallido no se vuelve a intentar | `docker compose start mailpit`, espera 10 segundos y repite `curl -s "$API/cola-correos?estado=Fallido" -H "$AD"` | Siguen Fallido con 5 intentos y el mismo `ultimoIntentoEn`: no llegan a Mailpit. (Si enciendes Mailpit **antes** del quinto intento, el correo sale en la siguiente pasada y queda Enviado con los intentos que llevaba.) Mailpit guarda los correos en memoria: al detenerlo, su bandeja vuelve vacía, pero la cola de la aplicación conserva el estado de cada correo. |
| Correr el procesador dos veces no duplica (RF-NOT-12) | Con Mailpit encendido: `docker compose stop enviador`, luego `curl -s $API/solicitudes -H "$PA" -H "$J" -d '{"permiso":"AjustarExistencia"}'; echo`, y después `docker compose run --rm enviador --una-vez` dos veces seguidas | La primera pasada: «Enviados: 2…». La segunda: «No hay correos pendientes.» En Mailpit, cada Administrador tiene ese correo una sola vez. Al terminar: `docker compose start enviador`. |

## Reportes

Pieza 5 del Core ([`Inventario.Core.Reportes`](backend/src/Inventario.Core.Reportes)): el rango de fechas que comparten los reportes y cómo se valida. Cada reporte vive junto a sus datos y agrupa **en PostgreSQL** (`GROUP BY` con `COUNT` y `SUM`), nunca trayendo los registros para sumarlos en la API ni en la interfaz (RF-REP-03).

| Reporte | Endpoint | Qué responde |
|---|---|---|
| Del Core (RF-REP-01): solicitudes de permiso por mes y por estado | `GET /api/reportes/solicitudes?desde=AAAA-MM-DD&hasta=AAAA-MM-DD` | Cuántas solicitudes se crearon en el período, por estado (`porEstado`) y por mes y estado (`porMes`). |
| Del negocio (RF-REP-02, RF-NEG-08): **«¿Cuánto le compramos a cada proveedor en el período?»** | `GET /api/reportes/compras-por-proveedor?desde=AAAA-MM-DD&hasta=AAAA-MM-DD` | Por proveedor: cuántas órdenes se **recibieron** en el período, el monto total (suma de cantidad × costo de sus líneas, en DOP) y el promedio por orden. Las órdenes en Borrador, Enviada o Cancelada no cuentan. Sirve para saber a quién se le compra más y negociar con él. |

- **Rango de fechas (RF-REP-05).** `desde` y `hasta` son obligatorias, en formato `AAAA-MM-DD`, y son días del calendario del negocio, en **hora de Santo Domingo** (UTC−4 todo el año): el rango va desde `desde` a las 00:00 hasta el final de `hasta`, con los dos días completos. Las fechas se siguen guardando en UTC (RD-11); el reporte convierte los límites, así una orden recibida el 31 de octubre a las 22:30 cuenta en octubre (hallazgo 3 de la [Asignación 3](docs/bitacora-asignacion-3.md)). Hasta 731 días por consulta, con fechas entre 1900 y 2100. Una fecha que no es fecha o que está fuera de esos años, `desde` posterior a `hasta` o un rango más largo responden 400 con un mensaje que dice qué corregir. El reporte de solicitudes usa la fecha de creación; el de compras, la fecha en que la orden se recibió.
- **Rol (RF-REP-04).** Un Administrador ve los datos de todos. Un Estándar solo cuenta sus propias solicitudes y las órdenes que él creó; la respuesta lo dice con `"soloLasMias":true`.
- Los dos exigen sesión (401 sin ella).
- **En la interfaz:** enlace «Reportes» de la barra (`/reportes`): «Desde» y «Hasta» (por defecto, del primer día del mes a hoy) y «Consultar» muestran las dos tablas tal como las devuelve la API.

**Cómo consultarlos.** Con la preparación de [Notificaciones](#cómo-provocar-cada-evento) (que dejó solicitudes de Elena y Pablo y la orden que recibió Elena), y una orden más del Administrador:

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Preparación | `HOY=$(date -u +%F); MES=$(date -u +%Y-%m); ORD2=$(curl -s $API/ordenes -H "$AD" -H "$J" -d "{\"proveedorId\":$PROV}" \| primer_id); echo; curl -s $API/ordenes/$ORD2/lineas -H "$AD" -H "$J" -d "{\"productoId\":$PROD,\"cantidad\":2,\"costoUnitario\":850}"; echo; curl -s $API/ordenes/$ORD2/estado -H "$AD" -H "$J" -d '{"hacia":"Enviada"}'; echo; curl -s $API/ordenes/$ORD2/estado -H "$AD" -H "$J" -d '{"hacia":"Recibida"}'; echo` | Una segunda orden de Molinos del Norte, recibida, de 1700 DOP. |
| Reporte del Core con agregación (RF-REP-01, 03) | `curl -s "$API/reportes/solicitudes?desde=$MES-01&hasta=$HOY" -H "$AD"; echo` | `"soloLasMias":false,"total":5`: 3 si te saltaste [Cómo provocar un fallo de envío](#cómo-provocar-un-fallo-de-envío), que deja dos Pendientes de Pablo, y más si ya había otras. `porEstado` (por ejemplo `Pendiente` 2, `Aplicada` 1, `Rechazada` 2) y `porMes` con una fila por estado del mes: menos filas que solicitudes. |
| Un Estándar solo ve lo suyo (RF-REP-04) | `curl -s "$API/reportes/solicitudes?desde=$MES-01&hasta=$HOY" -H "$EL"; echo` | `"soloLasMias":true,"total":2` (las dos de Elena, las dos Rechazadas). |
| Reporte del negocio (RF-REP-02, 03) | `curl -s "$API/reportes/compras-por-proveedor?desde=$MES-01&hasta=$HOY" -H "$AD"; echo` | `"pregunta":"¿Cuánto le compramos a cada proveedor en el período? (órdenes recibidas, en DOP)"`, y para Molinos del Norte `"ordenes":2,"montoTotal":10200,"promedioPorOrden":5100`: una fila por proveedor, no una por orden. |
| Un Estándar solo cuenta sus órdenes (RF-REP-04) | `curl -s "$API/reportes/compras-por-proveedor?desde=$MES-01&hasta=$HOY" -H "$EL"; echo; curl -s "$API/reportes/compras-por-proveedor?desde=$MES-01&hasta=$HOY" -H "$PA"; echo` | Elena: `"soloLasMias":true,"ordenesRecibidas":1,"montoTotal":8500`. Pablo, que no creó órdenes: `"ordenesRecibidas":0,"montoTotal":0,"proveedores":[]`. |
| Otro rango, otro resultado (RF-REP-05) | `curl -s "$API/reportes/solicitudes?desde=2026-01-01&hasta=2026-01-31" -H "$AD"; echo; curl -s "$API/reportes/compras-por-proveedor?desde=2026-01-01&hasta=2026-01-31" -H "$AD"; echo` | Sobre los mismos datos, enero da `"total":0` y `"ordenesRecibidas":0`. |
| Un rango inválido (RF-REP-05, RD-07) | `curl -s -w ' [%{http_code}]\n' "$API/reportes/compras-por-proveedor?desde=2026-12-01&hasta=2026-11-01" -H "$AD"; curl -s -w ' [%{http_code}]\n' "$API/reportes/solicitudes?desde=ayer&hasta=$HOY" -H "$AD"` | 400 «La fecha desde (2026-12-01) es posterior a hasta (2026-11-01)…» y 400 «La fecha desde «ayer» no es válida…». |
| Sin sesión | `curl -s -w ' [%{http_code}]\n' "$API/reportes/solicitudes?desde=$HOY&hasta=$HOY"` | 401. |

## Auditoría

Pieza 6 del Core, en [`backend/src/Inventario.Core.Auditoria`](backend/src/Inventario.Core.Auditoria). Hace con los datos de la aplicación lo que `git log` hace con el repositorio: guarda quién cambió qué, cuándo y qué había antes. La comparación campo por campo de un registro con un commit está en la [bitácora de la Asignación 4](docs/bitacora-asignacion-4.md).

### Qué guarda cada registro (RF-AUD-01)

| Campo | Qué es | Ejemplo |
|---|---|---|
| `id` | El número del registro. Crece con cada uno. | `14` |
| `fechaHora` | Cuándo, en UTC. Sale del mismo reloj que el cambio (RD-11): es la misma hora que queda en la entidad (`resueltaEn`, `subidoEn`, `eliminadoEn`). | `2026-11-22T18:05:41.123456+00:00` |
| `usuarioId`, `usuarioCorreo`, `usuarioRol` | Quién actuó y con qué rol lo hizo. | `1`, `admin@inventario.local`, `Administrador` |
| `accion` | Qué hizo. Se llama como la operación de la API que lo provoca. | `CambiarRol` |
| `entidad`, `entidadId` | Qué tipo de cosa cambió, y cuál. | `Usuario`, `3` |
| `valorAnterior`, `valorNuevo` | JSON con los campos que cambiaron, antes y después. Nunca vacíos. | `{"rol":"Estándar"}` y `{"rol":"Administrador"}` |

Un registro al que le falte cualquiera de esos datos no se puede crear: la pieza lo rechaza antes de guardarlo y las columnas no admiten nulos.

### Qué se audita (RF-AUD-02 a 05, y el rastro del negocio)

| Evento | `accion` | `entidad` | `valorAnterior` → `valorNuevo` |
|---|---|---|---|
| Aprobar una solicitud de permiso (RF-AUD-02) | `AprobarSolicitud` | `SolicitudPermiso` | `{"estado":"Pendiente","permiso":…,"solicitante":…}` → `{"estado":"Aprobada","permiso":…}` |
| Rechazar una solicitud de permiso (RF-AUD-02) | `RechazarSolicitud` | `SolicitudPermiso` | `{"estado":"Pendiente",…}` → `{"estado":"Rechazada","permiso":…,"motivo":…}` |
| Subir un documento (RF-AUD-03) | `SubirDocumento` | `Documento` | `{"estado":"No existía"}` → `{"estado":"Vigente","nombre":…,"tipo":…,"tamanoBytes":…}` |
| Eliminar un documento (RF-AUD-03) | `EliminarDocumento` | `Documento` | `{"estado":"Vigente","nombre":…}` → `{"estado":"Eliminado","nombre":…}` |
| Cambiar el rol de un usuario (RF-AUD-04) | `CambiarRol` | `Usuario` | `{"rol":"Estándar"}` → `{"rol":"Administrador"}` |
| Desactivar un usuario (RF-AUD-04) | `DesactivarUsuario` | `Usuario` | `{"estado":"Activo"}` → `{"estado":"Desactivado","sesionesCerradas":…}` |
| Reactivar un usuario (RF-AUD-04) | `ReactivarUsuario` | `Usuario` | `{"estado":"Desactivado"}` → `{"estado":"Activo"}` |
| Un Administrador fuerza el restablecimiento (RF-AUD-05) | `ForzarRestablecimiento` | `Usuario` | `{"contrasena":"la anterior (no se guarda)"}` → `{"contrasena":"anulada hasta que el usuario defina otra con el código que recibe por correo","iniciadoPor":"Administrador","sesionesCerradas":…}` |
| El usuario define su contraseña con un código (RF-AUD-05) | `RestablecerContrasena` | `Usuario` | `{"contrasena":"la anterior (no se guarda)"}` → `{"contrasena":"una nueva (no se guarda)","iniciadoPor":…,"sesionesCerradas":…}` |
| El usuario cambia su contraseña escribiendo la actual | `CambiarContrasena` | `Usuario` | Igual que el anterior, con `"iniciadoPor":"PropioUsuario"` |
| Una orden de compra cambia de estado (negocio) | `CambiarEstadoOrden` | `OrdenDeCompra` | `{"estado":"Borrador","proveedor":…}` → `{"estado":"Enviada","proveedor":…}`; al recibirla, también `"entradas":[{"sku":…,"cantidad":…}]` |
| Ajuste de existencia por conteo físico (negocio) | `AjustarExistencia` | `Producto` | `{"existencia":…,"sku":…}` → `{"existencia":…,"sku":…,"motivo":…,"autorizadoPor":…}` |

`iniciadoPor` dice quién inició el restablecimiento. Es `PropioUsuario` si el usuario pidió el código, y `Administrador` si el código se lo mandó un Administrador al forzarlo, aunque quien escriba la contraseña nueva sea el usuario (el código guarda quién lo pidió). Ningún registro guarda la contraseña, su hash ni el código: el campo `contrasena` solo dice qué pasó con ella.

Un cambio que se rechaza (400, 403 o 409) no deja registro, porque el registro se guarda junto con el cambio.

Las dos últimas filas son el **rastro del negocio** («las acciones importantes de tu dominio quedan en Auditoría», en el diseño de componentes): los cambios de estado de la orden y los ajustes, que corrigen la existencia a mano. `autorizadoPor` dice si el ajuste se pudo hacer por el rol de Administrador o por un permiso aprobado en Gestión de permisos. Las salidas y las entradas ya dejan su movimiento de existencia, y registrar proveedores o productos no cambia nada que haya que reconstruir.

### Decisiones de diseño

- **Dónde se escribe el registro, para que no pueda quedar un cambio sin él.** En el mismo guardado que el cambio. La tabla `auditoria.historial` está mapeada en el contexto de cada pieza auditada (Control de acceso, Gestión de permisos, Documentos y el módulo de negocio). Cada una agrega el registro con `HistorialAuditoria.Auditar(...)` y lo guarda con el mismo `SaveChanges` que el cambio, o dentro de la misma transacción. Si el cambio falla, el registro tampoco queda; si se guarda, el registro también. Solo la pieza de Auditoría crea la tabla, en sus migraciones; las demás la dejan fuera de las suyas.
- **Cómo se representan el valor anterior y el nuevo.** Como JSON con nombres de campo y solo lo que cambió, no la entidad entera: se ve qué cambió sin comparar todo y no se copian datos que no hacen falta. Nunca están vacíos: si la entidad no existía, el anterior dice `{"estado":"No existía"}`, como el `/dev/null` en el diff de un archivo nuevo en git.
- **Cómo el Core no depende del negocio (RD-03).** La pieza no conoce ninguna entidad: guarda el nombre de la entidad y su id como texto. No referencia a ninguna otra pieza; son las demás las que la referencian para escribir (si dependiera de Control de acceso habría un ciclo, porque Control de acceso escribe en ella). Las entidades que acepta el filtro y el desfase del día del negocio se los pasa el host al arrancar, igual que le pasa a Gestión de permisos el catálogo de permisos. Así audita el negocio sus órdenes y sus ajustes: [`Inventario.Negocio`](backend/src/Inventario.Negocio/AuditoriaNegocio.cs) referencia a la pieza (la dependencia va del negocio al Core) y el host agrega `OrdenDeCompra` y `Producto` a las entidades del filtro. El Core sigue sin saber que existen.
- **Inmutable (RF-AUD-06), en tres capas.** No hay ninguna operación de edición ni de borrado: ni en la pieza (su única interfaz, `IConsultaAuditoria`, solo consulta) ni en la API (`GET /api/auditoria` es su única ruta). Si algún código lo intentara, el contexto se niega a guardar un registro modificado o borrado ([`GuardaHistorial.cs`](backend/src/Inventario.Core.Auditoria/GuardaHistorial.cs)). Y en PostgreSQL un trigger rechaza `UPDATE`, `DELETE` y `TRUNCATE` sobre la tabla, vengan de donde vengan ([migración](backend/src/Inventario.Core.Auditoria/Migraciones/20261122172945_Inicial.cs)). Esa migración tampoco se puede deshacer: su `Down` se niega, porque deshacerla borraría el historial.
- **Fecha y hora (RD-11).** Salen del mismo reloj del sistema que usa el cambio, en UTC y con microsegundos, así que el `fechaHora` de un registro es exactamente el `resueltaEn`, `subidoEn` o `eliminadoEn` de la entidad. Los filtros `desde` y `hasta` cortan los días en hora de Santo Domingo, igual que los [reportes](#reportes).
- **Solo el Administrador (RF-AUD-07, RD-06).** La regla vive en la pieza. `Operaciones.cs` exige la sesión (`ConsultarAuditoria`) y la consulta rechaza con 403 a quien no sea Administrador, como hace el negocio con `AjustarExistencia`. Así la regla está en un solo lugar y su prueba corre sin levantar la API.

### Consulta (RF-AUD-07)

`GET /api/auditoria`, solo para el Administrador. Devuelve `total` (cuántos registros cumplen el filtro) y `registros`, del más reciente al más antiguo, como `git log` (muestra hasta 500). Los filtros son opcionales y se combinan:

| Filtro | Qué deja | Ejemplo |
|---|---|---|
| `usuario` | Lo que hizo un usuario: su id o su correo. | `?usuario=1` o `?usuario=admin@inventario.local` |
| `entidad` | Un tipo de entidad: `Usuario`, `SolicitudPermiso`, `Documento`, `OrdenDeCompra` o `Producto` (sin importar mayúsculas). | `?entidad=Documento` |
| `entidadId` | Una sola cosa, junto con `entidad`: su historia completa, como `git log -- archivo`. | `?entidad=Usuario&entidadId=3` |
| `desde`, `hasta` | Días `AAAA-MM-DD` del calendario del negocio (Santo Domingo, UTC−4), los dos completos. Se puede usar uno solo. | `?desde=2026-11-01&hasta=2026-11-30` |

Un filtro inválido responde 400 con un mensaje que dice qué corregir (RD-07): un usuario que no es número ni correo, una entidad que no existe, `entidadId` sin `entidad`, una fecha mal escrita o fuera de 1900–2100, o `desde` posterior a `hasta`. Un Estándar recibe 403 aunque arme la petición a mano (RD-06); sin sesión, 401.

**En la interfaz:** enlace «Auditoría» de la barra (`/auditoria`), solo para el Administrador. Tiene los cinco filtros y la tabla, con la fecha en hora de Santo Domingo. No tiene nada que editar.

### Cómo provocar cada evento y consultar el historial

**Preparación.** Con la aplicación levantada (`docker compose up -d`) y el Administrador de `.env`. La función `cuenta` crea a Eva, una usuaria Estándar: registra la cuenta, espera el correo de activación en Mailpit y abre el enlace. `codigo` espera el siguiente correo de una dirección y saca el código de recuperación. `historial` consulta el historial como Administrador con los filtros que le pases. En Git Bash, desde la carpeta del repositorio:

```bash
API=http://localhost:8080/api; J='Content-Type: application/json'; CORREO=http://localhost:8080/correo
token() { curl -s $API/acceso/sesion -H "$J" -d "{\"correo\":\"$1\",\"contrasena\":\"$2\"}" | sed -nE 's/.*"token":"([^"]+)".*/\1/p'; }
ultimo_correo() { curl -s "$CORREO/api/v1/search?query=to:$1" | grep -o '"ID":"[^"]*"' | head -1 | cut -d'"' -f4; }
esperar_correo() { for i in $(seq 60); do ID=$(ultimo_correo $1); [ -n "$ID" ] && [ "$ID" != "${2:-}" ] && break; sleep 1; done; curl -s $CORREO/view/$ID.txt; }
cuenta() { curl -s $API/acceso/registro -H "$J" -d "{\"nombre\":\"$1\",\"correo\":\"$2\",\"contrasena\":\"clave1234\"}"; echo; curl -s $API/acceso/activar -H "$J" -d "{\"token\":\"$(esperar_correo $2 | grep -o 'token=[A-Za-z0-9_-]*' | cut -d= -f2)\"}"; echo; }
codigo() { esperar_correo $1 $2 | grep -o 'codigo=[A-Za-z0-9_-]*' | head -1 | cut -d= -f2; }
historial() { curl -s "$API/auditoria?$1" -H "$A"; echo; }
primer_id() { grep -o '"id":[0-9]*' | head -1 | cut -d: -f2; }
cuenta Eva eva@ejemplo.com
TOKEN_ADMIN=$(token admin@inventario.local Admin12345); A="Authorization: Bearer $TOKEN_ADMIN"
TOKEN_EVA=$(token eva@ejemplo.com clave1234); E="Authorization: Bearer $TOKEN_EVA"
EVA=$(curl -s $API/yo -H "$E" | primer_id); HOY=$(TZ=AST4 date +%F); echo "Eva es el usuario $EVA; hoy es $HOY"
```

`cuenta` imprime «Cuenta creada…» y «Cuenta activada. Ya puedes iniciar sesión.», y la última línea, el id de Eva y la fecha de hoy en Santo Domingo. Sigue los pasos en orden: cada uno usa lo que dejó el anterior. Cada `historial` imprime un JSON con `total` y `registros`; el primero de `registros` es el más reciente.

**1. Aprobar una solicitud (RF-AUD-02).** Eva pide `ListarUsuarios` y el Administrador la aprueba:

```bash
SOL=$(curl -s $API/solicitudes -H "$E" -H "$J" -d '{"permiso":"ListarUsuarios"}' | primer_id)
curl -s -X POST $API/solicitudes/$SOL/aprobar -H "$A"; echo
historial "entidad=SolicitudPermiso&entidadId=$SOL"
```

Resultado: «Solicitud aprobada…» y, en el historial, `"total":1` con un registro `"usuarioCorreo":"admin@inventario.local","usuarioRol":"Administrador","accion":"AprobarSolicitud","entidad":"SolicitudPermiso"`, el `entidadId` de la solicitud, `"valorAnterior":{"estado":"Pendiente","permiso":"ListarUsuarios","solicitante":"eva@ejemplo.com"}` y `"valorNuevo":{"estado":"Aprobada","permiso":"ListarUsuarios"}`. Su `fechaHora` es la misma que el `resueltaEn` de la respuesta de aprobar.

**2. Rechazar una solicitud (RF-AUD-02):**

```bash
SOL2=$(curl -s $API/solicitudes -H "$E" -H "$J" -d '{"permiso":"ReactivarUsuario"}' | primer_id)
curl -s -X POST $API/solicitudes/$SOL2/rechazar -H "$A" -H "$J" -d '{"motivo":"Pideselo a tu supervisor"}'; echo
historial "entidad=SolicitudPermiso&entidadId=$SOL2"
```

Resultado: «Solicitud rechazada…» y un registro `"accion":"RechazarSolicitud"` del Administrador, con `"valorNuevo":{"estado":"Rechazada","permiso":"ReactivarUsuario","motivo":"Pideselo a tu supervisor"}`.

**3. Subir un documento (RF-AUD-03).** Lo sube Eva:

```bash
printf 'Conteo fisico del lunes\n' > conteo.txt
DOC=$(curl -s $API/documentos -H "$E" -F "archivo=@conteo.txt;type=text/plain" | primer_id)
historial "entidad=Documento&entidadId=$DOC"
```

Resultado: un registro `"usuarioCorreo":"eva@ejemplo.com","usuarioRol":"Estándar","accion":"SubirDocumento","entidad":"Documento"`, con `"valorAnterior":{"estado":"No existía"}` y `"valorNuevo":{"estado":"Vigente","nombre":"conteo.txt","tipo":"text/plain","tamanoBytes":24}`.

**4. Eliminar el documento (RF-AUD-03).** Lo elimina el Administrador:

```bash
curl -s -X DELETE $API/documentos/$DOC -H "$A"; echo
historial "entidad=Documento&entidadId=$DOC"
```

Resultado: «Documento «conteo.txt» eliminado…» y `"total":2`: primero `"accion":"EliminarDocumento"` del Administrador, de `{"estado":"Vigente","nombre":"conteo.txt"}` a `{"estado":"Eliminado","nombre":"conteo.txt"}`, y después la subida del paso 3. Es la historia completa del documento.

**5. Cambiar el rol (RF-AUD-04).** El Administrador sube a Eva a Administradora y la devuelve a Estándar:

```bash
curl -s -X PUT $API/usuarios/$EVA/rol -H "$A" -H "$J" -d '{"rol":"Administrador"}'; echo
curl -s -X PUT $API/usuarios/$EVA/rol -H "$A" -H "$J" -d '{"rol":"Estandar"}'; echo
historial "entidad=Usuario&entidadId=$EVA"
```

Resultado: «Rol cambiado a Administrador.», «Rol cambiado a Estándar.» y dos registros `"accion":"CambiarRol"`: el más reciente de `{"rol":"Administrador"}` a `{"rol":"Estándar"}`, y el anterior de `{"rol":"Estándar"}` a `{"rol":"Administrador"}`.

**6. Desactivar y reactivar (RF-AUD-04):**

```bash
curl -s -X POST $API/usuarios/$EVA/desactivar -H "$A"; echo
curl -s -X POST $API/usuarios/$EVA/reactivar -H "$A"; echo
historial "entidad=Usuario&entidadId=$EVA"
TOKEN_EVA=$(token eva@ejemplo.com clave1234); E="Authorization: Bearer $TOKEN_EVA"
```

Resultado: dos registros más, arriba de los del paso 5: `"accion":"ReactivarUsuario"` de `{"estado":"Desactivado"}` a `{"estado":"Activo"}`, y `"accion":"DesactivarUsuario"` de `{"estado":"Activo"}` a `{"estado":"Desactivado","sesionesCerradas":1}` (la sesión de Eva de la preparación). Por eso la última línea vuelve a iniciar su sesión.

**7. Restablecer la contraseña como la propia usuaria (RF-AUD-05).** Eva pide un código de recuperación (sin sesión, como quien olvidó su contraseña) y define una nueva:

```bash
ANTES=$(ultimo_correo eva@ejemplo.com)
curl -s $API/acceso/recuperacion -H "$J" -d '{"correo":"eva@ejemplo.com"}'; echo
COD=$(codigo eva@ejemplo.com $ANTES); echo "código: $COD"
curl -s $API/acceso/restablecer -H "$J" -d "{\"codigo\":\"$COD\",\"contrasenaNueva\":\"nueva12345\"}"; echo
historial "entidad=Usuario&entidadId=$EVA"
```

Resultado: «Contraseña cambiada…» y, arriba, un registro de Eva (`"usuarioCorreo":"eva@ejemplo.com","usuarioRol":"Estándar"`) con `"accion":"RestablecerContrasena"`, `"valorAnterior":{"contrasena":"la anterior (no se guarda)"}` y `"valorNuevo":{"contrasena":"una nueva (no se guarda)","iniciadoPor":"PropioUsuario","sesionesCerradas":1}`.

**8. Restablecer la contraseña como Administrador (RF-AUD-05).** El Administrador lo fuerza y Eva usa el código que le llega:

```bash
ANTES=$(ultimo_correo eva@ejemplo.com)
curl -s -X POST $API/usuarios/$EVA/forzar-restablecimiento -H "$A"; echo
COD2=$(codigo eva@ejemplo.com $ANTES); echo "código: $COD2"
curl -s $API/acceso/restablecer -H "$J" -d "{\"codigo\":\"$COD2\",\"contrasenaNueva\":\"otra12345\"}"; echo
historial "entidad=Usuario&entidadId=$EVA"
TOKEN_EVA=$(token eva@ejemplo.com otra12345); E="Authorization: Bearer $TOKEN_EVA"
```

Resultado: dos registros más. Primero, el de Eva al usar el código: `"accion":"RestablecerContrasena"` con `"iniciadoPor":"Administrador"`, porque el código lo pidió el Administrador. Debajo, el del Administrador: `"usuarioCorreo":"admin@inventario.local","usuarioRol":"Administrador","accion":"ForzarRestablecimiento"` con `"valorNuevo":{"contrasena":"anulada hasta que el usuario defina otra con el código que recibe por correo","iniciadoPor":"Administrador","sesionesCerradas":0}`.

**9. Ningún registro guarda una contraseña ni un código (RF-AUD-05):**

```bash
historial "" | grep -c -e clave1234 -e nueva12345 -e otra12345 -e "$COD" -e "$COD2"
docker compose exec -T db psql -U inventario -d inventario -c "select id, accion, valor_anterior, valor_nuevo from auditoria.historial where entidad = 'Usuario' order by id"
```

Resultado: `0`, y la tabla muestra los registros de Eva con `contrasena` como «la anterior (no se guarda)», «una nueva (no se guarda)» o «anulada…», nunca un valor real ni un hash.

**10. Consultar por usuario (RF-AUD-07),** por correo o por id:

```bash
historial "usuario=eva@ejemplo.com"
historial "usuario=$EVA"
```

Resultado: las dos dan lo mismo, solo lo que hizo Eva: `"total":3` (los dos `RestablecerContrasena` y el `SubirDocumento`). Lo que el Administrador le hizo a Eva no sale aquí: el filtro es por quién actuó.

**11. Consultar por entidad (RF-AUD-07):**

```bash
historial "entidad=documento"
historial "entidad=SolicitudPermiso"
```

Resultado: solo registros de `Documento` (la subida y la eliminación) y solo de `SolicitudPermiso` (la aprobación y el rechazo).

**12. Consultar por rango de fechas (RF-AUD-07).** `HOY` es la fecha de hoy en Santo Domingo, calculada en la preparación:

```bash
historial "desde=$HOY&hasta=$HOY" | grep -o '"total":[0-9]*'
historial "hasta=$HOY" | grep -o '"total":[0-9]*'
historial "desde=2026-01-01&hasta=2026-01-31" | grep -o '"total":[0-9]*'
```

Resultado: las dos primeras dan el mismo total (todo lo que hiciste hoy: `"total":11` si es la primera vez que sigues estos pasos: 2 de solicitudes, 2 del documento, 2 de rol, 2 de estado y 3 de contraseña), porque `hasta` incluye el día completo, también lo hecho después de las 20:00, que en UTC ya es el día siguiente. Enero da `"total":0`: otro rango, otro resultado sobre los mismos registros.

**13. Los filtros se combinan:**

```bash
historial "usuario=admin@inventario.local&entidad=Usuario&desde=$HOY&hasta=$HOY"
```

Resultado: solo lo que hizo hoy el Administrador sobre usuarios (los cambios de rol, la desactivación, la reactivación y el restablecimiento forzado).

**14. Un filtro inválido (RD-07):**

```bash
curl -s -w ' [%{http_code}]\n' "$API/auditoria?desde=2026-13-01" -H "$A"
curl -s -w ' [%{http_code}]\n' "$API/auditoria?entidad=Cliente" -H "$A"
curl -s -w ' [%{http_code}]\n' "$API/auditoria?usuario=abc" -H "$A"
curl -s -w ' [%{http_code}]\n' "$API/auditoria?desde=2026-11-30&hasta=2026-11-01" -H "$A"
```

Resultado: cuatro 400, cada uno con su mensaje: «La fecha desde «2026-13-01» no es válida. Usa el formato AAAA-MM-DD…», «La entidad «Cliente» no existe en el historial. Usa una de estas: Documento, OrdenDeCompra, Producto, SolicitudPermiso, Usuario.», «El filtro usuario «abc» no es válido…» y «La fecha desde (2026-11-30) es posterior a hasta (2026-11-01). Invierte las fechas.».

**15. Un Estándar no consulta el historial (RF-AUD-07, RD-06).** Eva arma la petición a mano:

```bash
curl -s -w ' [%{http_code}]\n' $API/auditoria -H "$E"
curl -s -w ' [%{http_code}]\n' "$API/auditoria?entidad=Cliente" -H "$E"
curl -s -w ' [%{http_code}]\n' $API/auditoria
```

Resultado: 403 «La operación ConsultarAuditoria es solo para: Administrador. Tu rol es Estándar.» dos veces (con un filtro inválido también, no un 400: a un Estándar no se le dice nada más), y 401 sin sesión. En la interfaz, Eva no ve el enlace «Auditoría» y `/auditoria` le dice que es solo para Administradores.

**16. El historial no se modifica ni se borra (RF-AUD-06):**

```bash
curl -s -w ' [%{http_code}]\n' -X DELETE $API/auditoria -H "$A"
curl -s -w ' [%{http_code}]\n' -X PUT $API/auditoria -H "$A" -H "$J" -d '{}'
docker compose exec -T db psql -U inventario -d inventario -c "delete from auditoria.historial"
docker compose exec -T db psql -U inventario -d inventario -c "update auditoria.historial set usuario_correo = 'otro@ejemplo.com'"
docker compose exec -T db psql -U inventario -d inventario -c "truncate auditoria.historial"
grep -rnE "Map(Get|Post|Put|Patch|Delete)" backend/src/Inventario.Api/Auditoria
```

Resultado: 405 «Esta ruta no acepta ese método HTTP.» dos veces; las tres órdenes de `psql` fallan con `ERROR:  El historial de auditoría no se modifica ni se borra (RF-AUD-06).`; y el único endpoint de la pieza es un `MapGet`. Ni siquiera desde la base se puede cambiar: solo se pueden agregar filas.

**17. El negocio deja rastro: cambios de estado de una orden.** El Administrador arma una orden y la envía; Eva la recibe e intenta cancelarla después:

```bash
PROV=$(curl -s $API/proveedores -H "$A" -H "$J" -d '{"nombre":"Molinos del Norte"}' | primer_id)
PROD=$(curl -s $API/productos -H "$A" -H "$J" -d '{"nombre":"Arroz selecto","sku":"AUD-1","unidadMedida":"saco","puntoReorden":5}' | primer_id)
ORD=$(curl -s $API/ordenes -H "$A" -H "$J" -d "{\"proveedorId\":$PROV}" | primer_id)
curl -s $API/ordenes/$ORD/lineas -H "$A" -H "$J" -d "{\"productoId\":$PROD,\"cantidad\":25,\"costoUnitario\":850}" | grep -o '"mensaje":"[^"]*"'
curl -s $API/ordenes/$ORD/estado -H "$A" -H "$J" -d '{"hacia":"Enviada"}' | grep -o '"mensaje":"[^"]*"'
curl -s $API/ordenes/$ORD/estado -H "$E" -H "$J" -d '{"hacia":"Recibida"}' | grep -o '"mensaje":"[^"]*"'
curl -s -w ' [%{http_code}]\n' $API/ordenes/$ORD/estado -H "$E" -H "$J" -d '{"hacia":"Cancelada"}'
historial "entidad=OrdenDeCompra&entidadId=$ORD"
```

Resultado: «La orden pasó de Borrador a Enviada.», «La orden pasó de Enviada a Recibida.» y un 409 «Una orden recibida no se puede cancelar…». En el historial, `"total":2`: primero el de Eva, `"usuarioCorreo":"eva@ejemplo.com","usuarioRol":"Estándar","accion":"CambiarEstadoOrden","entidad":"OrdenDeCompra"`, de `{"estado":"Enviada","proveedor":"Molinos del Norte"}` a `{"estado":"Recibida","proveedor":"Molinos del Norte","entradas":[{"sku":"AUD-1","cantidad":25}]}` (lo que entró al inventario), y debajo el del Administrador, de `{"estado":"Borrador","proveedor":"Molinos del Norte"}` a `{"estado":"Enviada","proveedor":"Molinos del Norte"}`. La cancelación rechazada no dejó registro. Agregar líneas no se audita: mientras la orden está en Borrador es un borrador.

**18. El negocio deja rastro: ajustes de existencia.** Eva no tiene el permiso de ajuste y se le rechaza; el Administrador ajusta; Eva pide el permiso, el Administrador lo aprueba y Eva ajusta con la misma sesión:

```bash
curl -s -w ' [%{http_code}]\n' $API/productos/$PROD/ajuste -H "$E" -H "$J" -d '{"existenciaContada":24,"motivo":"Saco roto"}'
curl -s $API/productos/$PROD/ajuste -H "$A" -H "$J" -d '{"existenciaContada":24,"motivo":"Saco roto"}' | grep -o '"mensaje":"[^"]*"'
SOL3=$(curl -s $API/solicitudes -H "$E" -H "$J" -d '{"permiso":"AjustarExistencia"}' | primer_id)
curl -s -X POST $API/solicitudes/$SOL3/aprobar -H "$A" | grep -o '"mensaje":"[^"]*"'
curl -s $API/productos/$PROD/ajuste -H "$E" -H "$J" -d '{"existenciaContada":23,"motivo":"Otro saco roto"}' | grep -o '"mensaje":"[^"]*"'
historial "entidad=Producto&entidadId=$PROD"
```

Resultado: un 403 para Eva («Ajustar la existencia es solo para: Administrador…»), que no deja registro; «Existencia ajustada. Existencia de Arroz selecto: 24.» para el Administrador; «Solicitud aprobada…»; y «Existencia ajustada. Existencia de Arroz selecto: 23.» para Eva. En el historial, `"total":2`: arriba el de Eva, `"usuarioCorreo":"eva@ejemplo.com","usuarioRol":"Estándar","accion":"AjustarExistencia","entidad":"Producto"`, de `{"existencia":24,"sku":"AUD-1"}` a `{"existencia":23,"sku":"AUD-1","motivo":"Otro saco roto","autorizadoPor":"Permiso AjustarExistencia aprobado"}`; debajo el del Administrador, de `{"existencia":25,"sku":"AUD-1"}` a `{"existencia":24,"sku":"AUD-1","motivo":"Saco roto","autorizadoPor":"Rol Administrador"}`. `autorizadoPor` dice por qué se pudo hacer el ajuste: el rol, o el permiso que aprobó Gestión de permisos. Las salidas del día a día no se auditan: su rastro es el [historial de movimientos](#funcionalidad-5-salidas-e-historial-de-movimientos).

**19. El historial sobrevive a `docker compose down` (RD-09):**

```bash
historial "" | grep -o '"total":[0-9]*'
docker compose down
docker compose up -d
until [ "$(curl -s -o /dev/null -w '%{http_code}' $API/salud)" = 200 ]; do sleep 2; done
historial "" | grep -o '"total":[0-9]*'
```

Resultado: el mismo total antes y después. `docker compose down` sin `-v` borra los contenedores pero no el volumen `datos-postgres`, donde está el esquema `auditoria`. La credencial del Administrador también sigue sirviendo, porque las sesiones están en la base.

## Cómo provocar cada criterio de aceptación

Control de acceso y Gestión de permisos se pueden probar desde la interfaz (http://localhost:8080) o armando la petición a mano con `curl`; el módulo de negocio, con `curl`. Los `curl` de abajo son para **Git Bash**. En los textos que mandes con `curl` (por ejemplo un motivo de rechazo), no uses tildes: en Windows, `curl.exe` manda los argumentos en otra codificación y la API responde «La petición no tiene el formato esperado». Desde la interfaz las tildes funcionan bien.

Control de acceso (Práctica 1) está en las secciones 1 a 5, el módulo de negocio (Práctica 3) en la [sección 8](#8-módulo-de-negocio-inventario-rf-neg-02-a-06-y-09), Gestión de permisos en la [sección 9](#9-gestión-de-permisos-rf-gp-01-a-07) y el Manejador de documentos (Práctica 4) en la [sección 10](#10-manejador-de-documentos-rf-doc-01-a-05). Notificaciones, la cola y los reportes (Práctica 5) tienen sus propias secciones: [Notificaciones](#notificaciones) y [Reportes](#reportes). Para los `curl`, usa los datos del Administrador de `.env` (con los de ejemplo, `admin@inventario.local` y `Admin12345`). Las suites y los defectos no necesitan la aplicación levantada: están en [Pruebas](#pruebas) y [Defectos](#defectos).

**Preparación.** Para leer la base de datos:

```bash
docker compose exec db psql -U inventario -d inventario
```

(Si cambiaste `POSTGRES_USER` o `POSTGRES_DB`, usa tus valores.) Dentro de `psql`, `\q` sale.

Para guardar la credencial de sesión de un usuario en la variable `TOKEN` (cambia correo y contraseña):

```bash
TOKEN=$(curl -s http://localhost:8080/api/acceso/sesion -H 'Content-Type: application/json' -d '{"correo":"tu@correo.com","contrasena":"TuClave123"}' | sed -nE 's/.*"token":"([^"]+)".*/\1/p'); echo $TOKEN
```

### 1. Registro y activación (RF-CA-01, 02, 04, 14, 15, 16 y 17)

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Registro | En `/registro` crea una cuenta con tu correo y una contraseña válida (por ejemplo `clave1234`). | «Cuenta creada. Te enviamos un correo con el enlace para activarla.» |
| Login antes de activar | En `/iniciar-sesion` entra con esa cuenta. | «La cuenta no está activa. Ábrela con el enlace que te enviamos por correo.» (403) |
| El correo sale por la cola | Espera unos segundos (el enviador revisa la cola cada 5) y abre http://localhost:8080/correo/ (o tu bandeja, si configuraste Gmail). | Llega «Activa tu cuenta de Inventario» con el enlace. |
| Abrir el enlace | Ábrelo. | «Cuenta activada. Ya puedes iniciar sesión.» |
| Abrirlo por segunda vez | Vuelve a abrir el mismo enlace. | «Este enlace de activación ya se usó…» (400). La cuenta no cambia. |
| Correo duplicado | Regístrate otra vez con el mismo correo. | «Ya existe una cuenta con ese correo.» (409) |
| Contraseña de 5 caracteres | Regístrate con la contraseña `ab123`. | «La contraseña debe tener al menos 8 caracteres.» (400) |
| Correo mal formado | Regístrate con el correo `ana@@ejemplo`. | «El correo no tiene un formato válido.» (400) |
| Datos vacíos o JSON roto | `curl -i http://localhost:8080/api/acceso/registro -H 'Content-Type: application/json' -d '{"nombre":'` | 400 con un mensaje en español, sin trazas. |
| Reenvío del enlace | En `/reenviar-activacion` pide el enlace con un correo inexistente y con uno pendiente de activar. | La misma respuesta en los dos casos. El enlace anterior deja de servir: «Este enlace ya no sirve porque se pidió uno nuevo…». |
| Enlace vencido | Pide un enlace nuevo, corre en `psql` `update control_acceso.tokens_activacion set vence_en = now() - interval '1 minute' where not usado;` y abre el enlace. | «Este enlace de activación venció. Pide uno nuevo.» (400) |
| Rol único | En `psql`: `select correo, rol_id from control_acceso.usuarios;` | Cada usuario tiene un `rol_id` (1 = Administrador, 2 = Estándar); la columna no admite nulos. Todo usuario nuevo nace Estándar. |

### 2. Almacenamiento de las contraseñas (RF-CA-02, RD-05)

Registra y activa dos usuarios con la **misma** contraseña y, en `psql`:

```sql
select correo, hash_contrasena from control_acceso.usuarios;
```

La contraseña no aparece en ninguna columna, y los dos hashes son distintos. Es PBKDF2 con sal aleatoria (`PasswordHasher` de ASP.NET Core Identity), así que no se puede revertir.

### 3. Sesión (RF-CA-03, 07, 18 y 19)

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Rechazos idénticos | Inicia sesión con tu correo y una contraseña incorrecta, y luego con un correo que no existe. | Los dos dan «Correo o contraseña incorrectos.» (401), sin decir cuál dato falló. |
| Sesión correcta | Entra con los datos correctos. | Lleva a `/cuenta` con tu nombre, correo y rol (`GET /api/yo`). |
| Consulta sin sesión | `curl -i http://localhost:8080/api/yo` | 401: «Necesitas iniciar sesión para usar esta operación.» |
| Cerrar sesión | Guarda tu `TOKEN` y ciérrala: `curl -i -X DELETE http://localhost:8080/api/acceso/sesion -H "Authorization: Bearer $TOKEN"` | «Sesión cerrada.» |
| Credencial cerrada | `curl -i http://localhost:8080/api/yo -H "Authorization: Bearer $TOKEN"` | 401: «La sesión no es válida o ya terminó…» |
| Bloqueo | Falla la contraseña cinco veces seguidas y luego usa la correcta. | El sexto intento da «La cuenta está bloqueada por 5 intentos fallidos seguidos. Intenta de nuevo en 15 minutos.» (423), aunque la contraseña sea correcta. |
| Fin del bloqueo y contador | Espera 15 minutos o, en `psql`, `update control_acceso.usuarios set bloqueado_hasta = now() where correo = 'tu@correo.com';`. Entra con la contraseña correcta. | Entra, y `select intentos_fallidos from control_acceso.usuarios where correo = 'tu@correo.com';` da 0. |

### 4. Roles y administración (RF-CA-04, 05, 06, 08, 20 y 21, RD-06)

**Exigencia de rol en un solo punto (RF-CA-05):** [`backend/src/Inventario.Api/Acceso/Operaciones.cs`](backend/src/Inventario.Api/Acceso/Operaciones.cs). Cada operación del sistema está ahí, en una línea, con los roles que la pueden ejecutar. Cada endpoint la declara con `.Requiere(Operaciones.X)`; si un endpoint no la declara, la API no arranca. El servidor verifica sesión y rol en cada petición, antes de leer el cuerpo.

| Operación | Quién |
|---|---|
| ConsultarSalud, Registrarse, ActivarCuenta, ReenviarActivacion, IniciarSesion, SolicitarRecuperacion, RestablecerContrasena | Pública |
| ConsultarMiCuenta, CerrarSesion, CambiarMiContrasena, ConsultarPermisosSolicitables, CrearSolicitudPermiso, ConsultarMisSolicitudes, ConsultarSolicitud | Administrador o Estándar |
| CambiarRol, DesactivarUsuario, ForzarRestablecimiento, ConsultarSolicitudesPendientes, AprobarSolicitud, RechazarSolicitud | Administrador |
| ListarUsuarios, ReactivarUsuario | Administrador, o quien recibió ese permiso con una solicitud aprobada ([sección 9](#9-gestión-de-permisos-rf-gp-01-a-07)) |
| Documentos: SubirDocumento, ConsultarDocumentos, DescargarDocumento, EliminarDocumento | Administrador o Estándar; luego la pieza deja ver, descargar y eliminar cada documento solo a su dueño o a un Administrador ([sección 10](#10-manejador-de-documentos-rf-doc-01-a-05)) |
| Negocio: ConsultarProveedores, ConsultarProductos, ConsultarStockBajo, ConsultarMovimientos, RegistrarSalida, ConsultarOrdenesCompra, CrearOrdenCompra, AgregarLineaOrden, CotizarOrden | Administrador o Estándar |
| Negocio: RegistrarProveedor, RegistrarProducto | Administrador |
| Negocio: CambiarEstadoOrden | Administrador o Estándar; luego la máquina de estados dice qué rol hace cada transición ([`TransicionesOrdenCompra.cs`](backend/src/Inventario.Negocio/Ordenes/TransicionesOrdenCompra.cs)) |
| Negocio: AjustarExistencia | Administrador o Estándar; luego el negocio exige ser Administrador o tener el permiso aprobado en Gestión de permisos ([`ServicioExistencias.cs`](backend/src/Inventario.Negocio/Existencias/ServicioExistencias.cs)) |
| Auditoría: ConsultarAuditoria | Administrador o Estándar; luego la pieza de Auditoría rechaza con 403 a quien no sea Administrador ([`ConsultaAuditoria.cs`](backend/src/Inventario.Core.Auditoria/ConsultaAuditoria.cs), sección [Auditoría](#auditoría)) |

Las tres últimas filas no repiten la regla en dos lugares: `Operaciones.cs` exige la sesión, y la regla fina vive una sola vez: en la tabla de transiciones, en el servicio que consulta a Gestión de permisos o en la consulta del historial.

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Estándar invoca una operación de Administrador a mano | Con el `TOKEN` de un usuario Estándar: `curl -i http://localhost:8080/api/usuarios -H "Authorization: Bearer $TOKEN"` | 403: «La operación ListarUsuarios es solo para: Administrador. Tu rol es Estándar.» |
| Estándar intenta cambiar su propio rol | Con su `TOKEN` y su id (sale en `GET /api/yo`): `curl -i -X PUT http://localhost:8080/api/usuarios/<id>/rol -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -d '{"rol":"Administrador"}'` | 403. El rol no cambia. |
| Listar usuarios | Entra con el Administrador de `.env` y abre `/usuarios`. | Nombre, correo, rol y estado (Activo, Pendiente de activación o Desactivado). La respuesta de `GET /api/usuarios` no trae hashes ni tokens. |
| Cambiar un rol | En `/usuarios`, cambia el rol de otro usuario con el selector. | «Rol cambiado a …». Con `curl`, el cuerpo es `{"rol":"Administrador"}` o `{"rol":"Estandar"}` (se acepta con o sin tilde). |
| Desactivar a un usuario con sesión abierta | Entra con ese usuario en otro navegador (o guarda su `TOKEN`). Como Administrador, pulsa «Desactivar». Luego usa su sesión: `curl -i http://localhost:8080/api/yo -H "Authorization: Bearer $TOKEN"` | Su sesión da 401, y si intenta entrar: «La cuenta está desactivada. Habla con un administrador.» (403). «Reactivar» le devuelve el acceso. |
| Desactivarse a sí mismo | En `/usuarios`, pulsa «Desactivar» en tu propia fila. | «Un Administrador no puede desactivarse a sí mismo.» (409) |
| Último Administrador | Intenta pasarte a Estándar cuando eres el único Administrador activo. | «No se puede quitar el rol al último Administrador activo.» (409) |

### 5. Contraseñas: recuperación, cambio y restablecimiento (RF-CA-09 a 13 y 22)

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Respuesta idéntica | En `/recuperar` pide el código con un correo inexistente y con uno registrado. | Los dos: «Si el correo corresponde a una cuenta activa, te enviamos un código…». |
| Código por la cola | Espera unos segundos y abre en http://localhost:8080/correo/ el correo «Código para restablecer tu contraseña…». | Trae el código y el enlace `/restablecer?codigo=...`, que vence en 30 minutos. |
| Usar el código | Abre el enlace y define una contraseña nueva. | «Contraseña cambiada…». |
| Usarlo otra vez | Vuelve a enviar el mismo código. | «Este código de recuperación ya se usó…» (400). La contraseña no cambia. |
| Contraseña vieja y nueva | Inicia sesión con la vieja y luego con la nueva. | La vieja da 401; la nueva entra. |
| Credencial emitida antes | Guarda un `TOKEN` antes de restablecer y úsalo después: `curl -i http://localhost:8080/api/yo -H "Authorization: Bearer $TOKEN"` | 401. |
| Código vencido | Pide otro código, corre en `psql` `update control_acceso.codigos_recuperacion set vence_en = now() - interval '1 minute' where not usado;` y úsalo. | «El código de recuperación venció. Pide uno nuevo.» (400). La contraseña no cambia. |
| Restablecimiento forzado | Como Administrador, en `/usuarios` pulsa «Forzar restablecimiento» en otro usuario. | Su contraseña anterior y sus sesiones dejan de servir en ese momento. En unos segundos le llega «Un administrador restableció tu contraseña…» con el código. |
| Cambio con la actual incorrecta | En `/cuenta`, cambia la contraseña escribiendo mal la actual. | «La contraseña actual no es correcta. La contraseña no cambió.» (400) |
| Cambio correcto | Cambia la contraseña con la actual correcta. | Todas las sesiones se cierran (también la actual) y hay que entrar con la nueva. La nueva también debe cumplir la política. |

### 6. Correo por cola (RF-NOT-08, 09, 10, 12 y 13)

El enviador es un proceso aparte (el servicio `enviador`) que revisa la cola cada 5 segundos. La API nunca habla con el servidor SMTP: solo deja el correo en la cola.

1. Apaga el servidor de correo de pruebas: `docker compose stop mailpit`.
2. Registra un usuario nuevo en `/registro`. La operación termina bien.
3. En `psql`: `select id, destinatario, estado, intentos, ultimo_error from cola_correos.correos_en_cola order by id;`. El correo está **Pendiente**; con cada pasada del enviador `intentos` sube y `ultimo_error` dice por qué no salió (por ejemplo, `SocketException: Name or service not known`). `docker compose logs enviador` muestra «Con error (se reintentan): 1».
4. Antes de que pase un minuto, enciende el servidor: `docker compose start mailpit`. En unos segundos el enviador lo entrega («Enviados: 1» en `docker compose logs enviador`) y en la tabla queda **Enviado**. En http://localhost:8080/correo/ aparece una sola vez: las pasadas siguientes no lo vuelven a mandar. Si Mailpit sigue apagado, al quinto intento el correo queda **Fallido** y ya no sale (RF-NOT-10, ver [cómo provocar un fallo](#cómo-provocar-un-fallo-de-envío)).

Para ver que la cola guarda el correo aunque no haya enviador: `docker compose stop enviador`, registra a alguien (queda Pendiente con `intentos = 0`) y `docker compose start enviador`. Si usas Gmail en vez de Mailpit, esta es la forma de probarlo.

Las credenciales SMTP solo están en `.env` (fuera del repositorio) y se leen como variables de entorno.

### 7. Reinicio y persistencia (RD-09 y RF-DOC-05)

Los datos viven en dos volúmenes con nombre, fuera de la imagen y de los contenedores: `datos-postgres` (la base) y `documentos` (los archivos subidos).

1. Sube un documento en `/documentos` (o como en la [sección 10](#10-manejador-de-documentos-rf-doc-01-a-05)).
2. `docker compose down` (sin `-v`): borra los contenedores.
3. `docker compose up -d`: los vuelve a crear.
4. Inicia sesión con el mismo usuario: entra sin problema. En `/documentos` el documento sigue en el listado, y «Descargar» trae el mismo contenido. Con `curl`, repite el listado y la descarga de la sección 10.

`docker volume ls` muestra los dos volúmenes (`<carpeta>_datos-postgres` y `<carpeta>_documentos`). Para ver los archivos guardados: `docker compose exec -T api sh -c 'ls -l $DOCUMENTOS_CARPETA'`. Cada archivo tiene un nombre que genera la aplicación; el nombre original está en la tabla `documentos.documentos`.

`docker compose restart` también lo conserva todo. El historial de auditoría también vive en `datos-postgres` (esquema `auditoria`): el [paso 19 de Auditoría](#cómo-provocar-cada-evento-y-consultar-el-historial) lo comprueba con `docker compose down` y `up`.

### 8. Módulo de negocio: inventario (RF-NEG-02 a 06 y 09)

El negocio lleva el inventario de una tienda pequeña: a quién se le compra, qué productos hay y cuántos, las órdenes de compra y cada movimiento de la existencia. Son ocho funcionalidades separables: cada una tiene su servicio, sus endpoints y sus pruebas, y se puede probar sin las demás.

| # | Funcionalidad | Endpoints | Pruebas |
|---|---|---|---|
| 1 | Proveedores: registrar y listar | `POST/GET /api/proveedores` | `CatalogoPruebas` |
| 2 | Productos: registrar y listar con su existencia | `POST/GET /api/productos` | `CatalogoPruebas` |
| 3 | Armar una orden de compra: crearla, agregarle líneas, consultarla | `POST/GET /api/ordenes`, `GET /api/ordenes/{id}`, `POST /api/ordenes/{id}/lineas` | `OrdenesPruebas` |
| 4 | Ciclo de la orden (máquina de estados): enviar, recibir, cancelar | `POST /api/ordenes/{id}/estado` | `TransicionesOrdenCompraPruebas`, `OrdenesPruebas` |
| 5 | Salidas de mercancía e historial de movimientos | `POST /api/productos/{id}/salidas`, `GET /api/productos/{id}/movimientos` | `ExistenciasPruebas` |
| 6 | Ajuste por conteo físico, con permiso de Gestión de permisos | `POST /api/productos/{id}/ajuste` | `ExistenciasPruebas`, `AjusteConPermisoPruebas` (integración) |
| 7 | Alerta de stock bajo | `GET /api/productos/stock-bajo` | `CatalogoPruebas` |
| 8 | Cotizar una orden en otra moneda, con la [API externa](#api-externa) | `GET /api/ordenes/{id}/cotizacion?moneda=USD` | `CotizacionesPruebas`, `TasasExchangeRateApiPruebas` |

**Protegidas por Control de acceso (RF-NEG-06).** Todos los endpoints del negocio declaran su operación en [`Operaciones.cs`](backend/src/Inventario.Api/Acceso/Operaciones.cs) (tabla de la [sección 4](#4-roles-y-administración-rf-ca-04-05-06-08-20-y-21-rd-06)): sin sesión válida dan 401 y con un rol que no alcanza, 403. Los servicios del negocio vuelven a exigir la sesión, así que tampoco se ejecutan sin ella si alguien los llama sin pasar por la API.

**Máquina de estados (RF-NEG-03, 04, 05, RD-04).** Los estados están en [`EstadoOrdenCompra.cs`](backend/src/Inventario.Negocio/Ordenes/EstadoOrdenCompra.cs). Las transiciones permitidas, las prohibidas explícitas y los terminales se resuelven en un único punto, [`TransicionesOrdenCompra.cs`](backend/src/Inventario.Negocio/Ordenes/TransicionesOrdenCompra.cs). Las tablas, el diagrama y la prueba de cada fila están en [`docs/maquina-de-estados.md`](docs/maquina-de-estados.md). La máquina no comparte código con la de Gestión de permisos (RF-NEG-09).

**Datos (RD-09).** Todo vive en el esquema `inventario` de PostgreSQL: `proveedores`, `productos`, `ordenes_de_compra`, `lineas_orden_compra` y `movimientos_existencia`. La existencia de un producto solo cambia con un movimiento, y cada movimiento guarda cuánto, por qué, quién y cuándo.

**Preparación.** Aquí se prueba con `curl`, para ver cada código y cada mensaje; lo mismo se hace en las pantallas `/proveedores`, `/productos` y `/ordenes` (ver [Pantallas](#pantallas)). Hacen falta la sesión del Administrador de `.env` y la de un usuario Estándar: la preparación registra a Nora, espera su correo de activación en Mailpit y la activa (la función `cuenta`, como en las demás secciones). Funciona con la base vacía. En Git Bash:

```bash
API=http://localhost:8080/api; J='Content-Type: application/json'
token() { curl -s $API/acceso/sesion -H "$J" -d "{\"correo\":\"$1\",\"contrasena\":\"$2\"}" | sed -nE 's/.*"token":"([^"]+)".*/\1/p'; }
cuenta() {
  curl -s $API/acceso/registro -H "$J" -d "{\"nombre\":\"$1\",\"correo\":\"$2\",\"contrasena\":\"clave1234\"}"; echo
  for i in $(seq 60); do ID=$(curl -s "http://localhost:8080/correo/api/v1/search?query=to:$2" | grep -o '"ID":"[^"]*"' | head -1 | cut -d'"' -f4); [ -n "$ID" ] && break; sleep 1; done
  curl -s $API/acceso/activar -H "$J" -d "{\"token\":\"$(curl -s http://localhost:8080/correo/view/$ID.txt | grep -o 'token=[A-Za-z0-9_-]*' | cut -d= -f2)\"}"; echo
}
cuenta Nora nora@ejemplo.com
TOKEN_ADMIN=$(token admin@inventario.local Admin12345)
TOKEN_EST=$(token nora@ejemplo.com clave1234)
A="Authorization: Bearer $TOKEN_ADMIN"; E="Authorization: Bearer $TOKEN_EST"
primer_id() { tee /dev/stderr | grep -o '"id":[0-9]*' | head -1 | cut -d: -f2; }
estado() { curl -s -w '  [HTTP %{http_code}]\n' $API/ordenes/$1/estado -H "Authorization: Bearer $2" -H "$J" -d "{\"hacia\":\"$3\"}"; }
echo "$TOKEN_ADMIN / $TOKEN_EST"
```

`primer_id` muestra la respuesta y guarda el primer `id` que trae; `estado <orden> <token> <estado>` pide un cambio de estado y muestra el código HTTP. Sigue las tablas en orden: cada fila usa lo que dejó la anterior. Para mirar la base: `docker compose exec db psql -U inventario -d inventario`.

#### Funcionalidad 1: proveedores

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Registrar (Administrador) | `PROV=$(curl -s $API/proveedores -H "$A" -H "$J" -d '{"nombre":"Molinos del Norte","telefono":"809-555-0101","correo":"ventas@molinos.com"}' \| primer_id); echo; echo $PROV` | «Proveedor Molinos del Norte registrado.», con su `id` (queda en `PROV`). |
| Un Estándar no registra | `curl -i $API/proveedores -H "$E" -H "$J" -d '{"nombre":"Otro"}'` | 403: «La operación RegistrarProveedor es solo para: Administrador. Tu rol es Estándar.» |
| Sin sesión | `curl -i $API/proveedores` | 401: «Necesitas iniciar sesión para usar esta operación.» |
| Datos inválidos (RD-07) | `curl -i $API/proveedores -H "$A" -H "$J" -d '{"nombre":"","correo":"ventas@@molinos"}'` | 400: «Falta el nombre. El correo no tiene un formato válido.» No se guarda nada. |
| Listar (cualquier rol) | `curl -s $API/proveedores -H "$E"` | La lista, con Molinos del Norte. |

#### Funcionalidad 2: productos

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Registrar (Administrador) | `ARROZ=$(curl -s $API/productos -H "$A" -H "$J" -d '{"nombre":"Arroz selecto","sku":"arr-1","unidadMedida":"saco","puntoReorden":5}' \| primer_id); echo; echo $ARROZ` | «Producto Arroz selecto registrado con existencia 0.», con `"sku":"ARR-1"` y `"existencia":0`. |
| Otro producto | `ACEITE=$(curl -s $API/productos -H "$A" -H "$J" -d '{"nombre":"Aceite de soya","sku":"ACE-1","unidadMedida":"botella","puntoReorden":12}' \| primer_id); echo; echo $ACEITE` | «Producto Aceite de soya registrado con existencia 0.» |
| SKU repetido | `curl -i $API/productos -H "$A" -H "$J" -d '{"nombre":"Arroz integral","sku":"ARR-1","unidadMedida":"saco","puntoReorden":5}'` | 409: «Ya existe un producto con el SKU ARR-1.» |
| Datos inválidos (RD-07) | `curl -i $API/productos -H "$A" -H "$J" -d '{"nombre":"Azucar","sku":"AZU 1","unidadMedida":"","puntoReorden":-1}'` | 400: «El SKU no puede tener espacios. Falta la unidad de medida. El punto de reorden no puede ser menor que cero.» |
| Un Estándar no registra | `curl -i $API/productos -H "$E" -H "$J" -d '{"nombre":"Sal","sku":"SAL-1","unidadMedida":"paquete","puntoReorden":3}'` | 403: «La operación RegistrarProducto es solo para: Administrador. Tu rol es Estándar.» |
| Listar (cualquier rol) | `curl -s $API/productos -H "$E"` | Los dos productos, con existencia 0. |

#### Funcionalidad 3: armar una orden de compra

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Crear (cualquier rol) | `ORDEN=$(curl -s $API/ordenes -H "$E" -H "$J" -d "{\"proveedorId\":$PROV}" \| primer_id); echo; echo $ORDEN` | 201: «Orden de compra … creada en Borrador. Agrégale productos.», con `"estado":"Borrador"` y `"lineas":[]`. |
| Agregar líneas | `curl -s $API/ordenes/$ORDEN/lineas -H "$E" -H "$J" -d "{\"productoId\":$ARROZ,\"cantidad\":10,\"costoUnitario\":850}"` y luego `curl -s $API/ordenes/$ORDEN/lineas -H "$E" -H "$J" -d "{\"productoId\":$ACEITE,\"cantidad\":24,\"costoUnitario\":210.50}"` | «Se agregó Arroz selecto a la orden.» y «Se agregó Aceite de soya a la orden.». La segunda respuesta trae las dos líneas, con subtotales 8500 y 5052, y `"total":13552`. |
| El mismo producto otra vez | Repite la línea del arroz. | 409: «Arroz selecto ya está en la orden. Cada producto va en una sola línea.» |
| Datos inválidos (RD-07) | `curl -i $API/ordenes/$ORDEN/lineas -H "$E" -H "$J" -d "{\"productoId\":$ARROZ,\"cantidad\":0,\"costoUnitario\":-1}"` | 400: «La cantidad tiene que ser mayor que cero. El costo unitario no puede ser menor que cero.» |
| Proveedor que no existe | `curl -i $API/ordenes -H "$E" -H "$J" -d '{"proveedorId":9999}'` | 400: «No existe un proveedor con id 9999.» |
| Consultar y filtrar | `curl -s $API/ordenes/$ORDEN -H "$E"`, `curl -s "$API/ordenes?estado=Borrador" -H "$E"` y `curl -i "$API/ordenes?estado=Volar" -H "$E"` | La orden con sus líneas; las órdenes en Borrador; 400: «El estado «Volar» no existe. Los estados son: Borrador, Enviada, Recibida, Cancelada.» |

#### Funcionalidad 4: el ciclo de la orden (máquina de estados)

Cada fila dice qué fila de las tablas de [`docs/maquina-de-estados.md`](docs/maquina-de-estados.md) provoca. Todas usan `POST /api/ordenes/{id}/estado` con `{"hacia":"<estado>"}`, a través de la función `estado`.

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Permitida 1, quién: un Estándar no envía | `estado $ORDEN $TOKEN_EST Enviada` | 403: «Pasar una orden de Borrador a Enviada es solo para: Administrador. Tu rol es Estándar. La orden sigue Borrador.» |
| Permitida 1, condición: sin líneas no se envía | `VACIA=$(curl -s $API/ordenes -H "$A" -H "$J" -d "{\"proveedorId\":$PROV}" \| primer_id); echo; estado $VACIA $TOKEN_ADMIN Enviada` | 409: «No se puede enviar una orden sin líneas: agrégale al menos un producto. La orden sigue Borrador.» |
| Prohibida 3: recibir sin enviar | `estado $ORDEN $TOKEN_EST Recibida` | 409: «No se recibe una orden que no se envió: primero hay que enviársela al proveedor. La orden sigue Borrador.» La existencia no cambia. |
| Prohibida 4: al mismo estado | `estado $ORDEN $TOKEN_ADMIN Borrador` | 409: «La orden ya está Borrador. La orden sigue Borrador.» |
| Permitida 1: el Administrador envía | `estado $ORDEN $TOKEN_ADMIN Enviada` | 200: «La orden pasó de Borrador a Enviada.» |
| Una enviada no admite líneas | `curl -i $API/ordenes/$ORDEN/lineas -H "$A" -H "$J" -d "{\"productoId\":$ARROZ,\"cantidad\":1,\"costoUnitario\":850}"` | 409: «Solo se agregan líneas a una orden en Borrador. Esta orden está Enviada.» |
| Prohibida 1: volver a Borrador | `estado $ORDEN $TOKEN_ADMIN Borrador` | 409: «Una orden enviada no vuelve a Borrador: el proveedor ya la tiene. Si hay que cambiarla, cancélala y haz otra. La orden sigue Enviada.» |
| Permitida 4, quién: un Estándar no cancela una enviada | `estado $ORDEN $TOKEN_EST Cancelada` | 403: «Pasar una orden de Enviada a Cancelada es solo para: Administrador. Tu rol es Estándar. La orden sigue Enviada.» |
| Permitida 3: recibir (cualquier rol) | `estado $ORDEN $TOKEN_EST Recibida`. Luego `curl -s $API/productos -H "$E"` y `curl -s $API/productos/$ARROZ/movimientos -H "$E"` | 200: «La orden pasó de Enviada a Recibida.» El arroz tiene existencia 10 y el aceite 24. El arroz tiene un movimiento `Entrada` de 10, «Recepción de la orden de compra …», con el `ordenDeCompraId` y el nombre del Estándar. |
| Prohibida 2: cancelar una recibida | `estado $ORDEN $TOKEN_ADMIN Cancelada` | 409: «Una orden recibida no se puede cancelar: la mercancía ya entró al inventario. Corrígelo con un ajuste de existencia. La orden sigue Recibida.» La existencia sigue en 10 y 24. |
| Prohibida 5: Recibida es terminal | `estado $ORDEN $TOKEN_ADMIN Enviada` | 409: «La orden está Recibida, un estado terminal: ya no cambia de estado. La orden sigue Recibida.» |
| Permitida 2: cancelar un borrador (cualquier rol) | `estado $VACIA $TOKEN_EST Cancelada` | 200: «La orden pasó de Borrador a Cancelada.» |
| Prohibida 6: Cancelada es terminal | `estado $VACIA $TOKEN_ADMIN Borrador` | 409: «La orden está Cancelada, un estado terminal: ya no cambia de estado. La orden sigue Cancelada.» |
| Permitida 4: el Administrador cancela una enviada | `OTRA=$(curl -s $API/ordenes -H "$A" -H "$J" -d "{\"proveedorId\":$PROV}" \| primer_id); echo; curl -s $API/ordenes/$OTRA/lineas -H "$A" -H "$J" -d "{\"productoId\":$ARROZ,\"cantidad\":5,\"costoUnitario\":850}"; echo; estado $OTRA $TOKEN_ADMIN Enviada; estado $OTRA $TOKEN_ADMIN Cancelada` | «La orden pasó de Borrador a Enviada.» y «La orden pasó de Enviada a Cancelada.» La existencia del arroz no cambia. |
| Estado que no existe (RD-07) | `estado $ORDEN $TOKEN_ADMIN Volar` | 400: «Indica a qué estado pasa la orden (hacia): Borrador, Enviada, Recibida, Cancelada.» |
| En la base | En `psql`: `select id, estado, version, actualizada_en from inventario.ordenes_de_compra order by id;` | Cada orden con su estado. Ningún rechazo cambió `version` ni `actualizada_en`. |

#### Funcionalidad 5: salidas e historial de movimientos

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Registrar una salida (cualquier rol) | `curl -s $API/productos/$ARROZ/salidas -H "$E" -H "$J" -d '{"cantidad":4,"motivo":"Venta de mostrador"}'` | 201: «Salida registrada. Existencia de Arroz selecto: 6.», con un movimiento `Salida` de `-4` y `"existenciaResultante":6`. |
| Más de lo que hay | `curl -i $API/productos/$ARROZ/salidas -H "$E" -H "$J" -d '{"cantidad":50,"motivo":"Venta"}'` | 409: «No hay suficiente existencia de Arroz selecto: hay 6 y quieres sacar 50. La existencia no cambió.» |
| Datos inválidos (RD-07) | `curl -i $API/productos/$ARROZ/salidas -H "$E" -H "$J" -d '{"cantidad":-1,"motivo":""}'` | 400: «La cantidad no puede ser menor que cero. Falta el motivo.» |
| Historial | `curl -s $API/productos/$ARROZ/movimientos -H "$E"` | La entrada de 10 y la salida de 4, en orden, cada una con su existencia resultante, quién y cuándo. |

#### Funcionalidad 6: ajuste por conteo físico, con Gestión de permisos

Ajustar la existencia es para Administradores. Un Estándar puede pedir el permiso `AjustarExistencia` en Gestión de permisos, y solo cuando un Administrador lo aprueba puede ajustar. El negocio le pregunta a Gestión de permisos en cada ajuste ([`ServicioExistencias.AjustarAsync`](backend/src/Inventario.Negocio/Existencias/ServicioExistencias.cs)), así que sirve con la misma sesión.

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| El Administrador ajusta | `curl -s $API/productos/$ACEITE/ajuste -H "$A" -H "$J" -d '{"existenciaContada":20,"motivo":"Conteo fisico de octubre"}'` | 201: «Existencia ajustada. Existencia de Aceite de soya: 20.», con un movimiento `Ajuste` de `-4`. |
| Un Estándar sin el permiso | `curl -i $API/productos/$ARROZ/ajuste -H "$E" -H "$J" -d '{"existenciaContada":3,"motivo":"Conteo fisico"}'` | 403: «Ajustar la existencia es solo para: Administrador. Tu rol es Estándar. Puedes pedir el permiso AjustarExistencia con una solicitud; cuando un Administrador la apruebe, podrás hacerlo.» La existencia del arroz sigue en 6. |
| Pedir el permiso | `SOL=$(curl -s $API/solicitudes -H "$E" -H "$J" -d '{"permiso":"AjustarExistencia","justificacion":"Hago el conteo de fin de mes"}' \| primer_id); echo; echo $SOL`. En la interfaz: `/permisos`, «Pedir un permiso». | 201: «Solicitud creada. Queda Pendiente…», con `"estado":"Pendiente"`. |
| Con la solicitud Pendiente | Repite el ajuste del Estándar. | El mismo 403: una solicitud sin aprobar no da el permiso. |
| El Administrador aprueba | `curl -s -X POST $API/solicitudes/$SOL/aprobar -H "$A"` (o «Aprobar» en `/permisos`) | 200: «Solicitud aprobada. … ya puede usar AjustarExistencia.», con `"estado":"Aplicada"`. |
| Ahora sí ajusta | Repite el ajuste del Estándar, con el mismo `TOKEN_EST`. | 201: «Existencia ajustada. Existencia de Arroz selecto: 3.» El movimiento lleva el nombre del Estándar. |
| Datos inválidos (RD-07) | `curl -i $API/productos/$ARROZ/ajuste -H "$A" -H "$J" -d '{"existenciaContada":-5}'` | 400: «La existencia contada no puede ser menor que cero. Falta el motivo.» |

Si en lugar de aprobar la solicitud un Administrador la rechaza (sección 9), el Estándar sigue recibiendo el 403.

#### Funcionalidad 7: alerta de stock bajo

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Productos por debajo de su punto de reorden | `curl -s $API/productos/stock-bajo -H "$E"` | Solo el arroz (existencia 3, punto de reorden 5), con `"stockBajo":true`. El aceite (20 de 12) no sale. |

Además del listado, cuando un producto cruza su punto de reorden hacia abajo los Administradores reciben un aviso en su bandeja y por correo: ver [Notificaciones](#notificaciones). En la pantalla `/productos` los productos con stock bajo salen marcados, y la portada los cuenta.

#### Funcionalidad 8: cotizar una orden en otra moneda (API externa)

Usa la tasa de cambio de ExchangeRate-API ([API externa](#api-externa)). Los costos de las órdenes están en pesos dominicanos (DOP).

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Con la clave de ejemplo de `.env.example` | `curl -i "$API/ordenes/$ORDEN/cotizacion?moneda=USD" -H "$E"` | 503: «El servicio de tasas de cambio no aceptó la clave de TASA_CAMBIO_API_CLAVE (respondió «invalid-key»)…» (o «inactive-account»). |
| El resto sigue funcionando | `curl -s $API/ordenes/$ORDEN -H "$E"` | 200 con la orden. |
| Con tu clave en `.env` | Pon tu clave en `.env`, corre `docker compose up -d` y repite la cotización. | 200: «La orden … suma 13,552.00 DOP, unos … USD con la tasa de ExchangeRate-API.», con `tasa`, `totalConvertido` y `tasaActualizadaEn` (ver el [ejemplo real](#api-externa)). |
| Moneda inválida (RD-07) | `curl -i "$API/ordenes/$ORDEN/cotizacion?moneda=DOLAR" -H "$E"` y luego con `moneda=DOP` | 400: «Indica la moneda con su código de tres letras (moneda), por ejemplo USD o EUR.» y 400: «Los costos de la orden ya están en DOP. Elige otra moneda, por ejemplo USD o EUR.» No se llama a la API. |
| Orden que no existe | `curl -i "$API/ordenes/9999/cotizacion?moneda=USD" -H "$E"` | 404: «La orden de compra no existe.» |
| Sin sesión | `curl -i "$API/ordenes/$ORDEN/cotizacion?moneda=USD"` | 401: «Necesitas iniciar sesión para usar esta operación.» |

#### Reinicio (RD-09)

`docker compose restart` y, con los mismos tokens, `curl -s $API/ordenes -H "$E"` y `curl -s $API/productos/$ARROZ/movimientos -H "$E"`. Las órdenes, los productos con su existencia y todos los movimientos siguen ahí.

### 9. Gestión de permisos (RF-GP-01 a 07)

Un usuario pide permiso para ejecutar una operación de Administrador. Un Administrador lo aprueba o lo rechaza con un motivo, y al aprobarlo el sistema se lo otorga en el acto.

**Qué se puede pedir.** Las operaciones de Administrador marcadas como solicitables en [`Operaciones.cs`](backend/src/Inventario.Api/Acceso/Operaciones.cs) y el permiso que declara el negocio en [`PermisosNegocio.cs`](backend/src/Inventario.Negocio/PermisosNegocio.cs):

| Permiso | Qué permite |
|---|---|
| `ListarUsuarios` | Ver la lista de usuarios con su rol y su estado (`GET /api/usuarios`, página `/usuarios`). |
| `ReactivarUsuario` | Devolverle el acceso a un usuario desactivado. |
| `AjustarExistencia` | Corregir la existencia de un producto después de un conteo físico ([sección 8, funcionalidad 6](#funcionalidad-6-ajuste-por-conteo-físico-con-gestión-de-permisos)). |

No se pueden pedir `CambiarRol` (un Estándar nunca cambia roles, RF-CA-08), las operaciones que resuelven solicitudes (RF-GP-02 y 07) ni `DesactivarUsuario` (podría dejar el sistema sin Administradores activos). El catálogo lo arma el host con su tabla de operaciones y los permisos del negocio, y se lo pasa a la pieza, así el Core no conoce las operaciones del módulo de negocio (RD-03).

Los dos primeros los hace cumplir el host con el permiso que Control de acceso lee en cada petición. `AjustarExistencia` lo hace cumplir el negocio, que le pregunta a Gestión de permisos con `IPermisosConcedidos` si la solicitud del usuario está aplicada.

**Máquina de estados (RD-04).** Los estados están en [`EstadoSolicitud.cs`](backend/src/Inventario.Core.GestionPermisos/Solicitudes/EstadoSolicitud.cs). Las transiciones se resuelven en un único punto, [`TransicionesSolicitud.cs`](backend/src/Inventario.Core.GestionPermisos/Solicitudes/TransicionesSolicitud.cs), que dice quién ejecuta cada una, con qué condición y qué deja registrado. Nadie más valida estados.

| Desde | Hacia | Quién | Condición |
|---|---|---|---|
| Pendiente | Aprobada | Administrador | La solicitud está en Pendiente. Registra quién aprobó y cuándo. |
| Aprobada | Aplicada | El sistema | Automática, inmediatamente después de aprobar: otorga el permiso. |
| Pendiente | Rechazada | Administrador | Exige un motivo escrito. Registra quién, cuándo y el motivo. |
| Cualquier otra combinación | — | — | Prohibida: se rechaza (409) y la solicitud no cambia. |

En las transiciones que ejecuta un Administrador, quien resuelve no puede ser quien pidió (RF-GP-07). Aplicada y Rechazada son terminales.

```mermaid
stateDiagram-v2
    [*] --> Pendiente: un usuario pide un permiso
    Pendiente --> Aprobada: un Administrador la aprueba
    Aprobada --> Aplicada: el sistema otorga el permiso
    Pendiente --> Rechazada: un Administrador la rechaza con motivo
    Aplicada --> [*]
    Rechazada --> [*]
```

**Dónde queda guardado.** Las solicitudes, en `gestion_permisos.solicitudes_permiso`. El permiso otorgado, en `control_acceso.permisos_otorgados`: Control de acceso es quien responde qué puede hacer cada usuario, y lee esos permisos en cada petición. Por eso sirven sin volver a iniciar sesión.

**Preparación.** Hacen falta dos sesiones: la del Administrador de `.env` y la de un usuario Estándar. La preparación registra a Luis, espera su correo de activación en Mailpit y lo activa (la función `cuenta`), así que funciona con la base vacía. En la pantalla, lo mismo se hace en `/permisos`. En Git Bash:

```bash
API=http://localhost:8080/api; J='Content-Type: application/json'
token() { curl -s $API/acceso/sesion -H "$J" -d "{\"correo\":\"$1\",\"contrasena\":\"$2\"}" | sed -nE 's/.*"token":"([^"]+)".*/\1/p'; }
cuenta() {
  curl -s $API/acceso/registro -H "$J" -d "{\"nombre\":\"$1\",\"correo\":\"$2\",\"contrasena\":\"clave1234\"}"; echo
  for i in $(seq 60); do ID=$(curl -s "http://localhost:8080/correo/api/v1/search?query=to:$2" | grep -o '"ID":"[^"]*"' | head -1 | cut -d'"' -f4); [ -n "$ID" ] && break; sleep 1; done
  curl -s $API/acceso/activar -H "$J" -d "{\"token\":\"$(curl -s http://localhost:8080/correo/view/$ID.txt | grep -o 'token=[A-Za-z0-9_-]*' | cut -d= -f2)\"}"; echo
}
cuenta Luis luis@ejemplo.com
TOKEN_ADMIN=$(token admin@inventario.local Admin12345)
TOKEN_EST=$(token luis@ejemplo.com clave1234)
primer_id() { tee /dev/stderr | grep -o '"id":[0-9]*' | head -1 | cut -d: -f2; }
echo "$TOKEN_ADMIN / $TOKEN_EST"
```

En la interfaz todo está en **`/permisos`** (enlace «Permisos» en la barra). Un Estándar ve «Pedir un permiso» y «Mis solicitudes»; un Administrador ve además «Solicitudes pendientes», con «Aprobar» y una caja para el motivo junto a «Rechazar». Para ver la base: `docker compose exec db psql -U inventario -d inventario`.

Sigue las filas en orden: cada una usa lo que dejó la anterior. `$SOL`, `$SOL2` y `$SOL3` son los números que devuelve cada solicitud al crearse.

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Antes de pedir (RF-GP-05) | `curl -i http://localhost:8080/api/usuarios -H "Authorization: Bearer $TOKEN_EST"` | 403: «La operación ListarUsuarios es solo para: Administrador. Tu rol es Estándar. Puedes pedir el permiso ListarUsuarios con una solicitud.» |
| Crear una solicitud (RF-GP-01) | En `/permisos`, como el Estándar, elige `ListarUsuarios` y pulsa «Enviar solicitud». Con `curl`: `SOL=$(curl -s http://localhost:8080/api/solicitudes -H "Authorization: Bearer $TOKEN_EST" -H 'Content-Type: application/json' -d '{"permiso":"ListarUsuarios","justificacion":"Hago el conteo mensual"}' \| primer_id); echo; echo $SOL` | 201: «Solicitud creada. Queda Pendiente hasta que un Administrador la apruebe o la rechace.», con `"estado":"Pendiente"`. Su `id` queda en `SOL`. |
| Entrada inválida (RD-07) | `curl -i http://localhost:8080/api/solicitudes -H "Authorization: Bearer $TOKEN_EST" -H 'Content-Type: application/json' -d '{"permiso":"Volar"}'`, `curl -i http://localhost:8080/api/solicitudes -H "Authorization: Bearer $TOKEN_EST" -H 'Content-Type: application/json' -d '{}'` y `curl -i http://localhost:8080/api/solicitudes -H "Authorization: Bearer $TOKEN_EST" -H 'Content-Type: application/json' -d '{"permiso":"ListarUsuarios"}'` | 400: «El permiso «Volar» no se puede pedir. Los que existen son: ListarUsuarios, ReactivarUsuario, AjustarExistencia.»; 400: «Elige el permiso que pides: …»; 409: «Ya tienes una solicitud del permiso ListarUsuarios sin resolver.» |
| El Administrador consulta las pendientes (RF-GP-02) | En `/permisos`, como Administrador, mira «Solicitudes pendientes». Con `curl`: `curl -i http://localhost:8080/api/solicitudes/pendientes -H "Authorization: Bearer $TOKEN_ADMIN"` | 200 con la solicitud `$SOL`, quién la pidió y su justificación. |
| Un Estándar no ve las pendientes (RF-GP-02, RD-06) | `curl -i http://localhost:8080/api/solicitudes/pendientes -H "Authorization: Bearer $TOKEN_EST"` | 403: «La operación ConsultarSolicitudesPendientes es solo para: Administrador. Tu rol es Estándar.» En cambio, `curl -s http://localhost:8080/api/solicitudes/mias -H "Authorization: Bearer $TOKEN_EST"` le devuelve solo las suyas. |
| Un Estándar no aprueba (RD-06) | `curl -i -X POST http://localhost:8080/api/solicitudes/$SOL/aprobar -H "Authorization: Bearer $TOKEN_EST"` | 403: «La operación AprobarSolicitud es solo para: Administrador…». La solicitud sigue Pendiente. |
| Aprobar (RF-GP-03) | Pulsa «Aprobar» en la fila. Con `curl`: `curl -i -X POST http://localhost:8080/api/solicitudes/$SOL/aprobar -H "Authorization: Bearer $TOKEN_ADMIN"` | 200: «Solicitud aprobada. … ya puede usar ListarUsuarios.» La solicitud trae `"estado":"Aplicada"`, `resueltaPorId`, `resueltaPorNombre` y `resueltaEn`: quién aprobó y cuándo. Anota ese `resueltaEn`. En `psql`: `select id, estado, resuelta_por_id, resuelta_por_nombre, resuelta_en, aplicada_en from gestion_permisos.solicitudes_permiso;` |
| Se aplica sola (RF-GP-05) | Repite la primera fila con el **mismo** `TOKEN_EST`, sin volver a iniciar sesión: `curl -i http://localhost:8080/api/usuarios -H "Authorization: Bearer $TOKEN_EST"`. Luego: `curl -s http://localhost:8080/api/yo -H "Authorization: Bearer $TOKEN_EST"` | 200 con la lista de usuarios. `/api/yo` trae `"permisos":["ListarUsuarios"]`. En la interfaz, el Estándar ve el enlace «Usuarios» y «Mi cuenta» dice «Permisos otorgados: ListarUsuarios». Nadie hizo nada aparte de aprobar. En `psql`: `select * from control_acceso.permisos_otorgados;` |
| Aprobar dos veces (RF-GP-06) | Repite el `curl` de aprobar: `curl -i -X POST http://localhost:8080/api/solicitudes/$SOL/aprobar -H "Authorization: Bearer $TOKEN_ADMIN"`. Luego: `curl -s http://localhost:8080/api/solicitudes/$SOL -H "Authorization: Bearer $TOKEN_ADMIN"` | 409: «Una solicitud Aplicada no puede pasar a Aprobada: solo se permite Pendiente → Aprobada → Aplicada y Pendiente → Rechazada. La solicitud sigue Aplicada.» La consulta muestra el mismo estado y el mismo `resueltaEn` que devolvió la primera aprobación. |
| Rechazar sin motivo (RF-GP-04) | Como el Estándar, pide `ReactivarUsuario`: `SOL2=$(curl -s http://localhost:8080/api/solicitudes -H "Authorization: Bearer $TOKEN_EST" -H 'Content-Type: application/json' -d '{"permiso":"ReactivarUsuario"}' \| primer_id); echo`. Como Administrador, pulsa «Rechazar» con la caja de motivo vacía, o: `curl -i -X POST http://localhost:8080/api/solicitudes/$SOL2/rechazar -H "Authorization: Bearer $TOKEN_ADMIN"` (sin cuerpo) y otra vez con `-H 'Content-Type: application/json' -d '{"motivo":"   "}'` | 400: «Escribe el motivo del rechazo: sin motivo la solicitud no se rechaza.» `curl -s http://localhost:8080/api/solicitudes/$SOL2 -H "Authorization: Bearer $TOKEN_ADMIN"` sigue en Pendiente. |
| Rechazar con motivo (RF-GP-04) | Escribe un motivo y pulsa «Rechazar». Con `curl`: `curl -i -X POST http://localhost:8080/api/solicitudes/$SOL2/rechazar -H "Authorization: Bearer $TOKEN_ADMIN" -H 'Content-Type: application/json' -d '{"motivo":"Pideselo a tu supervisor primero"}'` | 200: «Solicitud rechazada. El solicitante verá el motivo.», con `"estado":"Rechazada"` y `motivoRechazo`. El Estándar lo ve en «Mis solicitudes». |
| De Rechazada a Aplicada (RF-GP-06) | `curl -i -X POST http://localhost:8080/api/solicitudes/$SOL2/aprobar -H "Authorization: Bearer $TOKEN_ADMIN"`. Luego consulta `$SOL2` y `/api/yo` del Estándar. | 409: «Una solicitud Rechazada no puede pasar a Aprobada: … La solicitud sigue Rechazada.» Sigue Rechazada, con `aplicadaEn` en `null`, y el Estándar no recibió `ReactivarUsuario`. |
| Nadie resuelve la suya (RF-GP-07) | Como Administrador, pide un permiso: `SOL3=$(curl -s http://localhost:8080/api/solicitudes -H "Authorization: Bearer $TOKEN_ADMIN" -H 'Content-Type: application/json' -d '{"permiso":"ReactivarUsuario"}' \| primer_id); echo`. Intenta aprobarla y rechazarla con su propio token: `curl -i -X POST http://localhost:8080/api/solicitudes/$SOL3/aprobar -H "Authorization: Bearer $TOKEN_ADMIN"` y `curl -i -X POST http://localhost:8080/api/solicitudes/$SOL3/rechazar -H "Authorization: Bearer $TOKEN_ADMIN" -H 'Content-Type: application/json' -d '{"motivo":"no"}'`. En la interfaz, su fila dice «(tú)». | 403 en los dos intentos: «Nadie resuelve su propia solicitud: otro Administrador debe aprobarla o rechazarla.» `$SOL3` sigue Pendiente. Solo otro Administrador puede resolverla (pásale el rol a otro usuario en `/usuarios`). |
| Un Estándar no ve las de otros (RF-GP-02) | `curl -i http://localhost:8080/api/solicitudes/$SOL3 -H "Authorization: Bearer $TOKEN_EST"` | 404: «La solicitud no existe.» No revela que existe; el Administrador sí la ve. |
| Reinicio (RD-09) | `docker compose restart` y repite las consultas de `$SOL`, `$SOL2` y `/api/usuarios` con `TOKEN_EST`. | Las tres solicitudes siguen con su estado y sus datos, y el Estándar conserva el permiso. |

Sobre «Rechazada → Aplicada»: ninguna operación de la API pasa una solicitud a Aplicada a mano. Eso lo hace el sistema justo después de aprobar, así que desde afuera la única forma de intentarlo es aprobar la solicitud rechazada, que es lo que hace la fila anterior. La prueba `PasarDeRechazadaAAplicadaSeRechazaYElEstadoNoCambia` intenta la transición directa contra la máquina de estados (ver [Pruebas](#pruebas)).

Si la aplicación se detuviera justo entre aprobar y otorgar el permiso, la solicitud quedaría Aprobada. Al arrancar, la API aplica las que hayan quedado así.

### 10. Manejador de documentos (RF-DOC-01 a 05)

Pieza 3 del Core, en [`backend/src/Inventario.Core.Documentos`](backend/src/Inventario.Core.Documentos). Todas sus operaciones exigen una sesión válida. La regla «solo el dueño o un Administrador» vive en [`ServicioDocumentos.cs`](backend/src/Inventario.Core.Documentos/ServicioDocumentos.cs), en el servidor: también se rechaza a quien llama a la API directamente, sin pasar por la pantalla (RD-06).

| Operación | Endpoint | Quién |
|---|---|---|
| SubirDocumento (RF-DOC-01) | `POST /api/documentos`, un formulario multipart con el archivo en el campo `archivo` | Cualquier usuario con sesión |
| ConsultarDocumentos (RF-DOC-01 y 02) | `GET /api/documentos` (el listado) y `GET /api/documentos/{id}` (un registro) | Cada usuario ve los suyos y un Administrador, los de todos. Con `?eliminados=true` (solo el Administrador) el listado incluye los eliminados. |
| DescargarDocumento (RF-DOC-03) | `GET /api/documentos/{id}/contenido` | Su dueño o un Administrador |
| EliminarDocumento (RF-DOC-04) | `DELETE /api/documentos/{id}` | Su dueño o un Administrador |

**Dónde queda guardado (RF-DOC-05).** El registro está en la tabla `documentos.documentos` de PostgreSQL: nombre, tipo, tamaño en bytes, fecha, quién lo subió (`subido_por_id` y `subido_por_nombre`) y, si se eliminó, cuándo y quién (`eliminado_en` y `eliminado_por_id`). El contenido está en el volumen `documentos`, con un nombre que genera la aplicación, nunca el que mandó el usuario. Un documento puede pesar hasta 10 MB.

**En la interfaz:** enlace «Documentos» de la barra (`/documentos`). Tiene «Subir un documento», la tabla con «Descargar» y «Eliminar» y, para un Administrador, la casilla «Mostrar también los eliminados».

**Preparación con `curl`.** Necesitas dos usuarios Estándar, Ana (la dueña) y Beto (otro usuario), y el Administrador. La función `cuenta` registra una cuenta, espera su correo de activación en Mailpit y abre el enlace. Si ya tienes dos cuentas Estándar activas, sáltala y usa las tuyas en `token`. En Git Bash:

```bash
API=http://localhost:8080/api; J='Content-Type: application/json'
token() { curl -s $API/acceso/sesion -H "$J" -d "{\"correo\":\"$1\",\"contrasena\":\"$2\"}" | sed -nE 's/.*"token":"([^"]+)".*/\1/p'; }
cuenta() {
  curl -s $API/acceso/registro -H "$J" -d "{\"nombre\":\"$1\",\"correo\":\"$2\",\"contrasena\":\"clave1234\"}"; echo
  for i in $(seq 60); do ID=$(curl -s "http://localhost:8080/correo/api/v1/search?query=to:$2" | grep -o '"ID":"[^"]*"' | head -1 | cut -d'"' -f4); [ -n "$ID" ] && break; sleep 1; done
  curl -s $API/acceso/activar -H "$J" -d "{\"token\":\"$(curl -s http://localhost:8080/correo/view/$ID.txt | grep -o 'token=[A-Za-z0-9_-]*' | cut -d= -f2)\"}"; echo
}
cuenta Ana ana@ejemplo.com; cuenta Beto beto@ejemplo.com
TOKEN_ANA=$(token ana@ejemplo.com clave1234); TOKEN_BETO=$(token beto@ejemplo.com clave1234); TOKEN_ADMIN=$(token admin@inventario.local Admin12345)
printf 'Factura 0042: 12 cajas de agua\n' > factura.txt
echo "$TOKEN_ANA / $TOKEN_BETO / $TOKEN_ADMIN"
```

`cuenta` imprime «Cuenta creada…» y «Cuenta activada. Ya puedes iniciar sesión.» por cada usuario, y la última línea muestra los tres tokens. Sigue las filas en orden: cada una usa lo que dejó la anterior.

| Para comprobar | Haz esto | Resultado esperado |
|---|---|---|
| Subir (RF-DOC-01) | `DOC=$(curl -s $API/documentos -H "Authorization: Bearer $TOKEN_ANA" -F "archivo=@factura.txt;type=text/plain" \| tee /dev/stderr \| grep -o '"id":[0-9]*' \| head -1 \| cut -d: -f2); echo; echo $DOC` | 201: «Documento «factura.txt» subido.», con `nombre`, `tipo` (`text/plain`), `tamanoBytes` (31), `subidoEn`, `subidoPorId` y `subidoPorNombre` (Ana). El número queda en `DOC`. En la interfaz: «Subir un documento». |
| El registro se consulta | `curl -s $API/documentos/$DOC -H "Authorization: Bearer $TOKEN_ANA"`. En la base: `docker compose exec -T db psql -U inventario -d inventario -c "select id, nombre, tipo, tamano_bytes, subido_en, subido_por_id, subido_por_nombre, eliminado_en from documentos.documentos"` | Los mismos cinco datos: nombre, tipo, tamaño, fecha y quién lo subió. |
| Listar lo propio (RF-DOC-02) | `curl -s $API/documentos -H "Authorization: Bearer $TOKEN_ANA"` y luego con `$TOKEN_BETO` | Ana ve su documento. Beto recibe `[]`: no ve los de otros usuarios. |
| El Administrador ve los de todos | `curl -s $API/documentos -H "Authorization: Bearer $TOKEN_ADMIN"` | El documento de Ana, con `"subidoPorNombre":"Ana"`. |
| Descargar (RF-DOC-03) | `curl -s $API/documentos/$DOC/contenido -H "Authorization: Bearer $TOKEN_ANA"` y luego con `$TOKEN_ADMIN` | Los dos reciben `Factura 0042: 12 cajas de agua`. Con `-i` se ve `Content-Disposition: attachment; filename=factura.txt`. En la interfaz: «Descargar». |
| Otro Estándar no descarga (RF-DOC-03, RD-06) | `curl -i $API/documentos/$DOC/contenido -H "Authorization: Bearer $TOKEN_BETO"` | 403: «El documento … no es tuyo. Solo quien lo subió o un Administrador puede descargarlo.» |
| Otro Estándar no elimina (RD-06) | `curl -i -X DELETE $API/documentos/$DOC -H "Authorization: Bearer $TOKEN_BETO"` | 403: «El documento … no es tuyo. Solo quien lo subió o un Administrador puede eliminarlo.» Sigue en el listado de Ana. |
| Sin sesión | `curl -i $API/documentos` y `curl -i $API/documentos -F "archivo=@factura.txt"` | 401: «Necesitas iniciar sesión para usar esta operación.» No se guarda nada. |
| Archivo vacío o ausente (RD-07) | `: > vacio.txt; curl -i $API/documentos -H "Authorization: Bearer $TOKEN_ANA" -F "archivo=@vacio.txt"` y `curl -i -X POST $API/documentos -H "Authorization: Bearer $TOKEN_ANA"` | 400: «El archivo está vacío. Sube un archivo con contenido.» y 400: «Envía el archivo en un formulario multipart/form-data, en el campo «archivo».» Ninguno se guarda. |
| Archivo de más de 10 MB (RD-07) | `head -c 11000000 /dev/zero > grande.bin; curl -i $API/documentos -H "Authorization: Bearer $TOKEN_ANA" -F "archivo=@grande.bin"` | 413: «El archivo pasa del máximo de 10 MB. No se guardó.» |
| Eliminar (RF-DOC-04) | `curl -i -X DELETE $API/documentos/$DOC -H "Authorization: Bearer $TOKEN_ANA"`. En la interfaz: «Eliminar». | 200: «Documento «factura.txt» eliminado. Ya no aparece en el listado; su registro se conserva.» |
| Ya no se lista ni se descarga | Repite el listado y la descarga de Ana. | `[]` y 404: «El documento … no existe o fue eliminado.» |
| El registro sigue (eliminación lógica) | Repite la consulta a la base de arriba o, como Administrador: `curl -s "$API/documentos?eliminados=true" -H "Authorization: Bearer $TOKEN_ADMIN"` | La fila sigue ahí, con `eliminado_en` y `eliminado_por_id`. El archivo también sigue en el volumen: `docker compose exec -T api sh -c 'ls -l $DOCUMENTOS_CARPETA'`. |
| Persistencia (RF-DOC-05) | Sigue la [sección 7](#7-reinicio-y-persistencia-rd-09-y-rf-doc-05). | El documento se lista y se descarga después de `docker compose down` y `up`. |

### 11. Historial

```bash
git log --oneline --graph --all
git ls-files
git log --all -p | grep -iE "TASA_CAMBIO_API_CLAVE=|SMTP_CONTRASENA=|POSTGRES_PASSWORD=|ADMIN_CONTRASENA="
git log --all --oneline -- .env
```

Cada funcionalidad se hizo en su propia rama y entró con un merge commit (`git log --merges --oneline`): hasta la Práctica 4, por pull request en GitHub ([#1](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/pull/1) a [#18](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/pull/18)); desde la Práctica 5, con `git merge --no-ff` de la rama. `.env` no está en ningún commit: el último comando no imprime nada. La búsqueda solo encuentra las líneas de `.env.example` (vacías en los commits viejos y con los valores de ejemplo desde la Práctica 4) y líneas de este README que las nombran: estos comandos y el `TASA_CAMBIO_API_CLAVE=tu-clave` de [API externa](#api-externa). Ninguna clave real.

## Pruebas

Un solo comando, desde la raíz del repositorio. Funciona en un clon recién hecho: no necesita `.env`, ni la base de datos, ni levantar la aplicación (RD-12).

```bash
docker compose -f docker-compose.pruebas.yml run --rm --build pruebas
```

Compila dentro de Docker y corre las nueve suites. La primera vez tarda unos minutos. Termina con:

```
Passed!  - Failed:     0, Passed:    12, Skipped:     0, Total:    12, ... - Inventario.Core.Reportes.Pruebas.dll (net10.0)
Passed!  - Failed:     0, Passed:    18, Skipped:     0, Total:    18, ... - Inventario.Core.ColaCorreos.Pruebas.dll (net10.0)
Passed!  - Failed:     0, Passed:    86, Skipped:     0, Total:    86, ... - Inventario.Core.GestionPermisos.Pruebas.dll (net10.0)
Passed!  - Failed:     0, Passed:    41, Skipped:     0, Total:    41, ... - Inventario.Core.Auditoria.Pruebas.dll (net10.0)
Passed!  - Failed:     0, Passed:    21, Skipped:     0, Total:    21, ... - Inventario.Core.Notificaciones.Pruebas.dll (net10.0)
Passed!  - Failed:     0, Passed:    38, Skipped:     0, Total:    38, ... - Inventario.Core.Documentos.Pruebas.dll (net10.0)
Passed!  - Failed:     0, Passed:   186, Skipped:     0, Total:   186, ... - Inventario.Negocio.Pruebas.dll (net10.0)
Passed!  - Failed:     0, Passed:    53, Skipped:     0, Total:    53, ... - Inventario.Core.ControlAcceso.Pruebas.dll (net10.0)
Passed!  - Failed:     0, Passed:    14, Skipped:     0, Total:    14, ... - Inventario.Integracion.Pruebas.dll (net10.0)
```

Las nueve líneas pueden salir en otro orden: 469 pruebas en total. Si tienes el SDK de .NET 10 instalado, también sirve `dotnet test backend/Inventario.slnx`.

Para correr una sola prueba, agrega un filtro al final del mismo comando:

```bash
docker compose -f docker-compose.pruebas.yml run --rm --build pruebas --filter "FullyQualifiedName~CancelarUnaOrdenRecibida"
```

En todas las suites salvo la de Control de acceso, cada prueba marca sus tres fases con comentarios (`// Preparar`, `// Actuar`, `// Verificar`), y su nombre dice qué comportamiento verifica. Todas, también las de Control de acceso, llevan el requisito que comprueban con `[Trait("Requisito", "...")]`, así que `--filter "Requisito=RF-CA-19"` corre solo las de ese requisito. En las nueve suites, cada prueba arma su propio entorno, con bases en memoria nuevas, así que no comparten datos: pasan en cualquier orden y por separado.

### Auditoría (Asignación 4 y el rastro del negocio)

Para correr solo estas, agrega `--filter "Requisito~RF-AUD"` al final del comando de Pruebas (55 pruebas en cinco suites). Cada una lee el registro de la misma base, con un contexto nuevo, y compara **todos** sus campos, incluidos el valor anterior y el nuevo, no solo que exista.

| Requisito | Prueba | Qué comprueba |
|---|---|---|
| RF-AUD-02 | [`AuditoriaSolicitudesPruebas`](backend/tests/Inventario.Core.GestionPermisos.Pruebas/AuditoriaSolicitudesPruebas.cs) `.AprobarDejaQuienAproboQueSolicitudYPermisoYCuando` y `.RechazarDejaQuienRechazoQueSolicitudCuandoYElMotivo` | Quién resolvió, la solicitud, la fecha (la misma que `resueltaEn`) y los estados antes y después, con el motivo. Una resolución rechazada, o perdida contra otro Administrador al mismo tiempo, no deja registro. |
| RF-AUD-03 | [`AuditoriaDocumentosPruebas`](backend/tests/Inventario.Core.Documentos.Pruebas/AuditoriaDocumentosPruebas.cs) `.SubirDejaQuienLoSubioCuandoYQueAntesNoExistia` y `.EliminarDejaQuienLoEliminoCuandoYQuePasoDeVigenteAEliminado` | Los dos registros con todos sus campos; una subida o eliminación rechazada no deja nada. |
| RF-AUD-04 | [`AuditoriaUsuariosPruebas`](backend/tests/Inventario.Core.ControlAcceso.Pruebas/AuditoriaUsuariosPruebas.cs) `.CambiarElRolDejaQuienLoCambioCuandoYElRolAnteriorYElNuevo`, `.DesactivarDejaElEstadoAnteriorElNuevoYCuantasSesionesSeCerraron` y `.ReactivarDejaElEstadoAnteriorYElNuevo` | El rol o el estado antes y después; un cambio que no ocurre (último Administrador, mismo rol) no deja registro. |
| RF-AUD-05 | `AuditoriaUsuariosPruebas.RestablecerConUnCodigoPedidoPorElPropioUsuario…`, `.ForzarElRestablecimientoDiceQueLoInicioUnAdministrador…`, `.DefinirLaContrasenaConElCodigoDeUnRestablecimientoForzado…` y `.CambiarLaContrasenaPropia…` | `iniciadoPor` (`PropioUsuario` o `Administrador`) y que ninguna contraseña, hash ni código aparece en ningún campo. |
| RF-AUD-07 | [`ConsultaAuditoriaPruebas`](backend/tests/Inventario.Core.Auditoria.Pruebas/ConsultaAuditoriaPruebas.cs) `.UnEstandarNoConsultaElHistorial` | Un Estándar recibe el rechazo (403 en la API) y ningún registro; también con un filtro inválido y sin sesión. Más una prueba por filtro, y `ElRangoDeFechasIncluyeElPrimerYElUltimoDiaCompletosEnElDiaDelNegocio` con registros justo dentro y justo fuera del rango. |
| RF-AUD-06 | [`HistorialPruebas`](backend/tests/Inventario.Core.Auditoria.Pruebas/HistorialPruebas.cs) `.NingunaOperacionExpuestaModificaNiBorraRegistros` | Llama a todas las operaciones de la pieza (consultar con cada filtro, como cada usuario, y agregar) y comprueba que los registros de antes siguen idénticos. Además, `LaPiezaNoTieneNingunaOperacionDeEdicionNiDeBorradoNiSiquieraOculta` revisa por reflexión todos los métodos de la pieza, y modificar o borrar un registro desde el contexto se rechaza. |
| Rastro del negocio (RF-AUD-01) | [`AuditoriaNegocioPruebas`](backend/tests/Inventario.Negocio.Pruebas/AuditoriaNegocioPruebas.cs) `.EnviarUnaOrdenDejaQuienLaEnvioCuandoYDeQueEstadoAQueEstado`, `.RecibirUnaOrdenRegistraLoQueEntroAlInventario` y `.UnAjusteDeUnEstandarDiceQueLoAutorizoElPermisoAprobado` | Los cambios de estado de una orden y los ajustes de existencia, con lo que entró al inventario y quién autorizó el ajuste; un cambio rechazado no deja registro, y las salidas y el catálogo no se auditan. |
| RF-AUD-01, RD-07, RD-11 | `HistorialPruebas` y `ConsultaAuditoriaPruebas` | Un registro sin alguno de sus datos no se crea; cada filtro inválido da su mensaje; la hora se guarda en UTC y es la del cambio. |

Que estas pruebas detectan errores se comprobó rompiendo cada regla a propósito (11 cambios, como quitar el último día del rango o no guardar el registro al reactivar): con cada uno falla al menos la prueba que lo cubre. El detalle está en la [bitácora](docs/bitacora-asignacion-4.md).

### Notificaciones, cola y reportes (Práctica 5)

Cada una cubre los criterios de [`docs/criterios-notificaciones-reportes.md`](docs/criterios-notificaciones-reportes.md) (N-, C- y R-), sin la API ni PostgreSQL.

| Suite o archivo | Qué prueba |
|---|---|
| [`Inventario.Core.Notificaciones.Pruebas`](backend/tests/Inventario.Core.Notificaciones.Pruebas/NotificacionesPruebas.cs) (21) | La pieza con dobles de Control de acceso (`DirectorioFalso`) y de la cola (`ColaFalsa`): a quién llega cada aviso, el correo encolado o no según la preferencia de cada usuario, ver y marcar solo las propias (también un Administrador), los filtros y que sin sesión no se hace nada (RF-NOT-01, 02, 04 a 07, RD-06). |
| [`Inventario.Core.ColaCorreos.Pruebas`](backend/tests/Inventario.Core.ColaCorreos.Pruebas/ColaCorreosPruebas.cs) (18) | Reintentos: antes del máximo sigue Pendiente con su error, al llegar al máximo queda Fallido, y uno que falló y después sale queda Enviado con sus intentos; `COLA_MAX_INTENTOS` válido e inválido; encolar no intenta nada; la consulta de la cola con su resumen y su filtro (RF-NOT-08, 10, 11). El procesador usa `FOR UPDATE SKIP LOCKED`, propio de PostgreSQL: lo comprueba el recorrido de [cómo provocar un fallo](#cómo-provocar-un-fallo-de-envío). |
| [`Inventario.Core.Reportes.Pruebas`](backend/tests/Inventario.Core.Reportes.Pruebas/RangoFechasPruebas.cs) (12) | El rango de fechas: los dos días completos en hora de Santo Domingo, un solo día, los meses recortados y cada rango inválido con su mensaje, incluidas las fechas fuera de 1900–2100 (RF-REP-05, RD-07). |
| [`AvisosPruebas.cs`](backend/tests/Inventario.Core.GestionPermisos.Pruebas/AvisosPruebas.cs) y [`ReporteSolicitudesPruebas.cs`](backend/tests/Inventario.Core.GestionPermisos.Pruebas/ReporteSolicitudesPruebas.cs) (Gestión de permisos, 15) | Crear avisa solo a los Administradores; aprobar y rechazar avisan al solicitante (con el motivo); una resolución rechazada no avisa. El reporte de solicitudes por mes y estado, lo de cada rol, dos rangos y el último día (RF-NOT-01, 02, RF-REP-01, 04, 05). |
| [`AvisosNegocioPruebas.cs`](backend/tests/Inventario.Negocio.Pruebas/AvisosNegocioPruebas.cs) y [`ReporteComprasPruebas.cs`](backend/tests/Inventario.Negocio.Pruebas/ReporteComprasPruebas.cs) (negocio, 11) | Recibir una orden avisa a los Administradores y las demás transiciones no; el reporte de compras por proveedor, lo que ve un Estándar, dos rangos, un rango sin compras y uno inválido (RF-NOT-03, RF-REP-02, 04, 05). |
| [`NotificacionesIntegracionPruebas.cs`](backend/tests/Inventario.Integracion.Pruebas/NotificacionesIntegracionPruebas.cs) (integración, 2) | Con Control de acceso, Gestión de permisos, Notificaciones y la cola **reales**: un Administrador desactivado no recibe nada y los correos se encolan solo para los activos; con el correo apagado, el rechazo llega solo a la bandeja. |

Para correr solo las de un requisito, por ejemplo `--filter "Requisito=RF-NOT-07"` o `--filter "Requisito=RF-REP-04"` al final del comando de Pruebas.

### Pruebas de regresión de la Asignación 3

Una por hallazgo de la auditoría ([`docs/bitacora-asignacion-3.md`](docs/bitacora-asignacion-3.md)). El nombre empieza con el
número del hallazgo y un comentario lo cita. Corren con el comando de arriba, junto con todas las demás; para correr solo
estas cuatro, agrega `--filter "FullyQualifiedName~Hallazgo"` al final del mismo comando.

| Hallazgo | Prueba | Qué comprueba |
|---|---|---|
| 1 | `ColaCorreosPruebas.Hallazgo1_UnCorreoConDestinatarioInvalidoQuedaFallidoSinGastarIntentos` | Un correo para `prueba.@ejemplo.com` queda Fallido al encolarse, con 0 intentos y el motivo. |
| 2 | `AvisosPruebas.Hallazgo2_DosSolicitudesSimultaneasDelMismoPermisoCreanUnaSolaYAvisanUnaVez` | Si otra solicitud igual se guarda entre la comprobación y el guardado, la segunda da 409, queda una sola y hay un solo aviso. |
| 3 | `ReporteComprasPruebas.Hallazgo3_UnaOrdenRecibidaLaNocheDelUltimoDiaCuentaEnEseDiaDelNegocio` | Una orden recibida el 31 de octubre a las 22:30 en Santo Domingo cuenta en octubre y no en noviembre. |
| 4 | `NotificacionesPruebas.Hallazgo4_DosCambiosSimultaneosDePreferenciasNoFallanYQuedaElUltimo` | Dos cambios de preferencias a la vez no fallan y queda el último. |

Que cada una falla sin su corrección y pasa con ella lo comprueba
[`docs/evidencias/asignacion-3/antes-y-despues.sh`](docs/evidencias/asignacion-3/antes-y-despues.sh) (necesita el SDK de .NET 10).

### Manejador de documentos (38 pruebas)

Están en [`backend/tests/Inventario.Core.Documentos.Pruebas`](backend/tests/Inventario.Core.Documentos.Pruebas/DocumentosPruebas.cs) y prueban la pieza por `IServicioDocumentos`, como la usa la API, sin la API ni PostgreSQL. Usan SQLite en memoria, una carpeta temporal propia de cada prueba como almacén, un reloj controlado y, en lugar de Control de acceso, `UsuarioActualFalso`, que dice quién hace la petición (o que no hay sesión). Lo guardado se lee con un contexto nuevo y desde la carpeta del almacén.

| Requisito | Lo que se verifica | Pruebas |
|---|---|---|
| RF-DOC-01 (11) | Subir registra nombre, tipo, tamaño, fecha y quién lo subió, y el registro se consulta con todos esos datos. | `SubirRegistraNombreTipoTamanoFechaYQuienLoSubio`, `ElContenidoSubidoQuedaEnElAlmacen`, `ElRegistroSeConsultaConTodosSusDatos`, `ElNombreGuardadoNoTraeCarpetas` (4 casos), `UnTipoSinFormaValidaSeGuardaComoGenerico` (4 casos) |
| RF-DOC-02 (5) | El listado no trae eliminados ni documentos de otros, salvo para el Administrador. | `UnEstandarSoloVeSusDocumentos`, `ElListadoNoIncluyeLosEliminados`, `ElAdministradorVeLosDeTodosSinLosEliminados`, `ElAdministradorPuedePedirTambienLosEliminados`, `UnEstandarNoPuedePedirLosEliminados` |
| RF-DOC-03 (6) | Solo el dueño o un Administrador descargan; otro usuario recibe un rechazo. | `ElDuenoDescargaElMismoContenidoQueSubio`, `UnAdministradorDescargaElDocumentoDeOtro`, `OtroEstandarRecibeUnRechazoAlDescargar`, `OtroEstandarRecibeUnRechazoAlConsultarElRegistro`, `UnDocumentoEliminadoYaNoSeDescarga`, `DescargarUnDocumentoQueNoExisteSeRechaza` |
| RF-DOC-04 (4) | Eliminar es lógico: el registro y el archivo siguen; solo el dueño o un Administrador eliminan. | `EliminarEsLogicoElRegistroYElArchivoSiguenGuardados`, `OtroEstandarRecibeUnRechazoAlEliminarYElDocumentoSigue`, `UnAdministradorEliminaElDocumentoDeOtro`, `EliminarDosVecesElMismoDocumentoSeRechazaLaSegunda` |
| RD-06 (5, más 3 que también llevan RF-DOC-03 o 04) | Sin sesión no se hace nada, y otro usuario es rechazado aunque llame al servicio directamente. | `SinSesionNoSeSubeNada`, `SinSesionNoSeLeeNingunDocumento` (3 casos: listar, consultar y descargar), `SinSesionNoSeElimina`, y las tres `OtroEstandarRecibeUnRechazo…` |
| RD-07 (4) | Un archivo ausente, vacío o de más del máximo se rechaza y no deja ni registro ni archivo. | `SubirSinArchivoSeRechazaSinGuardarNada`, `SubirUnArchivoVacioSeRechazaSinGuardarNada`, `SubirUnArchivoQuePasaDelMaximoSeRechazaSinGuardarNada`, `UnArchivoDelTamanoMaximoSeAcepta` |

Para correr solo las de un requisito:

```bash
docker compose -f docker-compose.pruebas.yml run --rm --build pruebas --filter "Requisito=RF-DOC-03"
```

### Módulo de negocio (186 pruebas)

Están en `backend/tests/Inventario.Negocio.Pruebas` y prueban el negocio sin la API, ni PostgreSQL, ni internet. La máquina de estados se prueba en memoria, sin base de datos. Los servicios usan SQLite en memoria y un reloj controlado, y en lugar del Core usan dos dobles de sus interfaces: `UsuarioActualFalso` (Control de acceso) dice quién hace la petición y `PermisosConcedidosFalso` (Gestión de permisos) dice qué permisos están aprobados y anota cada consulta.

| Archivo | Qué prueba |
|---|---|
| [`TransicionesOrdenCompraPruebas.cs`](backend/tests/Inventario.Negocio.Pruebas/TransicionesOrdenCompraPruebas.cs) | La máquina de estados de la orden de compra (73 pruebas): al menos una por cada fila de las tablas de permitidas y prohibidas, la de que de un estado terminal no se sale y que las transiciones que ofrece la pantalla salen de la misma tabla según el estado y el rol. [`docs/maquina-de-estados.md`](docs/maquina-de-estados.md#qué-prueba-cubre-cada-fila) dice qué prueba cubre cada fila. En las prohibidas se comprueba el rechazo y que la orden no cambió. |
| [`OrdenesPruebas.cs`](backend/tests/Inventario.Negocio.Pruebas/OrdenesPruebas.cs) | Funcionalidades 3 y 4 por `IServicioOrdenes`: armar la orden, y que lo que decide la máquina de estados es lo que queda guardado (23 pruebas). |
| [`ExistenciasPruebas.cs`](backend/tests/Inventario.Negocio.Pruebas/ExistenciasPruebas.cs) | Funcionalidades 5 y 6 por `IServicioExistencias`: salidas, historial y el ajuste según lo que responda Gestión de permisos (18 pruebas). |
| [`CatalogoPruebas.cs`](backend/tests/Inventario.Negocio.Pruebas/CatalogoPruebas.cs) | Funcionalidades 1, 2 y 7: proveedores, productos y stock bajo (15 pruebas). |
| [`CotizacionesPruebas.cs`](backend/tests/Inventario.Negocio.Pruebas/CotizacionesPruebas.cs) | Funcionalidad 8 por `IServicioCotizaciones`, con la API reemplazada por `TasasFalsas`: la cuenta y el redondeo, que cotizar no cambia la orden, que una moneda inválida o una orden inexistente no llegan a la API, y que si la API falla la cotización se rechaza y el resto del negocio sigue (13 pruebas). |
| [`TasasExchangeRateApiPruebas.cs`](backend/tests/Inventario.Negocio.Pruebas/TasasExchangeRateApiPruebas.cs) | El cliente real de ExchangeRate-API con respuestas HTTP simuladas, sin internet: la clave sale de las opciones (RD-10), y sin clave, con una clave que la API no acepta, con un error, con un cuerpo que no es JSON, sin conexión o con una espera vencida devuelve un fallo controlado, nunca una excepción (RD-07, RD-08) (14 pruebas). |
| [`AvisoStockBajoPruebas.cs`](backend/tests/Inventario.Negocio.Pruebas/AvisoStockBajoPruebas.cs) | El aviso de stock bajo (criterios N-16 a N-20): avisa a los Administradores al cruzar el punto de reorden y no en cada salida, quedar justo en el punto no es stock bajo, un rechazo no avisa, y dos salidas a la vez que cruzan el punto guardan una y avisan una sola vez (8 pruebas). |
| [`AuditoriaNegocioPruebas.cs`](backend/tests/Inventario.Negocio.Pruebas/AuditoriaNegocioPruebas.cs) | El rastro del negocio en Auditoría (ver arriba, 11 pruebas). |

Para correr solo la máquina de estados:

```bash
docker compose -f docker-compose.pruebas.yml run --rm --build pruebas --filter "FullyQualifiedName~TransicionesOrdenCompraPruebas"
```

### Integración: negocio con Gestión de permisos (5 pruebas, más 2 de notificaciones, 2 de arquitectura y 5 de la entrada JSON)

Están en [`backend/tests/Inventario.Integracion.Pruebas`](backend/tests/Inventario.Integracion.Pruebas/AjusteConPermisoPruebas.cs). Usan Control de acceso, Gestión de permisos y el módulo de negocio **reales**, sin dobles de ninguno y sin la aplicación levantada. Cada pieza tiene su propia base SQLite en memoria (en PostgreSQL, su propio esquema). Como hace el host en cada petición, la credencial de sesión se valida en Control de acceso y el usuario que devuelve es el usuario actual de las otras piezas.

| Prueba | Qué verifica |
|---|---|
| `UnEstandarAjustaLaExistenciaSoloDespuesDeQueUnAdministradorApruebaSuSolicitud` | Las dos caras: con la solicitud Pendiente, el ajuste del Estándar se rechaza; después de que un Administrador la aprueba, el mismo ajuste se permite y la existencia cambia. |
| `UnEstandarQueNoPidioElPermisoNoAjustaLaExistencia` | Sin solicitud, el ajuste se rechaza y no queda ningún movimiento. |
| `SiUnAdministradorRechazaLaSolicitudElEstandarSigueSinAjustar` | Una solicitud rechazada no da el permiso. |
| `ElPermisoAprobadoAOtroEstandarNoLeSirveAAna` | El permiso es del solicitante y de nadie más. |
| `AlAprobarElPermisoTambienQuedaOtorgadoEnControlDeAcceso` | La misma sesión, validada otra vez, ya trae el permiso (RF-GP-05). |

En la misma suite, [`ArquitecturaPruebas`](backend/tests/Inventario.Integracion.Pruebas/ArquitecturaPruebas.cs) comprueba RD-03: ningún proyecto `Inventario.Core.*` llega a `Inventario.Negocio` siguiendo sus referencias, y ningún ensamblado del Core quedó enlazado con él. Se comprobó que falla agregando la referencia a mano en `Core.Documentos`.

Y [`EntradaJsonPruebas`](backend/tests/Inventario.Integracion.Pruebas/EntradaJsonPruebas.cs) comprueba cómo lee la API el cuerpo de una petición (RD-07), con la misma configuración que `Program.cs`: un texto con el carácter nulo (U+0000) se rechaza al leerlo. PostgreSQL no lo guarda y SQLite sí, así que las suites de las piezas no lo veían; en el proyecto final, nueve campos daban 500 con él y ahora dan 400.

### Gestión de permisos (86 pruebas)

Están en `backend/tests/Inventario.Core.GestionPermisos.Pruebas` y prueban la pieza directamente, sin la API ni PostgreSQL. Usan SQLite en memoria y un reloj controlado. En lugar de Control de acceso usan dos dobles de sus interfaces: `UsuarioActualFalso` dice quién hace la petición y `OtorgamientoFalso` anota los permisos otorgados.

| Archivo | Qué prueba |
|---|---|
| [`TransicionesPruebas.cs`](backend/tests/Inventario.Core.GestionPermisos.Pruebas/TransicionesPruebas.cs) | La máquina de estados sola, sin base de datos (39 pruebas). |
| [`SolicitudesPruebas.cs`](backend/tests/Inventario.Core.GestionPermisos.Pruebas/SolicitudesPruebas.cs) | RF-GP-01 a 07 a través de `IServicioSolicitudes`, como los usa la API. Lo guardado se lee con un contexto nuevo (27 pruebas). |

Cada prueba lleva el ID del requisito que verifica, con `[Trait("Requisito", "RF-GP-0X")]` justo encima de su nombre:

| Requisito | Lo que se verifica | Pruebas |
|---|---|---|
| RF-GP-01 (7) | La solicitud nace Pendiente. | `UnEstandarCreaUnaSolicitudQueNaceEnPendiente`, `CrearConUnPermisoQueNoSePuedePedirSeRechazaSinGuardarNada` (4 casos), `NoSeCreaUnaSegundaSolicitudDelMismoPermisoMientrasLaPrimeraNoSeResuelve`, `TrasUnRechazoSePuedeVolverAPedirElMismoPermiso` |
| RF-GP-02 (4) | El Administrador ve las pendientes; un Estándar no ve las de otros. | `ElAdministradorVeSoloLasSolicitudesPendientes`, `UnEstandarSoloVeSusPropiasSolicitudes`, `UnEstandarSinSolicitudesNoVeLasDeOtrosUsuarios`, `UnEstandarNoPuedeConsultarLaSolicitudDeOtroUsuario` |
| RF-GP-03 (2) | Queda registrado quién aprobó y cuándo. | `AprobarUnaPendienteLaDejaAprobadaConQuienAproboYCuando`, `AprobarDejaGuardadoQuienAproboYCuando` |
| RF-GP-04 (7) | Sin motivo (ausente o vacío) el rechazo no se completa y el estado no cambia; con motivo, el motivo queda guardado. | `RechazarUnaPendienteConMotivoLaDejaRechazadaConQuienCuandoYElMotivo`, `RechazarConMotivoDejaGuardadosElEstadoYElMotivo`, `RechazarSinMotivoNoSeCompletaYLaSolicitudSiguePendiente` (3 casos: nulo, vacío y espacios), `RechazarSinMotivoNoCambiaLaSolicitudGuardada`, `UnMotivoDeMasDe500CaracteresNoSeAcepta` |
| RF-GP-05 (8) | Tras aprobar, la solicitud llega a Aplicada y el permiso queda otorgado; solo entonces `IPermisosConcedidos` lo da por concedido. | `ElSistemaAplicaUnaAprobadaYRegistraCuando`, `AlAprobarElSistemaOtorgaElPermisoAlSolicitanteSinOtroPaso`, `AlRechazarNoSeOtorgaNingunPermiso`, `SiOtorgarFallaLaSolicitudQuedaAprobadaSinAplicar`, `AlArrancarSeAplicanLasSolicitudesQueQuedaronAprobadas`, `UnaSolicitudPendienteNoConcedeElPermiso`, `AlAprobarElPermisoConstaComoConcedidoSoloParaElSolicitante`, `UnaSolicitudRechazadaNoConcedeElPermiso` |
| RF-GP-06 (33) | Aprobar dos veces, Rechazada → Aplicada y cualquier otra transición fuera de la tabla se rechazan y el estado no cambia. | `AprobarDosVecesLaMismaSolicitudSeRechazaYElEstadoNoCambia`, `AprobarOtraVezUnaSolicitudQueQuedoAprobadaSeRechazaYConservaQuienLaAprobo`, `AprobarUnaSolicitudRechazadaSeRechazaYSigueRechazadaSinPermiso`, `PasarDeRechazadaAAplicadaSeRechazaYElEstadoNoCambia`, `UnaTransicionFueraDeLaTablaSeRechazaYLaSolicitudNoCambia` (26 casos: las 13 combinaciones fuera de la tabla, cada una intentada por un Administrador y por el sistema), `LaTablaDeclaraSoloLasTresTransicionesDelEnunciadoConQuienLasEjecuta`, `UnAdministradorNoPuedeMarcarAplicadaUnaSolicitudPorqueEsoLoHaceElSistema`, `LosUnicosEstadosTerminalesSonAplicadaYRechazada` |
| RF-GP-07 (5) | Un Administrador que aprueba o rechaza su propia solicitud recibe un rechazo. | `UnAdministradorNoApruebaSuPropiaSolicitud`, `UnAdministradorNoRechazaSuPropiaSolicitud`, `UnAdministradorNoPuedeAprobarSuPropiaSolicitud`, `UnAdministradorNoPuedeRechazarSuPropiaSolicitud`, `OtroAdministradorSiPuedeAprobarLaSolicitudDeUnAdministrador` |

Para correr solo las de un requisito:

```bash
docker compose -f docker-compose.pruebas.yml run --rm --build pruebas --filter "Requisito=RF-GP-06"
```

Las demás suites no tienen pruebas con ese filtro, así que para ellas el comando dice «No test matches the given testcase filter». Es normal: la línea que importa es la de `Inventario.Core.GestionPermisos.Pruebas.dll`, con 33 pruebas.

### Control de acceso (53 pruebas)

Están en `backend/tests/Inventario.Core.ControlAcceso.Pruebas`. En lugar de PostgreSQL y SMTP usan SQLite en memoria, un reloj falso para provocar vencimientos y bloqueos, y una cola de correos falsa que guarda los enlaces. Cada prueba lleva su requisito (RF-CA-01 a 22, RD-05 y RD-07). Cubren la política de contraseña y la validación de datos, el hash, registro y activación, sesión y bloqueo, recuperación, cambio y restablecimiento forzado de contraseña, y administración de usuarios.

## Defectos

### Práctica 3: máquina de la orden de compra e integración

Cuatro defectos plantados a propósito en el código de producción del módulo de negocio. Cada uno está en su etiqueta, `practica-3-defecto-1` a `practica-3-defecto-4`, sobre un commit cuyo padre es `practica-3`. Ese commit cambia un solo archivo de `backend/src/Inventario.Negocio` (ninguna prueba) y su mensaje dice qué archivo y qué línea cambió. Con cualquiera de ellos, el mismo comando de [Pruebas](#pruebas) termina con pruebas fallidas; sobre `practica-3` pasan todas:

```bash
git checkout practica-3-defecto-1
docker compose -f docker-compose.pruebas.yml run --rm --build pruebas
git diff practica-3 practica-3-defecto-1 --stat
```

| Defecto | Qué se plantó | Prueba que lo detecta | Comportamiento que comprueba | También fallan |
|---|---|---|---|---|
| 1 | Se agrega a `Permitidas` la primera de la tabla de prohibidas, Enviada → Borrador (`TransicionesOrdenCompra.cs`, línea 43 nueva) | `PasarUnaOrdenEnviadaABorradorSeRechazaYSigueEnviada` | Pasar una orden Enviada a Borrador se rechaza con conflicto y la orden queda igual: estado, fecha, versión y existencia. | `UnaTransicionProhibidaSeRechazaYLaOrdenNoCambia` (Enviada → Borrador, con los dos roles), `LaTablaDeclaraSoloLasCuatroTransicionesPermitidasConQuienLasEjecuta`, `NingunaProhibidaExplicitaEstaEntreLasPermitidas` |
| 2 | Se agrega a `Permitidas` una transición que parte del estado terminal Cancelada: Cancelada → Borrador (`TransicionesOrdenCompra.cs`, línea 43 nueva) | `LosEstadosTerminalesSonRecibidaYCancelada` | Los únicos estados de los que no parte ninguna transición son Recibida y Cancelada. | `DeUnEstadoTerminalNoSeSaleYLaOrdenNoCambia` y `UnaTransicionProhibidaSeRechazaYLaOrdenNoCambia` (Cancelada → Borrador, con los dos roles): desde Cancelada no se sale. `LaTablaDeclaraSoloLasCuatroTransicionesPermitidasConQuienLasEjecuta` |
| 3 | Se elimina la verificación de la condición de la primera transición que declara una, Borrador → Enviada («al menos una línea»): su `Validar` pasa a `null` (`TransicionesOrdenCompra.cs`, línea 34) | `EnviarUnaOrdenSinLineasSeRechazaYSigueEnBorrador` | Enviar una orden sin líneas se rechaza y la orden sigue en Borrador, sin cambios. | `UnaOrdenSinLineasNoSeEnviaYSigueGuardadaEnBorrador` (por el servicio: lo guardado sigue en Borrador) |
| 4 | En el ajuste de existencia, se elimina la consulta a Gestión de permisos (y el rechazo que dependía de ella) (`ServicioExistencias.cs`, líneas 70 y 71) | `UnEstandarAjustaLaExistenciaSoloDespuesDeQueUnAdministradorApruebaSuSolicitud` (integración) | Con la solicitud Pendiente, el ajuste de un Estándar se rechaza; solo después de aprobarla se permite. | `UnEstandarQueNoPidioElPermisoNoAjustaLaExistencia`, `SiUnAdministradorRechazaLaSolicitudElEstandarSigueSinAjustar`, `ElPermisoAprobadoAOtroEstandarNoLeSirveAAna` (integración); `UnEstandarSinElPermisoAprobadoNoAjustaLaExistencia`, `ParaUnEstandarSeLePreguntaAGestionDePermisosPorSuPermisoDeAjuste`, `ElPermisoDeOtroUsuarioNoLeSirveAlEstandar` |

Sobre el defecto 1: en este código las prohibidas explícitas no se ejecutan porque no están en `Permitidas`; la lista `Prohibidas` solo da el motivo del rechazo. Por eso el cambio equivalente a «agregarla a las permitidas» es exactamente agregar su línea a `Permitidas`: con eso `Resolver` la encuentra y la ejecuta.

Sobre el defecto 3: la primera fila de la tabla, Borrador → Enviada, declara dos cosas: quién (Administrador) y la condición «la orden tiene al menos una línea». El defecto quita la verificación de la condición, que es la columna «Condición» del documento.

### Práctica 2: Gestión de permisos (variante A)

Los seis defectos de la Práctica 2 (**variante A**: matrícula 2025-1033, último dígito 3) se plantaron a propósito en el código de Gestión de permisos. Cada uno está en su etiqueta, `practica-2-defecto-1` a `practica-2-defecto-6`, sobre un commit cuyo padre es `practica-2`. Ese commit cambia solo un archivo de `backend/src/Inventario.Core.GestionPermisos` (ninguna prueba) y su mensaje dice qué archivo y qué línea cambió. Con cualquiera de ellos, el mismo comando de [Pruebas](#pruebas) termina con pruebas fallidas:

```bash
git checkout practica-2-defecto-1
docker compose -f docker-compose.pruebas.yml run --rm --build pruebas
git diff practica-2 practica-2-defecto-1 --stat
```

| Defecto | Requisito | Qué se plantó | Prueba que lo detecta | Comportamiento que comprueba | También fallan |
|---|---|---|---|---|---|
| 1 | RF-GP-06 | Al aprobar, «el estado es Pendiente» pasa a «el estado no es Rechazada» (`TransicionesSolicitud.cs`, línea 60) | `AprobarDosVecesLaMismaSolicitudSeRechazaYElEstadoNoCambia` | Aprobar por segunda vez una solicitud ya aplicada da conflicto, y la solicitud conserva su estado, quién la aprobó y cuándo, sin otorgar el permiso otra vez. | `AprobarOtraVezUnaSolicitudQueQuedoAprobadaSeRechazaYConservaQuienLaAprobo`, `UnaTransicionFueraDeLaTablaSeRechazaYLaSolicitudNoCambia` (Aprobada → Aprobada y Aplicada → Aprobada) |
| 2 | RF-GP-06 | Se agrega la transición Rechazada → Aplicada a la tabla (`TransicionesSolicitud.cs`, líneas 53 y 54) | `PasarDeRechazadaAAplicadaSeRechazaYElEstadoNoCambia` | Pasar una solicitud Rechazada a Aplicada da conflicto y la solicitud queda igual que antes. | `LaTablaDeclaraSoloLasTresTransicionesDelEnunciadoConQuienLasEjecuta`, `LosUnicosEstadosTerminalesSonAplicadaYRechazada`, `UnaTransicionFueraDeLaTablaSeRechazaYLaSolicitudNoCambia` (Rechazada → Aplicada), `TrasUnRechazoSePuedeVolverAPedirElMismoPermiso` |
| 3 | RF-GP-07 | Se elimina la verificación de que nadie resuelve su propia solicitud (`TransicionesSolicitud.cs`, líneas 80 a 83) | `UnAdministradorNoPuedeAprobarSuPropiaSolicitud` | Un Administrador que aprueba una solicitud creada por él recibe un rechazo, la solicitud sigue Pendiente y no se otorga nada. | `UnAdministradorNoPuedeRechazarSuPropiaSolicitud`, `UnAdministradorNoApruebaSuPropiaSolicitud`, `UnAdministradorNoRechazaSuPropiaSolicitud` |
| 4 | RF-GP-02 | En la consulta de las solicitudes del usuario, «el solicitante es el usuario que consulta» pasa a «no es» (`ServicioSolicitudes.cs`, línea 110) | `UnEstandarSoloVeSusPropiasSolicitudes` | Un Estándar ve exactamente su solicitud y no la de otro usuario. | `UnEstandarSinSolicitudesNoVeLasDeOtrosUsuarios` |
| 5 | RF-GP-06 | Se agrega la transición Aprobada → Pendiente a la tabla (`TransicionesSolicitud.cs`, líneas 53 y 54) | `LaTablaDeclaraSoloLasTresTransicionesDelEnunciadoConQuienLasEjecuta` | La tabla declara solo Pendiente → Aprobada, Aprobada → Aplicada y Pendiente → Rechazada, con quién ejecuta cada una. | `UnaTransicionFueraDeLaTablaSeRechazaYLaSolicitudNoCambia` (Aprobada → Pendiente): devolver una Aprobada a Pendiente da conflicto y la solicitud no cambia |
| 6 | RF-GP-04 | Al rechazar, se elimina el guardado del motivo (`SolicitudPermiso.cs`, línea 72) | `RechazarConMotivoDejaGuardadosElEstadoYElMotivo` | Tras rechazar con motivo, la solicitud guardada está Rechazada y tiene ese motivo. | `RechazarUnaPendienteConMotivoLaDejaRechazadaConQuienCuandoYElMotivo` |

Sobre el defecto 1: en esta pieza la operación de aprobar no tiene un `if` propio sobre el estado, porque todas las transiciones se resuelven en la tabla (RD-04). Su condición «el estado es Pendiente» es la búsqueda `t.Desde == desde` de la transición hacia Aprobada, y el defecto la cambia, solo para aprobar, por `desde != Rechazada`.

Sobre los defectos 2 y 5: la suite los detecta sin importar si la transición agregada se declara para el Administrador o para el sistema, porque cada combinación fuera de la tabla se intenta con los dos y la tabla se compara con la del enunciado, escrita a mano.

## Estructura del repositorio

```
.
├── Dockerfile                          # la receta de la imagen: etapas api, web, enviador y pruebas
├── .dockerignore                       # lo que no entra a la imagen: .git, .env, node_modules, bin, obj, dist
├── docker-compose.yml                  # todo el proyecto: docker compose up --build
├── docker-compose.pruebas.yml          # las pruebas, sin .env
├── .env.example                        # todas las variables, con valores de ejemplo
├── AGENTS.md                           # contexto para el agente de código: cómo correr, probar y qué no tocar
├── scripts/datos-demo.sh              # datos de demostración, cargados por la API
├── backend/
│   ├── Inventario.slnx                 # solución .NET 10
│   ├── src/
│   │   ├── Inventario.Api/             # host: endpoints, Operaciones.cs, errores
│   │   ├── Inventario.Core.ControlAcceso/
│   │   ├── Inventario.Core.GestionPermisos/   # pieza 2: solicitudes y su máquina de estados
│   │   ├── Inventario.Core.Documentos/        # pieza 3: registros y almacén de los documentos
│   │   ├── Inventario.Core.ColaCorreos/       # cola de correos: reintentos con límite y consulta
│   │   ├── Inventario.Core.Notificaciones/    # pieza 4: bandeja interna, preferencias y aviso por correo
│   │   ├── Inventario.Core.Reportes/          # pieza 5: rango de fechas de los reportes
│   │   ├── Inventario.Core.Auditoria/         # pieza 6: historial de auditoría, su consulta y su trigger
│   │   ├── Inventario.Enviador/        # consola que entrega la cola
│   │   └── Inventario.Negocio/         # módulo de inventario: servicios, máquina de la orden y cotización con la API externa
│   └── tests/                          # pruebas xUnit (RD-12), sin la aplicación levantada
│       ├── Inventario.Core.ControlAcceso.Pruebas/
│       ├── Inventario.Core.GestionPermisos.Pruebas/
│       ├── Inventario.Core.Documentos.Pruebas/
│       ├── Inventario.Core.Notificaciones.Pruebas/
│       ├── Inventario.Core.ColaCorreos.Pruebas/
│       ├── Inventario.Core.Reportes.Pruebas/
│       ├── Inventario.Core.Auditoria.Pruebas/
│       ├── Inventario.Negocio.Pruebas/        # máquina de estados de la orden, servicios del negocio y cliente de la API
│       └── Inventario.Integracion.Pruebas/    # negocio + Gestión de permisos + Control de acceso reales
├── frontend/                           # React 19 + TypeScript + Vite; nginx.conf
└── docs/                               # máquina de estados, criterios, bitácoras, matriz de trazabilidad y ADRs (docs/adr/)
```

## Tecnologías

| Capa | Tecnología |
|---|---|
| Backend | C# / .NET 10 (LTS) — ASP.NET Core, Minimal APIs |
| ORM | Entity Framework Core 10 con Npgsql |
| Frontend | React 19 + TypeScript + Vite, servido por nginx |
| Base de datos | PostgreSQL 17 |
| Correo | MailKit; Mailpit para pruebas locales |
| API externa | ExchangeRate-API (tasas de cambio), con `HttpClient` |
| Entorno | Docker (un `Dockerfile` en etapas) y Docker Compose |

En la declaración de la semana 1 el stack decía .NET 9. Se cambió a **.NET 10**, la versión LTS actual: el soporte de .NET 9 termina el 10 de noviembre de 2026, antes de que acabe el cuatrimestre.

## Notas de diseño

Las decisiones que más pesan están registradas una por una, con su contexto y las alternativas que se descartaron, en [`docs/adr/`](docs/adr/README.md) (ADR-001 a 007). Esta lista es el resumen.

- **La lógica no vive en los endpoints (RD-02):** los endpoints solo traducen HTTP. Las reglas están en los servicios de cada pieza, que devuelven un resultado con un mensaje controlado.
- **Errores (RD-08):** toda respuesta de error es un ProblemDetails en español, sin trazas, rutas ni consultas.
- **Fechas (RD-11):** todas las piezas toman la hora de un único `TimeProvider` y la guardan en UTC (`timestamptz`). Todas las pantallas la muestran igual, en hora de Santo Domingo y con el formato de República Dominicana (`frontend/src/fechas.ts`), sin importar la zona del navegador.
- **Credenciales:** los tokens de sesión, de activación y de recuperación son 32 bytes aleatorios. En la base solo queda su SHA-256, así que leer las tablas no permite usarlos.
- **Dos máquinas de estados independientes (RF-NEG-09):** la de Gestión de permisos vive en el Core y la de la orden de compra en el módulo de negocio. No comparten código, y cambiar una no obliga a tocar la otra. Son dos suites de pruebas aparte.
- **El negocio pregunta, no lee (RD-01):** para saber si un usuario tiene aprobado `AjustarExistencia`, el negocio usa `IPermisosConcedidos` de Gestión de permisos, que responde sí o no. No lee sus tablas ni conoce los estados de una solicitud.
- **Concurrencia:** la orden de compra y el producto llevan un número de versión. Si dos personas reciben la misma orden o mueven la misma existencia a la vez, la segunda recibe un 409 y no se guarda nada a medias.
- **Documentos (RF-DOC):** el archivo se guarda con un nombre que genera la aplicación (un GUID), así que el nombre que manda el usuario nunca decide una ruta. La descarga sale siempre como adjunto y con `X-Content-Type-Options: nosniff`, para que un archivo subido no se abra dentro de la aplicación. Si el registro no se puede guardar, el archivo se borra: no quedan archivos sin dueño.
- **API externa:** el negocio define lo que necesita (`ITasasDeCambio`) y el cliente de ExchangeRate-API lo implementa. Así la operación se prueba con un doble, y el cliente con respuestas HTTP simuladas. Cualquier problema de la API es un `TipoFallo.NoDisponible` (503) con su mensaje, nunca una excepción.
- **Notificaciones (RF-NOT):** las piezas que avisan (Gestión de permisos y el negocio) solo conocen `INotificador`. Notificaciones guarda la notificación y encola el correo; nunca contacta el servidor SMTP, así que avisar no hace fallar la operación aunque el correo esté caído. El aviso se hace después de guardar la operación: si la operación se rechaza, no hay aviso.
- **Reportes (RF-REP):** cada reporte vive junto a sus datos (el de solicitudes en Gestión de permisos, el de compras en el negocio) y la pieza Reportes solo comparte el rango de fechas, así el Core no depende del negocio (RD-03). La orden de compra guarda quién la creó y cuándo se recibió; la migración llena `recibida_en` de las órdenes que ya estaban recibidas.
- **Auditoría (RF-AUD):** el registro se guarda en el mismo guardado que el cambio, porque cada pieza auditada mapea la tabla del historial en su propio contexto. La pieza de Auditoría no depende de ninguna otra y nadie puede modificar ni borrar el historial (ver [Auditoría](#decisiones-de-diseño)).
- **Un solo puerto:** nginx es la única entrada. Resuelve `api` y `mailpit` en cada petición con el DNS de Docker, así que si uno se detiene, lo demás sigue respondiendo.
- **Bitácoras con el agente:** [`docs/bitacora-asignacion-1.md`](docs/bitacora-asignacion-1.md), [`docs/bitacora-asignacion-2.md`](docs/bitacora-asignacion-2.md), [`docs/bitacora-asignacion-3.md`](docs/bitacora-asignacion-3.md) y [`docs/bitacora-asignacion-4.md`](docs/bitacora-asignacion-4.md).

## Historial de entregas

Cada entrega del curso tiene su etiqueta, y el README de esa etiqueta conserva completo lo que se entregó y cómo comprobarlo. De la más nueva a la más vieja:

| Etiqueta | Qué entró |
|---|---|
| `proyecto-final` | Ver [Estado: Proyecto final](#estado-proyecto-final). |
| [`asignacion-4`](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/tree/asignacion-4) | La **pieza 6, el historial de auditoría** (RF-AUD-01 a 07): aprobar y rechazar solicitudes, subir y eliminar documentos, cambiar el rol, desactivar y reactivar, y restablecer contraseñas dejan su registro en el mismo guardado que el cambio; nadie lo modifica ni lo borra; solo el Administrador lo consulta. La suite de la pieza (41) y 17 pruebas de eventos. Bitácora: [`docs/bitacora-asignacion-4.md`](docs/bitacora-asignacion-4.md). |
| [`asignacion-3`](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/tree/asignacion-3) | La auditoría de notificaciones, cola de correos y reportes, con **cuatro hallazgos** reproducidos ejecutando el proyecto, cada uno corregido en su propio commit con su [prueba de regresión](#pruebas-de-regresión-de-la-asignación-3): un destinatario inválido gastaba los 5 intentos, dos solicitudes iguales a la vez creaban dos, los reportes cortaban los días a las 00:00 UTC y dos cambios de preferencias a la vez daban 500. Bitácora: [`docs/bitacora-asignacion-3.md`](docs/bitacora-asignacion-3.md). |
| [`practica-5`](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/tree/practica-5) | **Notificaciones** (pieza 4), la **cola de correos completa** con reintentos y **Reportes** (pieza 5), delegados al agente con [`AGENTS.md`](AGENTS.md) y los [criterios](docs/criterios-notificaciones-reportes.md) escritos antes, en un commit propio. Pantallas `/notificaciones` y `/reportes`. 371 pruebas en total. |
| [`practica-4`](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/tree/practica-4) | El **Manejador de documentos** (pieza 3), todo el proyecto con **un solo comando** de Docker Compose, los datos en volúmenes que sobreviven a `docker compose down` y la **API externa** de tasas de cambio con su clave en `.env`. Pull request [#18](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/pull/18). |
| [`practica-3`](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/tree/practica-3) | El **módulo de negocio** (RF-NEG-02 a 06 y 09) con la máquina de estados de la orden de compra en un solo punto, el ajuste de existencia que depende de Gestión de permisos, la prueba de integración y **cuatro defectos plantados** ([detalle](#práctica-3-máquina-de-la-orden-de-compra-e-integración)). Pull request [#17](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/pull/17). |
| [`practica-2`](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/tree/practica-2) | La suite de Gestión de permisos ampliada a 63 pruebas y **seis defectos plantados (variante A)** ([detalle](#práctica-2-gestión-de-permisos-variante-a)). Pull request [#16](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/pull/16). |
| [`asignacion-2`](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/tree/asignacion-2) | **Gestión de permisos** (pieza 2, RF-GP-01 a 07) con su máquina de estados en un solo punto (RD-04) y su primera suite (45 pruebas). Bitácora: [`docs/bitacora-asignacion-2.md`](docs/bitacora-asignacion-2.md). Pull requests [#13](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/pull/13) y [#14](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/pull/14). |
| [`practica-1`](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/tree/practica-1) | **Control de acceso completo** (RF-CA-01 a 22), la cola mínima de correos y la estructura de la [máquina de estados del negocio](docs/maquina-de-estados.md). Un pull request por funcionalidad, del [#4](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/pull/4) al [#12](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/pull/12). |
| [`asignacion-1`](https://github.com/yojairoivan-sketch/Proyecto-Final-P3/tree/asignacion-1) | La base del repositorio (README con la declaración del proyecto, en commits atómicos) y la primera sesión con el agente de código, incluidos los pull requests al repositorio de la pareja. Bitácora: [`docs/bitacora-asignacion-1.md`](docs/bitacora-asignacion-1.md). |
