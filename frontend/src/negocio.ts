// Tipos de lo que devuelve la API del módulo de negocio, y cómo se muestran números y fechas.
// Ninguna regla vive aquí: qué se puede hacer con cada cosa lo decide el servidor.

export interface Proveedor {
  id: number
  nombre: string
  telefono: string | null
  correo: string | null
  creadoEn: string
}

export interface Producto {
  id: number
  nombre: string
  sku: string
  unidadMedida: string
  puntoReorden: number
  existencia: number
  stockBajo: boolean
  creadoEn: string
}

export interface Movimiento {
  id: number
  productoId: number
  tipo: 'Entrada' | 'Salida' | 'Ajuste'
  cantidad: number
  existenciaResultante: number
  motivo: string
  ordenDeCompraId: number | null
  usuarioId: number
  usuarioNombre: string
  registradoEn: string
}

export type EstadoOrden = 'Borrador' | 'Enviada' | 'Recibida' | 'Cancelada'

export const ESTADOS_ORDEN: EstadoOrden[] = ['Borrador', 'Enviada', 'Recibida', 'Cancelada']

export interface LineaOrden {
  id: number
  productoId: number
  productoNombre: string
  sku: string
  cantidad: number
  costoUnitario: number
  subtotal: number
}

export interface Orden {
  id: number
  proveedorId: number
  proveedorNombre: string
  estado: EstadoOrden
  creadaEn: string
  actualizadaEn: string
  lineas: LineaOrden[]
  total: number
  recibidaEn: string | null
  /** Los estados a los que el usuario de la sesión puede llevar la orden, según la máquina de estados del servidor. */
  transicionesPosibles: EstadoOrden[]
}

export interface Cotizacion {
  ordenId: number
  proveedor: string
  estado: EstadoOrden
  monedaOrden: string
  total: number
  moneda: string
  tasa: number
  totalConvertido: number
  tasaActualizadaEn: string
  fuente: string
}

/** Cómo se llama cada transición en un botón: el estado al que lleva la orden. */
export const ACCION_HACIA: Record<EstadoOrden, string> = {
  Borrador: 'Volver a Borrador',
  Enviada: 'Enviar al proveedor',
  Recibida: 'Marcar como recibida',
  Cancelada: 'Cancelar la orden',
}

const numero = new Intl.NumberFormat('es-DO', { maximumFractionDigits: 2 })
const dinero = new Intl.NumberFormat('es-DO', { minimumFractionDigits: 2, maximumFractionDigits: 2 })

export function cantidad(valor: number) {
  return numero.format(valor)
}

export function pesos(valor: number) {
  return `${dinero.format(valor)} DOP`
}

export function fecha(valor: string | null) {
  return valor ? new Date(valor).toLocaleString() : '—'
}

/** Un número escrito en un campo, o null si está vacío (el servidor dice qué falta). Acepta coma decimal. */
export function leerNumero(texto: string): number | null {
  const limpio = texto.trim().replace(',', '.')
  if (!limpio) return null
  const valor = Number(limpio)
  return Number.isFinite(valor) ? valor : null
}
