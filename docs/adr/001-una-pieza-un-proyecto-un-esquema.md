# ADR-001: Cada pieza del Core es un proyecto con su DbContext y su esquema

**Estado:** aceptada (Práctica 1, 2026-10-03; Auditoría se sumó en la Asignación 4).

## Contexto

El Core tiene seis piezas con una responsabilidad cada una (RD-01), y el Core no puede depender del módulo de negocio
(RD-03): «si eliminas el módulo de negocio, el Core sigue construyéndose y ejecutándose». El diseño de componentes de la
semana 2 dice además que una pieza no lee las tablas de otra: pregunta por su interfaz.

## Decisión

Cada pieza es un proyecto .NET propio (`Inventario.Core.ControlAcceso`, `…GestionPermisos`, `…ColaCorreos`,
`…Notificaciones`, `…Reportes`, `…Documentos`, `…Auditoria`) y el negocio es otro (`Inventario.Negocio`). Cada una tiene su
`DbContext`, su esquema de PostgreSQL y su tabla de migraciones en ese esquema. Las piezas se hablan solo por interfaces
(`IUsuarioActual`, `INotificador`, `IPermisosConcedidos`, `IDirectorioUsuarios`…). Lo que el Core necesita saber del negocio
(qué permisos se pueden pedir, qué entidades acepta el filtro de auditoría) se lo pasa el host al arrancar.

## Alternativas descartadas

- **Un solo proyecto con carpetas.** Más simple, pero nada impide que una carpeta use las clases de otra: la frontera sería
  una convención y RD-03 no se podría comprobar compilando.
- **Un solo DbContext para todo.** Cualquier pieza podría consultar las tablas de otra con un `Include` y dos piezas con
  tablas compartidas serían, en la práctica, una sola (diapositiva 5 del diseño de componentes).

## Consecuencias

- \+ La dirección de las dependencias la comprueba el compilador: ningún `.csproj` del Core referencia a `Inventario.Negocio`.
- \+ Cada pieza se prueba sola con SQLite en memoria y dobles de las interfaces de las demás (RD-12).
- − No hay transacciones entre piezas. Donde hace falta, se diseña para tolerarlo (ver ADR-007: aprobar y aplicar un permiso).
- − Más proyectos y más migraciones que mantener. La única tabla compartida es `auditoria.historial`, y solo para agregar
  filas (ADR-005).
