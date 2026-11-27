using System.Text.Json;
using Inventario.Core.ControlAcceso;
using Inventario.Negocio.Ordenes;
using static Inventario.Negocio.Ordenes.EstadoOrdenCompra;

namespace Inventario.Negocio.Pruebas;

/// <summary>
/// El rastro del negocio en el historial de auditoría: cada cambio de estado de una orden y cada ajuste de existencia
/// dejan un registro con quién, qué, cuándo, el valor anterior y el nuevo (RF-AUD-01), guardado junto con el cambio.
/// Un rechazo no deja registro. El historial se lee de la misma base.
/// </summary>
public sealed class AuditoriaNegocioPruebas : IDisposable
{
    private readonly Entorno entorno = new();

    public void Dispose() => entorno.Dispose();

    [Fact]
    [Trait("Requisito", "RF-AUD-01")]
    public async Task EnviarUnaOrdenDejaQuienLaEnvioCuandoYDeQueEstadoAQueEstado()
    {
        // Preparar
        var arroz = await entorno.CrearProductoAsync();
        var orden = await entorno.CrearOrdenAsync(arroz);
        var antes = entorno.Historial().Count;
        var ahora = entorno.Reloj.GetUtcNow();

        // Actuar
        var resultado = await entorno.Ordenes(Entorno.Carla).CambiarEstadoAsync(orden, "Enviada");

        // Verificar
        Assert.True(resultado.Exito, resultado.Mensaje);
        var historial = entorno.Historial();
        Assert.Equal(antes + 1, historial.Count);
        var registro = historial[0];
        Assert.Equal(Entorno.Carla.Id, registro.UsuarioId);
        Assert.Equal("carla@ejemplo.com", registro.UsuarioCorreo);
        Assert.Equal(Rol.Administrador, registro.UsuarioRol);
        Assert.Equal("CambiarEstadoOrden", registro.Accion);
        Assert.Equal("OrdenDeCompra", registro.Entidad);
        Assert.Equal(orden.ToString(), registro.EntidadId);
        Assert.Equal(ahora, registro.FechaHora);
        Assert.Equal(entorno.LeerOrden(orden).ActualizadaEn, registro.FechaHora);
        Assert.Equal("""{"estado":"Borrador","proveedor":"Molinos del Norte"}""", registro.ValorAnterior);
        Assert.Equal("""{"estado":"Enviada","proveedor":"Molinos del Norte"}""", registro.ValorNuevo);
    }

    [Fact]
    [Trait("Requisito", "RF-AUD-01")]
    public async Task RecibirUnaOrdenRegistraLoQueEntroAlInventario()
    {
        // Preparar: Ana (Estándar) recibe una orden que Carla ya envió.
        var arroz = await entorno.CrearProductoAsync();
        var orden = await entorno.CrearOrdenAsync(arroz, cantidad: 25);
        await entorno.LlevarAsync(orden, Enviada);

        // Actuar
        var resultado = await entorno.Ordenes(Entorno.Ana).CambiarEstadoAsync(orden, "Recibida");

        // Verificar
        Assert.True(resultado.Exito, resultado.Mensaje);
        var registro = entorno.Historial()[0];
        Assert.Equal(Entorno.Ana.Id, registro.UsuarioId);
        Assert.Equal(Rol.Estandar, registro.UsuarioRol);
        Assert.Equal("""{"estado":"Enviada","proveedor":"Molinos del Norte"}""", registro.ValorAnterior);
        Assert.Equal("""{"estado":"Recibida","proveedor":"Molinos del Norte","entradas":[{"sku":"ARR-1","cantidad":25}]}""",
            registro.ValorNuevo);
    }

    [Theory]
    [Trait("Requisito", "RF-AUD-01")]
    [InlineData("Enviada")] // un Estándar no envía órdenes: 403
    [InlineData("Recibida")] // Borrador → Recibida es una prohibida explícita: 409
    [InlineData("Borrador")] // ya está en Borrador: 409
    public async Task UnCambioDeEstadoRechazadoNoDejaRegistro(string hacia)
    {
        // Preparar
        var arroz = await entorno.CrearProductoAsync();
        var orden = await entorno.CrearOrdenAsync(arroz);
        var antes = entorno.Historial().Count;

        // Actuar
        var resultado = await entorno.Ordenes(Entorno.Ana).CambiarEstadoAsync(orden, hacia);

        // Verificar
        Assert.False(resultado.Exito);
        Assert.Equal(antes, entorno.Historial().Count);
        Assert.Equal(Borrador, entorno.LeerOrden(orden).Estado);
    }

