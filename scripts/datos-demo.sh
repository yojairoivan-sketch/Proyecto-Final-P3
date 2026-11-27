#!/usr/bin/env bash
# Datos de demostración: proveedores, productos, órdenes de compra en sus cuatro estados, salidas, un ajuste, dos usuarios
# Estándar y una solicitud de permiso pendiente. Usa SOLO la API, con las mismas reglas que la aplicación: no escribe en la
# base. Las cuentas se activan con el enlace que llega a Mailpit, como haría una persona.
#
# Uso, en Git Bash y con la aplicación levantada (docker compose up -d):
#   bash scripts/datos-demo.sh
# Si cambiaste el Administrador o el puerto en .env, pásalos:
#   ADMIN_CORREO=... ADMIN_CONTRASENA=... BASE=http://localhost:8080 bash scripts/datos-demo.sh
# Se puede correr dos veces: si los datos ya están, lo dice y no toca nada.
set -euo pipefail

BASE=${BASE:-http://localhost:8080}
API=$BASE/api
CORREO=$BASE/correo
ADMIN_CORREO=${ADMIN_CORREO:-admin@inventario.local}
ADMIN_CONTRASENA=${ADMIN_CONTRASENA:-Admin12345}
CLAVE_DEMO=demo1234 # contraseña de las cuentas de demostración (8 caracteres, letras y números)

TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT

# pedir <método> <ruta> [<json>] [<token>]: imprime el cuerpo de la respuesta; si no es 2xx, dice qué falló y sale.
# Sin <token> usa el del Administrador; con "" no manda sesión. El JSON va desde un archivo UTF-8, así las tildes llegan bien.
pedir() {
  local metodo=$1 ruta=$2 cuerpo=${3:-} token=${4-$TOKEN_ADMIN} estado
  local args=(-s -o "$TMP/respuesta" -w '%{http_code}' -X "$metodo" "$API$ruta")
  [ -n "$token" ] && args+=(-H "Authorization: Bearer $token")
  if [ -n "$cuerpo" ]; then
    printf '%s' "$cuerpo" > "$TMP/cuerpo"
    args+=(-H 'Content-Type: application/json' --data-binary "@$TMP/cuerpo")
  fi
  estado=$(curl "${args[@]}")
  if [ "${estado:0:1}" != 2 ]; then
    echo "Falló $metodo $ruta (HTTP $estado): $(cat "$TMP/respuesta")" >&2
    exit 1
  fi
  cat "$TMP/respuesta"
}

# Con pipefail, un grep sin coincidencias haría fallar la tubería y set -e cortaría el script sin decir nada: «|| true».
id_de() { { grep -o '"id":[0-9]*' || true; } | head -1 | cut -d: -f2; }
mensaje_de() { { grep -o '"mensaje":"[^"]*"' || true; } | head -1 | cut -d'"' -f4; }

iniciar_sesion() { # iniciar_sesion <correo> <contraseña> -> token
  pedir POST /acceso/sesion "{\"correo\":\"$1\",\"contrasena\":\"$2\"}" "" | sed -nE 's/.*"token":"([^"]+)".*/\1/p'
}

cuenta() { # cuenta <nombre> <correo>: registra la cuenta y la activa con el enlace que llega a Mailpit
  printf '%s' "{\"nombre\":\"$1\",\"correo\":\"$2\",\"contrasena\":\"$CLAVE_DEMO\"}" > "$TMP/cuerpo"
  local estado id="" token
  estado=$(curl -s -o "$TMP/respuesta" -w '%{http_code}' "$API/acceso/registro" -H 'Content-Type: application/json' --data-binary "@$TMP/cuerpo")
  if [ "$estado" = 409 ]; then
    echo "  ya existía: $1 <$2> (de una corrida anterior)"
    return
  fi
  [ "${estado:0:1}" = 2 ] || { echo "Falló el registro de $2 (HTTP $estado): $(cat "$TMP/respuesta")" >&2; exit 1; }
  for _ in $(seq 90); do
    id=$(curl -s "$CORREO/api/v1/search?query=to:$2" | { grep -o '"ID":"[^"]*"' || true; } | head -1 | cut -d'"' -f4)
    [ -n "$id" ] && break
    sleep 1
  done
  [ -n "$id" ] || { echo "No llegó a Mailpit el correo de activación de $2 (¿corre el servicio enviador?)." >&2; exit 1; }
  token=$(curl -s "$CORREO/view/$id.txt" | { grep -o 'token=[A-Za-z0-9_-]*' || true; } | head -1 | cut -d= -f2)
  pedir POST /acceso/activar "{\"token\":\"$token\"}" "" > /dev/null
  echo "  cuenta activa: $1 <$2>"
}

proveedor() { pedir POST /proveedores "{\"nombre\":\"$1\",\"telefono\":\"$2\",\"correo\":\"$3\"}" | id_de; }
producto() { pedir POST /productos "{\"nombre\":\"$1\",\"sku\":\"$2\",\"unidadMedida\":\"$3\",\"puntoReorden\":$4}" | id_de; }
orden() { pedir POST /ordenes "{\"proveedorId\":$1}" "${2:-$TOKEN_ADMIN}" | id_de; }
linea() { pedir POST "/ordenes/$1/lineas" "{\"productoId\":$2,\"cantidad\":$3,\"costoUnitario\":$4}" "${5:-$TOKEN_ADMIN}" > /dev/null; }
estado() { echo "  orden $1: $(pedir POST "/ordenes/$1/estado" "{\"hacia\":\"$2\"}" "${3:-$TOKEN_ADMIN}" | mensaje_de)"; }
salida() { echo "  $(pedir POST "/productos/$1/salidas" "{\"cantidad\":$2,\"motivo\":\"$3\"}" "$4" | mensaje_de)"; }

[ "$(curl -s -o /dev/null -w '%{http_code}' "$API/salud")" = 200 ] \
  || { echo "La API no responde en $API. Levanta la aplicación con: docker compose up -d" >&2; exit 1; }

TOKEN_ADMIN=$(iniciar_sesion "$ADMIN_CORREO" "$ADMIN_CONTRASENA")
[ -n "$TOKEN_ADMIN" ] || { echo "No se pudo iniciar sesión como $ADMIN_CORREO." >&2; exit 1; }

# La última cosa que crea es la solicitud de Marta. Si está, los datos están completos; si solo están los productos,
# una corrida anterior se cortó a la mitad.
# Primero se guarda la respuesta y después se busca: con pipefail, «curl | grep -q» puede fallar aunque encuentre
# (grep cierra la tubería y curl termina con SIGPIPE).
productos=$(pedir GET /productos)
if grep -q '"sku":"ARR-10"' <<< "$productos"; then
  marta=$(curl -s "$API/acceso/sesion" -H 'Content-Type: application/json' \
    -d "{\"correo\":\"marta@ejemplo.com\",\"contrasena\":\"$CLAVE_DEMO\"}" | sed -nE 's/.*"token":"([^"]+)".*/\1/p')
  mias=$([ -n "$marta" ] && curl -s "$API/solicitudes/mias" -H "Authorization: Bearer $marta" || true)
  if grep -q '"permiso":"AjustarExistencia"' <<< "$mias"; then
    echo "Los datos de demostración ya están cargados. No se cambió nada."
    exit 0
  fi
  echo "Hay datos de una corrida anterior que no terminó. Empieza con una base vacía y vuelve a correrlo:" >&2
  echo "  docker compose down -v && docker compose up -d" >&2
  exit 1
fi

echo "== Usuarios Estándar"
cuenta "Marta Gómez" marta@ejemplo.com
cuenta "Julio Díaz" julio@ejemplo.com
TOKEN_MARTA=$(iniciar_sesion marta@ejemplo.com "$CLAVE_DEMO")
TOKEN_JULIO=$(iniciar_sesion julio@ejemplo.com "$CLAVE_DEMO")

echo "== Proveedores"
CARIBE=$(proveedor "Distribuidora Caribe" "809-555-0101" "ventas@caribe.example")
MOLINOS=$(proveedor "Molinos del Norte" "809-555-0102" "pedidos@molinos.example")
CIBAO=$(proveedor "Aceites del Cibao" "809-555-0103" "ventas@aceitescibao.example")
echo "  3 proveedores"

echo "== Productos (nombre, SKU, unidad, punto de reorden)"
ARROZ=$(producto "Arroz selecto 10 lb" ARR-10 saco 20)
HABICHUELAS=$(producto "Habichuelas rojas 1 lb" HAB-1 unidad 30)
ACEITE=$(producto "Aceite vegetal 1 gal" ACE-1 galón 12)
AZUCAR=$(producto "Azúcar crema 5 lb" AZU-5 funda 15)
SAL=$(producto "Sal yodada 1 lb" SAL-1 paquete 10)
CAFE=$(producto "Café molido 1 lb" CAF-1 paquete 10)
LECHE=$(producto "Leche evaporada" LEC-1 lata 24)
ESPAGUETIS=$(producto "Espaguetis 1 lb" ESP-1 paquete 20)
echo "  8 productos, todos con existencia 0"

echo "== Órdenes de compra"
# Recibida: entra la mercancía. Marta (Estándar) la recibe: recibir es de cualquier rol, enviar solo del Administrador.
O1=$(orden "$CARIBE")
linea "$O1" "$ARROZ" 40 850; linea "$O1" "$ACEITE" 20 410.50; linea "$O1" "$AZUCAR" 30 275
estado "$O1" Enviada; estado "$O1" Recibida "$TOKEN_MARTA"
O2=$(orden "$MOLINOS")
linea "$O2" "$HABICHUELAS" 60 62; linea "$O2" "$ESPAGUETIS" 40 48; linea "$O2" "$SAL" 25 18
estado "$O2" Enviada; estado "$O2" Recibida
# Enviada: el proveedor la tiene; se puede recibir en la demo.
O3=$(orden "$CIBAO")
linea "$O3" "$ACEITE" 24 405
estado "$O3" Enviada
# Borrador: la arma Marta; solo un Administrador puede enviarla.
O4=$(orden "$CARIBE" "$TOKEN_MARTA")
linea "$O4" "$CAFE" 30 235 "$TOKEN_MARTA"; linea "$O4" "$LECHE" 48 58 "$TOKEN_MARTA"
echo "  orden $O4: en Borrador (la armó Marta)"
# Cancelada: un estado final.
O5=$(orden "$MOLINOS")
linea "$O5" "$ARROZ" 10 860
estado "$O5" Cancelada

echo "== Salidas (ventas del día)"
salida "$ARROZ" 12 "Venta" "$TOKEN_MARTA"
salida "$HABICHUELAS" 15 "Venta" "$TOKEN_MARTA"
salida "$ACEITE" 10 "Venta" "$TOKEN_MARTA"      # 20 → 10, por debajo de 12: aviso de stock bajo
salida "$AZUCAR" 8 "Venta" "$TOKEN_JULIO"
salida "$ESPAGUETIS" 25 "Venta" "$TOKEN_JULIO"  # 40 → 15, por debajo de 20: aviso de stock bajo

echo "== Ajuste por conteo físico (Administrador)"
echo "  $(pedir POST "/productos/$SAL/ajuste" '{"existenciaContada":24,"motivo":"Conteo físico: una funda rota"}' | mensaje_de)"

echo "== Solicitud de permiso pendiente"
SOL=$(pedir POST /solicitudes '{"permiso":"AjustarExistencia","justificacion":"Hago el conteo físico de los viernes"}' "$TOKEN_MARTA" | id_de)
echo "  Marta pidió AjustarExistencia (solicitud $SOL, Pendiente: la aprueba un Administrador en /permisos)"

cat <<RESUMEN

Listo. Abre $BASE y entra con:
  Administrador: $ADMIN_CORREO / $ADMIN_CONTRASENA
  Estándar:      marta@ejemplo.com / $CLAVE_DEMO   y   julio@ejemplo.com / $CLAVE_DEMO
Qué hay: órdenes en los cuatro estados ($O1 y $O2 Recibidas, $O3 Enviada, $O4 Borrador, $O5 Cancelada); aceite y
espaguetis por debajo de su punto de reorden (los Administradores tienen el aviso); café y leche sin existencia todavía;
la solicitud $SOL de Marta esperando aprobación; y en /auditoria los cambios de estado y el ajuste de la sal.
RESUMEN
