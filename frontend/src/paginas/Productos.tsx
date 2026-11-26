import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link, Navigate } from 'react-router'
import { ErrorApi, llamar, mensajeDe, type Mensaje } from '../api'
import Aviso, { type EstadoAviso } from '../componentes/Aviso'
import { cantidad, fecha, leerNumero, type Movimiento, type Producto } from '../negocio'
import { useSesion } from '../sesion'

// Funcionalidades 2, 5, 6 y 7: el catálogo con su existencia, las salidas, el ajuste por conteo físico y la alerta
// de stock bajo. Quién puede ajustar (un Administrador, o un Estándar con el permiso aprobado) lo decide el servidor.
export default function Productos() {
  const { usuario, cargando } = useSesion()
  const [productos, setProductos] = useState<Producto[]>([])
  const [soloStockBajo, setSoloStockBajo] = useState(false)
  const [nuevo, setNuevo] = useState({ nombre: '', sku: '', unidadMedida: '', puntoReorden: '' })
  const [elegido, setElegido] = useState<Producto | null>(null)
  const [movimientos, setMovimientos] = useState<Movimiento[]>([])
  const [salida, setSalida] = useState({ cantidad: '', motivo: '' })
  const [ajuste, setAjuste] = useState({ existenciaContada: '', motivo: '' })
  const [aviso, setAviso] = useState<EstadoAviso | null>(null)
  const [pedirPermiso, setPedirPermiso] = useState(false)
  const esAdministrador = usuario?.rol === 'Administrador'

  const cargar = useCallback(async () => {
    try {
      const lista = await llamar<Producto[]>('GET', soloStockBajo ? '/productos/stock-bajo' : '/productos')
      setProductos(lista)
      // El producto abierto se actualiza con su existencia nueva.
      setElegido((actual) => (actual ? (lista.find((p) => p.id === actual.id) ?? actual) : null))
    } catch (error) {
      setAviso({ tipo: 'error', texto: mensajeDe(error) })
    }
  }, [soloStockBajo])

  const cargarMovimientos = useCallback(async (productoId: number) => {
    try {
      setMovimientos(await llamar<Movimiento[]>('GET', `/productos/${productoId}/movimientos`))
    } catch (error) {
      setAviso({ tipo: 'error', texto: mensajeDe(error) })
    }
  }, [])

  useEffect(() => {
    if (usuario) void cargar()
  }, [usuario, cargar])

  if (cargando) return <p>Cargando…</p>
  if (!usuario) return <Navigate to="/iniciar-sesion" replace />

  async function registrar(e: FormEvent) {
    e.preventDefault()
    setAviso(null)
    try {
      const r = await llamar<Mensaje>('POST', '/productos', {
        nombre: nuevo.nombre,
        sku: nuevo.sku,
        unidadMedida: nuevo.unidadMedida,
        puntoReorden: leerNumero(nuevo.puntoReorden),
      })
      setAviso({ tipo: 'exito', texto: r.mensaje })
      setNuevo({ nombre: '', sku: '', unidadMedida: '', puntoReorden: '' })
    } catch (error) {
      setAviso({ tipo: 'error', texto: mensajeDe(error) })
    }
    await cargar()
  }

  async function abrir(p: Producto) {
    setAviso(null)
    setPedirPermiso(false)
    setElegido(p)
    setSalida({ cantidad: '', motivo: '' })
    setAjuste({ existenciaContada: '', motivo: '' })
    await cargarMovimientos(p.id)
  }

  async function mover(e: FormEvent, tipo: 'salidas' | 'ajuste') {
    e.preventDefault()
    if (!elegido) return
    setAviso(null)
    setPedirPermiso(false)
    const cuerpo =
      tipo === 'salidas'
        ? { cantidad: leerNumero(salida.cantidad), motivo: salida.motivo }
        : { existenciaContada: leerNumero(ajuste.existenciaContada), motivo: ajuste.motivo }
    try {
      const r = await llamar<Mensaje>('POST', `/productos/${elegido.id}/${tipo}`, cuerpo)
      setAviso({ tipo: 'exito', texto: r.mensaje })
      if (tipo === 'salidas') setSalida({ cantidad: '', motivo: '' })
      else setAjuste({ existenciaContada: '', motivo: '' })
    } catch (error) {
      setAviso({ tipo: 'error', texto: mensajeDe(error) })
      // Un Estándar sin el permiso aprobado recibe 403: se le ofrece pedirlo.
      if (tipo === 'ajuste' && error instanceof ErrorApi && error.estado === 403) setPedirPermiso(true)
    }
    await cargar()
    await cargarMovimientos(elegido.id)
  }

  return (
    <section>
      <h1>Productos</h1>
      <Aviso aviso={aviso} />
      {pedirPermiso && (
        <p>
          <Link to="/permisos">Ir a Permisos para pedirlo</Link>
        </p>
      )}

      {esAdministrador ? (
        <details>
          <summary>Registrar un producto</summary>
          <form onSubmit={registrar}>
            <label>
              Nombre
              <input value={nuevo.nombre} onChange={(e) => setNuevo({ ...nuevo, nombre: e.target.value })} />
            </label>
            <label>
              SKU (código)
              <input value={nuevo.sku} onChange={(e) => setNuevo({ ...nuevo, sku: e.target.value })} />
            </label>
            <label>
              Unidad de medida
              <input
                value={nuevo.unidadMedida}
                placeholder="unidad, saco, galón…"
                onChange={(e) => setNuevo({ ...nuevo, unidadMedida: e.target.value })}
              />
            </label>
            <label>
              Punto de reorden (por debajo de esta existencia hay que pedirlo)
              <input
                inputMode="decimal"
                value={nuevo.puntoReorden}
                onChange={(e) => setNuevo({ ...nuevo, puntoReorden: e.target.value })}
              />
            </label>
            <button type="submit">Registrar</button>
          </form>
        </details>
      ) : (
        <p className="nota">Registrar productos es solo para el Administrador. Puedes registrar salidas y pedir ajustes.</p>
      )}

      <h2>Catálogo</h2>
      <label className="casilla">
        <input type="checkbox" checked={soloStockBajo} onChange={(e) => setSoloStockBajo(e.target.checked)} /> Solo los que
        tienen stock bajo (hay que pedirlos)
      </label>
      {productos.length === 0 ? (
        <p>{soloStockBajo ? 'Ningún producto está por debajo de su punto de reorden.' : 'Todavía no hay productos.'}</p>
      ) : (
        <div className="tabla">
          <table>
            <thead>
              <tr>
                <th>SKU</th>
                <th>Nombre</th>
                <th>Existencia</th>
                <th>Punto de reorden</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {productos.map((p) => (
                <tr key={p.id} className={p.stockBajo ? 'bajo' : undefined}>
                  <td>{p.sku}</td>
                  <td>
                    {p.nombre}
                    {p.stockBajo && <span className="etiqueta alerta">Stock bajo</span>}
                  </td>
                  <td>
                    {cantidad(p.existencia)} {p.unidadMedida}
                  </td>
                  <td>{cantidad(p.puntoReorden)}</td>
                  <td>
                    <button className="secundario" onClick={() => abrir(p)}>
                      Movimientos
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {elegido && (
        <div className="panel">
          <h2>
            {elegido.nombre} <span className="nota">({elegido.sku})</span>
          </h2>
          <p>
            Existencia: <strong>{cantidad(elegido.existencia)}</strong> {elegido.unidadMedida} · punto de reorden{' '}
            {cantidad(elegido.puntoReorden)}
            {elegido.stockBajo && <span className="etiqueta alerta">Stock bajo</span>}
          </p>

          <div className="columnas">
            <form onSubmit={(e) => mover(e, 'salidas')}>
              <h3>Registrar una salida</h3>
              <label>
                Cantidad
                <input
                  inputMode="decimal"
                  value={salida.cantidad}
                  onChange={(e) => setSalida({ ...salida, cantidad: e.target.value })}
                />
              </label>
              <label>
                Motivo
                <input
                  value={salida.motivo}
                  placeholder="venta, merma, consumo…"
                  onChange={(e) => setSalida({ ...salida, motivo: e.target.value })}
                />
              </label>
              <button type="submit">Registrar salida</button>
            </form>

            <form onSubmit={(e) => mover(e, 'ajuste')}>
              <h3>Ajustar por conteo físico</h3>
              <label>
                Existencia contada
                <input
                  inputMode="decimal"
                  value={ajuste.existenciaContada}
                  onChange={(e) => setAjuste({ ...ajuste, existenciaContada: e.target.value })}
                />
              </label>
              <label>
                Motivo
                <input value={ajuste.motivo} onChange={(e) => setAjuste({ ...ajuste, motivo: e.target.value })} />
              </label>
              <button type="submit">Ajustar</button>
            </form>
          </div>

          <h3>Historial de movimientos</h3>
          {movimientos.length === 0 ? (
            <p>Este producto todavía no tiene movimientos.</p>
          ) : (
            <div className="tabla">
              <table>
                <thead>
                  <tr>
                    <th>Fecha</th>
                    <th>Tipo</th>
                    <th>Cantidad</th>
                    <th>Queda</th>
                    <th>Motivo</th>
                    <th>Por</th>
                  </tr>
                </thead>
                <tbody>
                  {movimientos.map((m) => (
                    <tr key={m.id}>
                      <td>{fecha(m.registradoEn)}</td>
                      <td>{m.tipo}</td>
                      <td>{cantidad(m.cantidad)}</td>
                      <td>{cantidad(m.existenciaResultante)}</td>
                      <td>{m.motivo}</td>
                      <td>{m.usuarioNombre}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </section>
  )
}
