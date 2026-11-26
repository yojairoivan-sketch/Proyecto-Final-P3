import { NavLink, Route, Routes } from 'react-router'
import Activar from './paginas/Activar'
import Auditoria from './paginas/Auditoria'
import Documentos from './paginas/Documentos'
import IniciarSesion from './paginas/IniciarSesion'
import Inicio from './paginas/Inicio'
import MiCuenta from './paginas/MiCuenta'
import Notificaciones from './paginas/Notificaciones'
import Ordenes from './paginas/Ordenes'
import Permisos from './paginas/Permisos'
import Productos from './paginas/Productos'
import Proveedores from './paginas/Proveedores'
import Recuperar from './paginas/Recuperar'
import ReenviarActivacion from './paginas/ReenviarActivacion'
import Registro from './paginas/Registro'
import Reportes from './paginas/Reportes'
import Restablecer from './paginas/Restablecer'
import Usuarios from './paginas/Usuarios'
import { useSesion } from './sesion'

export default function App() {
  const { usuario } = useSesion()

  return (
    <>
      <header className="barra">
        <strong>Inventario</strong>
        <nav>
          <NavLink to="/" end>
            Inicio
          </NavLink>
          {usuario ? (
            <>
              <NavLink to="/productos">Productos</NavLink>
              <NavLink to="/ordenes">Órdenes</NavLink>
              <NavLink to="/proveedores">Proveedores</NavLink>
              <NavLink to="/cuenta">Mi cuenta</NavLink>
              <NavLink to="/permisos">Permisos</NavLink>
              <NavLink to="/documentos">Documentos</NavLink>
              <NavLink to="/notificaciones">Notificaciones</NavLink>
              <NavLink to="/reportes">Reportes</NavLink>
              {(usuario.rol === 'Administrador' || usuario.permisos.includes('ListarUsuarios')) && (
                <NavLink to="/usuarios">Usuarios</NavLink>
              )}
              {usuario.rol === 'Administrador' && <NavLink to="/auditoria">Auditoría</NavLink>}
            </>
          ) : (
            <>
              <NavLink to="/iniciar-sesion">Iniciar sesión</NavLink>
              <NavLink to="/registro">Crear cuenta</NavLink>
            </>
          )}
        </nav>
        {usuario && (
          <span>
            {usuario.nombre} ({usuario.rol})
          </span>
        )}
      </header>
      <main>
        <Routes>
          <Route path="/" element={<Inicio />} />
          <Route path="/registro" element={<Registro />} />
          <Route path="/activar" element={<Activar />} />
          <Route path="/reenviar-activacion" element={<ReenviarActivacion />} />
          <Route path="/iniciar-sesion" element={<IniciarSesion />} />
          <Route path="/cuenta" element={<MiCuenta />} />
          <Route path="/proveedores" element={<Proveedores />} />
          <Route path="/productos" element={<Productos />} />
          <Route path="/ordenes" element={<Ordenes />} />
          <Route path="/usuarios" element={<Usuarios />} />
          <Route path="/permisos" element={<Permisos />} />
          <Route path="/documentos" element={<Documentos />} />
          <Route path="/notificaciones" element={<Notificaciones />} />
          <Route path="/reportes" element={<Reportes />} />
          <Route path="/auditoria" element={<Auditoria />} />
          <Route path="/recuperar" element={<Recuperar />} />
          <Route path="/restablecer" element={<Restablecer />} />
          <Route path="*" element={<p>Esta página no existe.</p>} />
        </Routes>
      </main>
    </>
  )
}
