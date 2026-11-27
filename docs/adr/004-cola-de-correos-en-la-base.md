# ADR-004: La cola de correos vive en la base y la entrega un proceso aparte

**Estado:** aceptada (Práctica 1, 2026-10-03; reintentos y estado Fallido en la Práctica 5, 2026-11-20).

## Contexto

RF-NOT-08: «la operación de negocio termina correctamente aunque el servidor de correo no responda». RF-NOT-09: un proceso
independiente envía los pendientes. RF-NOT-10 a 13: reintentos limitados, estado Fallido, consulta por el Administrador,
nada se envía dos veces y las credenciales SMTP salen de variables de entorno.

## Decisión

Encolar es guardar una fila en `cola_correos.correos_en_cola` (`IColaCorreos.EncolarAsync`), en la misma operación que el
cambio. El servicio `enviador` de compose (`Inventario.Enviador`) toma los pendientes cada 5 segundos y los entrega por SMTP.
Cada correo se toma con `FOR UPDATE SKIP LOCKED` dentro de su transacción, así dos procesadores nunca toman el mismo y uno ya
Enviado no vuelve a salir. Un fallo se reintenta hasta `COLA_MAX_INTENTOS` (5) y después queda Fallido con su último error;
un destinatario que nunca va a funcionar queda Fallido enseguida (hallazgo 1 de la Asignación 3).

## Alternativas descartadas

- **Enviar dentro de la operación.** Si el servidor SMTP no responde, el registro o la recuperación fallarían (RF-NOT-08).
- **Un `Task` en segundo plano dentro de la API.** Se pierde lo pendiente si la API se reinicia, y no es un proceso
  independiente (RF-NOT-09).
- **Un broker de mensajes (RabbitMQ).** Otro contenedor y otra tecnología para un volumen de correos pequeño; la base ya
  persiste y da la consulta del Administrador sin más piezas.

## Consecuencias

- \+ Reintentos, trazabilidad (estado, intentos, fechas, último error) y la consulta `GET /api/cola-correos` salen de la tabla.
- \+ Con Mailpit apagado, la aplicación sigue funcionando y los correos esperan.
- − El procesador usa SQL propio de PostgreSQL, así que no se prueba con SQLite: se comprueba con la aplicación (README,
  secciones 6 y «Cómo provocar un fallo de envío»).
