# ADR-002: La exigencia de rol vive solo en `Operaciones.cs`

**Estado:** aceptada (Práctica 1, 2026-10-03).

## Contexto

RF-CA-05 pide que «exista un punto del código donde se pueda leer la exigencia de rol de cada operación», y la rúbrica de la
Práctica 1 penalizaba la exigencia de rol repetida en varios lugares. RD-06 exige que el rechazo ocurra también con una
petición armada a mano, sin pasar por la interfaz.

## Decisión

`backend/src/Inventario.Api/Acceso/Operaciones.cs` declara cada operación con los roles que la ejecutan. Todo endpoint lleva
`.Requiere(Operaciones.X)` y la API **no arranca** si un endpoint no la declara (`ExigenciaDeRol.cs`). Los servicios del Core no
repiten comprobaciones de rol. La tabla vive en el host, no en Control de acceso, para que el Core no conozca las operaciones
del negocio (RD-03).

Cuando una regla depende de algo más que el rol (por ejemplo, ajustar la existencia: Administrador o un Estándar con el
permiso aprobado; o qué rol hace cada transición de la orden), `Operaciones.cs` solo exige la sesión y la regla vive en un solo
lugar del servicio o de la máquina de estados.

## Alternativas descartadas

- **Atributos de autorización en cada endpoint** (`[Authorize(Roles = …)]`). Funciona, pero la exigencia queda repartida
  en muchos archivos y no hay un punto donde leerla entera.
- **Comprobar el rol dentro de cada servicio.** Duplica la regla (endpoint y servicio) y acopla el Core a los nombres de
  operaciones del negocio.

## Consecuencias

- \+ Toda la tabla de permisos se lee en un archivo, y olvidar declarar un endpoint hace fallar el arranque, no la seguridad.
- \+ El 403 dice la operación, el rol exigido y el rol del usuario.
- − Las reglas que no son solo de rol se delegan a otro lugar; el comentario de `Operaciones.cs` dice dónde está cada una.
