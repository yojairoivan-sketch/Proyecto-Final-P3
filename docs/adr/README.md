# Decisiones de arquitectura (ADR)

Cada archivo registra **una** decisión de diseño: el contexto, lo que se decidió, las alternativas que se descartaron y las
consecuencias que se aceptan. No se editan: si una decisión cambia, se escribe un ADR nuevo que reemplaza al anterior.
La fecha es la de la entrega en la que se tomó la decisión; el ADR se escribió en el proyecto final para dejarla por escrito.

| # | Decisión | Desde | Requisitos |
|---|---|---|---|
| [001](001-una-pieza-un-proyecto-un-esquema.md) | Cada pieza del Core es un proyecto con su DbContext y su esquema | Práctica 1 | RD-01, RD-03 |
| [002](002-roles-en-un-solo-lugar.md) | La exigencia de rol vive solo en `Operaciones.cs` | Práctica 1 | RF-CA-05, RD-06 |
| [003](003-maquinas-de-estados-como-tabla.md) | Las máquinas de estados son una tabla en un solo archivo | Práctica 1 y Asignación 2 | RD-04, RF-GP-06, RF-NEG-03 a 05 |
| [004](004-cola-de-correos-en-la-base.md) | La cola de correos vive en la base y la entrega un proceso aparte | Práctica 1 | RF-NOT-08 a 13 |
| [005](005-auditoria-en-el-mismo-guardado.md) | El registro de auditoría se escribe en el mismo guardado que el cambio, y es inmutable en tres capas | Asignación 4 | RF-AUD-01 a 07, RD-03 |
| [006](006-fechas-en-utc-dias-de-santo-domingo.md) | Las fechas se guardan en UTC y los días son de Santo Domingo | Asignación 2 y Asignación 3 | RD-11, RF-REP-05 |
| [007](007-permisos-leidos-en-cada-peticion.md) | Los permisos aprobados se leen en cada petición | Asignación 2 | RF-GP-05 |
