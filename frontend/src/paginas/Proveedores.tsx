import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Navigate } from 'react-router'
import { llamar, mensajeDe, type Mensaje } from '../api'
import Aviso, { type EstadoAviso } from '../componentes/Aviso'
import { fecha, type Proveedor } from '../negocio'
import { useSesion } from '../sesion'

// Funcionalidad 1: los proveedores a los que se les compra. Registrar uno es solo para el Administrador:
// el formulario solo se le muestra a él, pero quien lo exige es el servidor (RD-06).
export default function Proveedores() {
  const { usuario, cargando } = useSesion()
  const [proveedores, setProveedores] = useState<Proveedor[]>([])
  const [nuevo, setNuevo] = useState({ nombre: '', telefono: '', correo: '' })
  const [aviso, setAviso] = useState<EstadoAviso | null>(null)
  const esAdministrador = usuario?.rol === 'Administrador'

  const cargar = useCallback(async () => {
    try {
      setProveedores(await llamar<Proveedor[]>('GET', '/proveedores'))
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
      const r = await llamar<Mensaje>('POST', '/proveedores', {
        nombre: nuevo.nombre,
        telefono: nuevo.telefono || null,
        correo: nuevo.correo || null,
      })
      setAviso({ tipo: 'exito', texto: r.mensaje })
      setNuevo({ nombre: '', telefono: '', correo: '' })
    } catch (error) {
      setAviso({ tipo: 'error', texto: mensajeDe(error) })
    }
    await cargar()
  }

  return (
    <section>
      <h1>Proveedores</h1>
      <Aviso aviso={aviso} />

      {esAdministrador ? (
        <>
          <h2>Registrar un proveedor</h2>
          <form onSubmit={registrar}>
            <label>
              Nombre
              <input value={nuevo.nombre} onChange={(e) => setNuevo({ ...nuevo, nombre: e.target.value })} />
            </label>
            <label>
              Teléfono (opcional)
              <input value={nuevo.telefono} onChange={(e) => setNuevo({ ...nuevo, telefono: e.target.value })} />
            </label>
            <label>
              Correo (opcional)
              <input value={nuevo.correo} onChange={(e) => setNuevo({ ...nuevo, correo: e.target.value })} />
            </label>
            <button type="submit">Registrar</button>
          </form>
        </>
      ) : (
        <p className="nota">Registrar proveedores es solo para el Administrador.</p>
      )}

      <h2>Proveedores registrados</h2>
      {proveedores.length === 0 ? (
        <p>Todavía no hay proveedores.</p>
      ) : (
        <div className="tabla">
          <table>
            <thead>
              <tr>
                <th>#</th>
                <th>Nombre</th>
                <th>Teléfono</th>
                <th>Correo</th>
                <th>Registrado</th>
              </tr>
            </thead>
            <tbody>
              {proveedores.map((p) => (
                <tr key={p.id}>
                  <td>{p.id}</td>
                  <td>{p.nombre}</td>
                  <td>{p.telefono ?? '—'}</td>
                  <td>{p.correo ?? '—'}</td>
                  <td>{fecha(p.creadoEn)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
