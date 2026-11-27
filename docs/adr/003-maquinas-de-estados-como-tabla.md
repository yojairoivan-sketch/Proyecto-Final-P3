# ADR-003: Las máquinas de estados son una tabla en un solo archivo

**Estado:** aceptada (orden de compra en la Práctica 1, 2026-10-03; solicitud de permiso en la Asignación 2, 2026-10-19).

## Contexto

RD-04: «agregar una transición nueva se hace modificando un único componente; no hay validaciones de estado repetidas en
varios lugares». Hay dos máquinas independientes (RF-NEG-09): la de Gestión de permisos, igual para todos, y la de la orden de
compra del negocio. Las dos se prueban con la regla del mutante (Prácticas 2 y 3).

## Decisión

Cada máquina es una **tabla de datos** en un archivo: `Inventario.Core.GestionPermisos/Solicitudes/TransicionesSolicitud.cs` y
`Inventario.Negocio/Ordenes/TransicionesOrdenCompra.cs`. Cada fila dice desde, hacia, quién la ejecuta, la condición
(`Validar`) y el efecto (`AlAplicar` o `Registrar`; por ejemplo, recibir la orden suma la existencia). Lo que no está en la
tabla está prohibido; las prohibidas explícitas de la orden están en su propia lista solo para explicar el rechazo. Los
estados terminales se calculan: son los que no tienen ninguna transición saliente. Desde el proyecto final, la vista de una
orden trae `transicionesPosibles`, calculadas de la misma tabla, para que la pantalla no copie las reglas.

## Alternativas descartadas

- **Un `switch` o `if` por estado en el servicio.** Es lo habitual, pero la regla queda mezclada con el guardado y es fácil
  repetir una validación de estado en otro método.
- **El patrón State (una clase por estado).** Reparte las transiciones en varias clases: agregar una toca más de un archivo.

## Consecuencias

- \+ Agregar una transición es agregar una línea; las pruebas comparan la tabla con la del documento escrita a mano, así que
  una transición de más la detectan (los defectos plantados de las Prácticas 2 y 3).
- \+ `docs/maquina-de-estados.md` y la tabla del código se leen igual.
- − Una condición compleja queda como una función dentro de la tabla; si crecieran mucho, habría que sacarlas a métodos.
