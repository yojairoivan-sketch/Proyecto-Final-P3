# ADR-006: Las fechas se guardan en UTC y los días son de Santo Domingo

**Estado:** aceptada (reloj único en la Asignación 2, 2026-10-19; días del negocio en la Asignación 3, 2026-11-21).

## Contexto

RD-11: «dos registros creados en el mismo instante por piezas distintas muestran la misma hora». RF-REP-05 y RF-AUD-07 filtran
por rango de **días**. En la Asignación 3 apareció el hallazgo 3: los reportes cortaban los días a las 00:00 UTC, que en Santo
Domingo son las 20:00 del día anterior, así que una compra de la noche contaba en el día siguiente.

## Decisión

- **Instantes:** la API registra un solo `TimeProvider`, `RelojDelSistema`, que da la hora UTC cortada a microsegundos (la
  precisión de `timestamptz`). Así lo que devuelve una operación es exactamente lo que queda guardado, y el `fechaHora` de un
  registro de auditoría es el mismo instante que el cambio. Todo se guarda como `timestamptz` en UTC.
- **Días:** un día que el usuario escribe o lee (`desde`, `hasta`, «hoy» en una pantalla) es del calendario del negocio, Santo
  Domingo, UTC−4 todo el año. La conversión vive en un solo lugar, `Inventario.Core.Reportes/RangoFechas.cs`, con el desfase
  como constante; los dos días del rango se incluyen completos.

## Alternativas descartadas

- **`DateTime.Now` o la zona del servidor.** El contenedor corre en UTC; los reportes y el historial cortarían mal los días.
- **`TimeZoneInfo` con «America/Santo_Domingo».** Depende de que la imagen tenga tzdata, y República Dominicana no cambia de
  hora: una constante es más simple y no falla.
- **Guardar la hora local.** Comparar y ordenar fechas de varias piezas se volvería ambiguo.

## Consecuencias

- \+ Las pruebas controlan el tiempo con `FakeTimeProvider`.
- \+ «El último día del mes después de las 20:00» es un caso de prueba conocido (está en `AGENTS.md`).
- − Si el negocio operara en otra zona, habría que cambiar la constante (y tendría que ser configurable).
