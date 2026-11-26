import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { llamar } from '../api'
import { ESTADOS_ORDEN, cantidad, type EstadoOrden, type Orden, type Producto } from '../negocio'
import { useSesion } from '../sesion'

interface Tablero {
  stockBajo: Producto[]
  porEstado: Record<EstadoOrden, number>
  noLeidas: number
}

// Portada. Sin sesión: qué es la aplicación y si la API responde. Con sesión: un tablero con lo que hay que atender,
// armado con las mismas consultas que usan las otras pantallas (nada se calcula aquí que el servidor no haya decidido).
export default function Inicio() {
  const { usuario } = useSesion()
  const [api, setApi] = useState('comprobando…')
  const [tablero, setTablero] = useState<Tablero | null>(null)

  useEffect(() => {
    fetch('/api/salud')
      .then((r) => setApi(r.ok ? 'conectada' : 'no responde'))
      .catch(() => setApi('no responde'))
  }, [])

  useEffect(() => {
    if (!usuario) {
      setTablero(null)
      return
    }
    Promise.all([
      llamar<Producto[]>('GET', '/productos/stock-bajo'),
      llamar<Orden[]>('GET', '/ordenes'),
      llamar<{ noLeidas: number }>('GET', '/notificaciones?estado=NoLeidas'),
    ])
      .then(([stockBajo, ordenes, bandeja]) => {
        const porEstado = Object.fromEntries(ESTADOS_ORDEN.map((e) => [e, 0])) as Record<EstadoOrden, number>
        for (const o of ordenes) porEstado[o.estado] += 1
        setTablero({ stockBajo, porEstado, noLeidas: bandeja.noLeidas })
      })
      .catch(() => setTablero(null))
  }, [usuario])

  return (
    <section>
      <h1>Inventario para negocio pequeño</h1>
      <p>
        Órdenes de compra a proveedores, movimientos de existencia y alerta de stock bajo. Proyecto final de Programación III
        (ITLA, 2026-C-3).
      </p>

      {!usuario && (
        <p>
          <Link to="/iniciar-sesion">Inicia sesión</Link> o <Link to="/registro">crea una cuenta</Link> para usarla.
        </p>
      )}

      {usuario && tablero && (
        <div className="tarjetas">
          <div className={`tarjeta${tablero.stockBajo.length > 0 ? ' atencion' : ''}`}>
            <h2>Stock bajo</h2>
            <p className="cifra">{tablero.stockBajo.length}</p>
            {tablero.stockBajo.length === 0 ? (
              <p className="nota">Ningún producto está por debajo de su punto de reorden.</p>
            ) : (
              <ul>
                {tablero.stockBajo.slice(0, 5).map((p) => (
                  <li key={p.id}>
                    {p.nombre}: {cantidad(p.existencia)} de {cantidad(p.puntoReorden)} {p.unidadMedida}
                  </li>
                ))}
              </ul>
            )}
            <Link to="/productos">Ver productos</Link>
          </div>

          <div className="tarjeta">
            <h2>Órdenes de compra</h2>
            <ul>
              {ESTADOS_ORDEN.map((e) => (
                <li key={e}>
                  {e}: <strong>{tablero.porEstado[e]}</strong>
                </li>
              ))}
            </ul>
            <Link to="/ordenes">Ver órdenes</Link>
          </div>

          <div className={`tarjeta${tablero.noLeidas > 0 ? ' atencion' : ''}`}>
            <h2>Notificaciones</h2>
            <p className="cifra">{tablero.noLeidas}</p>
            <p className="nota">sin leer</p>
            <Link to="/notificaciones">Ver la bandeja</Link>
          </div>
        </div>
      )}

      <p className="nota">API: {api}</p>
    </section>
  )
}
