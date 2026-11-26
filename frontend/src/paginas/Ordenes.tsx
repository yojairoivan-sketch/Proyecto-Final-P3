import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Navigate } from 'react-router'
import { llamar, mensajeDe } from '../api'
import Aviso, { type EstadoAviso } from '../componentes/Aviso'
import {
  ACCION_HACIA,
  ESTADOS_ORDEN,
  cantidad,
  fecha,
  leerNumero,
  pesos,
  type Cotizacion,
  type EstadoOrden,
  type Orden,
  type Producto,
  type Proveedor,
} from '../negocio'
import { useSesion } from '../sesion'

const MONEDAS = ['USD', 'EUR', 'CAD', 'MXN', 'COP']

// Funcionalidades 3, 4 y 8: armar una orden de compra, llevarla por su ciclo y cotizarla en otra moneda.
// Los botones de cambio de estado son los que el servidor dice que este usuario puede usar (transicionesPosibles,
// calculadas por la máquina de estados). Si la condición no se cumple, el servidor lo explica y la orden no cambia.
export default function Ordenes() {
  const { usuario, cargando } = useSesion()
  const [ordenes, setOrdenes] = useState<Orden[]>([])
  const [filtro, setFiltro] = useState<EstadoOrden | ''>('')
  const [proveedores, setProveedores] = useState<Proveedor[]>([])
  const [productos, setProductos] = useState<Producto[]>([])
  const [proveedorId, setProveedorId] = useState('')
  const [elegida, setElegida] = useState<Orden | null>(null)
  const [linea, setLinea] = useState({ productoId: '', cantidad: '', costoUnitario: '' })
  const [moneda, setMoneda] = useState('USD')
  const [cotizacion, setCotizacion] = useState<Cotizacion | null>(null)
  const [aviso, setAviso] = useState<EstadoAviso | null>(null)

  const cargar = useCallback(async () => {
    try {
      setOrdenes(await llamar<Orden[]>('GET', `/ordenes${filtro ? `?estado=${filtro}` : ''}`))
    } catch (error) {
      setAviso({ tipo: 'error', texto: mensajeDe(error) })
    }
  }, [filtro])

  useEffect(() => {
    if (!usuario) return
    void cargar()
    void llamar<Proveedor[]>('GET', '/proveedores').then(setProveedores, () => setProveedores([]))
    void llamar<Producto[]>('GET', '/productos').then(setProductos, () => setProductos([]))
  }, [usuario, cargar])

  if (cargando) return <p>Cargando…</p>
  if (!usuario) return <Navigate to="/iniciar-sesion" replace />

  /** Muestra el mensaje del servidor y la orden como quedó. */
  async function ejecutar(accion: () => Promise<{ mensaje: string; orden: Orden }>) {
    setAviso(null)
    try {
      const r = await accion()
      setAviso({ tipo: 'exito', texto: r.mensaje })
      setElegida(r.orden)
    } catch (error) {
      setAviso({ tipo: 'error', texto: mensajeDe(error) })
      if (elegida) setElegida(await llamar<Orden>('GET', `/ordenes/${elegida.id}`).catch(() => elegida))
    }
    await cargar()
  }

  async function crear(e: FormEvent) {
    e.preventDefault()
    setCotizacion(null)
    await ejecutar(() => llamar('POST', '/ordenes', { proveedorId: proveedorId ? Number(proveedorId) : null }))
  }

  async function agregarLinea(e: FormEvent) {
    e.preventDefault()
    if (!elegida) return
    await ejecutar(() =>
      llamar('POST', `/ordenes/${elegida.id}/lineas`, {
        productoId: linea.productoId ? Number(linea.productoId) : null,
        cantidad: leerNumero(linea.cantidad),
        costoUnitario: leerNumero(linea.costoUnitario),
      }),
    )
    setLinea({ productoId: '', cantidad: '', costoUnitario: '' })
  }

  async function pasarA(hacia: EstadoOrden) {
    if (!elegida) return
    if (hacia === 'Cancelada' && !window.confirm(`¿Cancelar la orden ${elegida.id}? Cancelada es un estado final.`)) return
    setCotizacion(null)
    await ejecutar(() => llamar('POST', `/ordenes/${elegida.id}/estado`, { hacia }))
  }

  async function abrir(o: Orden) {
    setAviso(null)
    setCotizacion(null)
    setElegida(o)
  }

  async function cotizar() {
    if (!elegida) return
    setAviso(null)
    setCotizacion(null)
    try {
      const r = await llamar<{ mensaje: string; cotizacion: Cotizacion }>(
        'GET',
        `/ordenes/${elegida.id}/cotizacion?moneda=${encodeURIComponent(moneda)}`,
      )
      setCotizacion(r.cotizacion)
    } catch (error) {
      setAviso({ tipo: 'error', texto: mensajeDe(error) })
    }
  }

  return (
    <section>
      <h1>Órdenes de compra</h1>
      <Aviso aviso={aviso} />

      <h2>Nueva orden</h2>
      <form onSubmit={crear} className="en-linea">
        <label>
          Proveedor
          <select value={proveedorId} onChange={(e) => setProveedorId(e.target.value)}>
            <option value="">Elige un proveedor</option>
            {proveedores.map((p) => (
              <option key={p.id} value={p.id}>
                {p.nombre}
              </option>
            ))}
          </select>
        </label>
        <button type="submit">Crear en Borrador</button>
      </form>

      <h2>Órdenes</h2>
      <label className="casilla">
        Estado{' '}
        <select value={filtro} onChange={(e) => setFiltro(e.target.value as EstadoOrden | '')}>
          <option value="">Todos</option>
          {ESTADOS_ORDEN.map((estado) => (
            <option key={estado} value={estado}>
              {estado}
            </option>
          ))}
        </select>
      </label>
      {ordenes.length === 0 ? (
        <p>No hay órdenes{filtro ? ` en ${filtro}` : ''}.</p>
      ) : (
        <div className="tabla">
          <table>
            <thead>
              <tr>
                <th>#</th>
                <th>Proveedor</th>
                <th>Estado</th>
                <th>Líneas</th>
                <th>Total</th>
                <th>Actualizada</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {ordenes.map((o) => (
                <tr key={o.id} className={elegida?.id === o.id ? 'elegida' : undefined}>
                  <td>{o.id}</td>
                  <td>{o.proveedorNombre}</td>
                  <td>
                    <span className={`etiqueta estado-${o.estado.toLowerCase()}`}>{o.estado}</span>
                  </td>
                  <td>{o.lineas.length}</td>
                  <td>{pesos(o.total)}</td>
                  <td>{fecha(o.actualizadaEn)}</td>
                  <td>
                    <button className="secundario" onClick={() => abrir(o)}>
                      Abrir
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {elegida && (
        <div className="panel">
          <h2>
            Orden {elegida.id} · {elegida.proveedorNombre}{' '}
            <span className={`etiqueta estado-${elegida.estado.toLowerCase()}`}>{elegida.estado}</span>
          </h2>
          <p className="nota">
            Creada el {fecha(elegida.creadaEn)}
            {elegida.recibidaEn && ` · recibida el ${fecha(elegida.recibidaEn)}`}
          </p>

          {elegida.lineas.length === 0 ? (
            <p>La orden no tiene productos todavía.</p>
          ) : (
            <div className="tabla">
              <table>
                <thead>
                  <tr>
                    <th>Producto</th>
                    <th>Cantidad</th>
                    <th>Costo unitario</th>
                    <th>Subtotal</th>
                  </tr>
                </thead>
                <tbody>
                  {elegida.lineas.map((l) => (
                    <tr key={l.id}>
                      <td>
                        {l.productoNombre} <span className="nota">({l.sku})</span>
                      </td>
                      <td>{cantidad(l.cantidad)}</td>
                      <td>{pesos(l.costoUnitario)}</td>
                      <td>{pesos(l.subtotal)}</td>
                    </tr>
                  ))}
                  <tr>
                    <td colSpan={3}>
                      <strong>Total</strong>
                    </td>
                    <td>
                      <strong>{pesos(elegida.total)}</strong>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          )}

          {elegida.estado === 'Borrador' && (
            <form onSubmit={agregarLinea} className="en-linea">
              <label>
                Producto
                <select value={linea.productoId} onChange={(e) => setLinea({ ...linea, productoId: e.target.value })}>
                  <option value="">Elige un producto</option>
                  {productos.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.nombre} ({p.sku})
                    </option>
                  ))}
                </select>
              </label>
              <label>
                Cantidad
                <input
                  inputMode="decimal"
                  value={linea.cantidad}
                  onChange={(e) => setLinea({ ...linea, cantidad: e.target.value })}
                />
              </label>
              <label>
                Costo unitario (DOP)
                <input
                  inputMode="decimal"
                  value={linea.costoUnitario}
                  onChange={(e) => setLinea({ ...linea, costoUnitario: e.target.value })}
                />
              </label>
              <button type="submit">Agregar</button>
            </form>
          )}

          <h3>Cambiar de estado</h3>
          {elegida.transicionesPosibles.length === 0 ? (
            <p className="nota">
              {elegida.estado === 'Recibida' || elegida.estado === 'Cancelada'
                ? `${elegida.estado} es un estado final: la orden ya no cambia.`
                : 'Tu rol no puede cambiar esta orden de estado.'}
            </p>
          ) : (
            <div className="acciones">
              {elegida.transicionesPosibles.map((hacia) => (
                <button
                  key={hacia}
                  className={hacia === 'Cancelada' ? 'secundario' : undefined}
                  onClick={() => pasarA(hacia)}
                >
                  {ACCION_HACIA[hacia]}
                </button>
              ))}
            </div>
          )}

          <h3>Cotizar en otra moneda</h3>
          <div className="acciones">
            <select value={moneda} onChange={(e) => setMoneda(e.target.value)} aria-label="Moneda">
              {MONEDAS.map((m) => (
                <option key={m}>{m}</option>
              ))}
            </select>
            <button className="secundario" onClick={cotizar}>
              Cotizar
            </button>
          </div>
          {cotizacion && (
            <p>
              {pesos(cotizacion.total)} = <strong>{`${cantidad(cotizacion.totalConvertido)} ${cotizacion.moneda}`}</strong>{' '}
              <span className="nota">
                (1 DOP = {cotizacion.tasa} {cotizacion.moneda}, tasa de {cotizacion.fuente} del{' '}
                {fecha(cotizacion.tasaActualizadaEn)})
              </span>
            </p>
          )}
        </div>
      )}
    </section>
  )
}