    [Fact]
    [Trait("Requisito", "RF-AUD-01")]
    public async Task UnAjusteDelAdministradorRegistraLaExistenciaAntesYDespuesYElMotivo()
    {
        // Preparar
        var arroz = await entorno.CrearProductoAsync();
        await entorno.DarExistenciaAsync(arroz, 40);
        entorno.Reloj.Advance(TimeSpan.FromHours(2));
        var ahora = entorno.Reloj.GetUtcNow();

        // Actuar
        var resultado = await entorno.Existencias(Entorno.Carla).AjustarAsync(arroz, 37, "Conteo del viernes");

        // Verificar
        Assert.True(resultado.Exito, resultado.Mensaje);
        var registro = entorno.Historial()[0];
        Assert.Equal(Entorno.Carla.Id, registro.UsuarioId);
        Assert.Equal("AjustarExistencia", registro.Accion);
        Assert.Equal("Producto", registro.Entidad);
        Assert.Equal(arroz.ToString(), registro.EntidadId);
        Assert.Equal(ahora, registro.FechaHora);
        Assert.Equal(resultado.Valor!.RegistradoEn, registro.FechaHora);
        Assert.Equal("""{"existencia":40,"sku":"ARR-1"}""", registro.ValorAnterior);
        Assert.Equal("""{"existencia":37,"sku":"ARR-1","motivo":"Conteo del viernes","autorizadoPor":"Rol Administrador"}""",
            registro.ValorNuevo);
    }

    [Fact]
    [Trait("Requisito", "RF-AUD-01")]
    public async Task UnAjusteDeUnEstandarDiceQueLoAutorizoElPermisoAprobado()
    {
        // Preparar: Gestión de permisos diría que a Ana le aprobaron AjustarExistencia.
        var arroz = await entorno.CrearProductoAsync();
        await entorno.DarExistenciaAsync(arroz, 40);
        entorno.Permisos.Concedidos.Add((Entorno.Ana.Id, PermisosNegocio.AjustarExistencia));

        // Actuar
        var resultado = await entorno.Existencias(Entorno.Ana).AjustarAsync(arroz, 38, "Saco roto");

        // Verificar
        Assert.True(resultado.Exito, resultado.Mensaje);
        var registro = entorno.Historial()[0];
        Assert.Equal(Entorno.Ana.Id, registro.UsuarioId);
        Assert.Equal(Rol.Estandar, registro.UsuarioRol);
        using var nuevo = JsonDocument.Parse(registro.ValorNuevo);
        Assert.Equal("Permiso AjustarExistencia aprobado", nuevo.RootElement.GetProperty("autorizadoPor").GetString());
    }

    [Theory]
    [Trait("Requisito", "RF-AUD-01")]
    [InlineData(false, "30")] // Ana sin el permiso: 403
    [InlineData(true, "40")] // la misma existencia: no hay nada que ajustar
    [InlineData(true, "-1")] // una existencia negativa: 400
    public async Task UnAjusteRechazadoNoDejaRegistro(bool conPermiso, string contada)
    {
        // Preparar
        var arroz = await entorno.CrearProductoAsync();
        await entorno.DarExistenciaAsync(arroz, 40);
        if (conPermiso)
            entorno.Permisos.Concedidos.Add((Entorno.Ana.Id, PermisosNegocio.AjustarExistencia));
        var antes = entorno.Historial().Count;

        // Actuar
        var resultado = await entorno.Existencias(Entorno.Ana).AjustarAsync(arroz, Entorno.Numero(contada), "Conteo");

        // Verificar
        Assert.False(resultado.Exito);
        Assert.Equal(antes, entorno.Historial().Count);
        Assert.Equal(40m, entorno.LeerProducto(arroz).Existencia);
    }

    [Fact]
    [Trait("Requisito", "RF-AUD-01")]
    public async Task LasSalidasYLosDatosDelCatalogoNoSeAuditan()
    {
        // Preparar: registrar un producto y su existencia inicial (un ajuste) sí deja el registro del ajuste.
        var arroz = await entorno.CrearProductoAsync();
        await entorno.DarExistenciaAsync(arroz, 40);
        var antes = entorno.Historial().Count;

        // Actuar: una salida es la operación diaria del negocio; su rastro es el movimiento de existencia.
        var salida = await entorno.Existencias(Entorno.Ana).RegistrarSalidaAsync(arroz, 5, "Venta");

        // Verificar
        Assert.True(salida.Exito, salida.Mensaje);
        Assert.Equal(1, antes);
        Assert.Equal(antes, entorno.Historial().Count);
    }
}
