using static Inventario.Negocio.Ordenes.EstadoOrdenCompra;

namespace Inventario.Negocio.Pruebas;

/// <summary>
/// Funcionalidad 7, la alerta de stock bajo, como aviso a los Administradores (RF-NOT-03, RF-NEG-07): criterios N-16 a N-20
/// de docs/criterios-notificaciones-reportes.md, uno o más por prueba. El aviso sale al cruzar el punto de reorden hacia abajo.
/// Notificaciones se reemplaza por un doble que anota cada aviso; la entrega real (bandeja y correo) la prueba su propia suite.
/// </summary>
public sealed class AvisoStockBajoPruebas : IDisposable
{
    private readonly Entorno entorno = new();

    public void Dispose() => entorno.Dispose();

    /// <summary>Un producto con existencia 8 y punto de reorden 5, sin avisos anteriores.</summary>
    private async Task<int> ArrozConOcho()
    {
        var arroz = await entorno.CrearProductoAsync(sku: "ARR-1", puntoReorden: 5, nombre: "Arroz");
        await entorno.DarExistenciaAsync(arroz, 8);
        entorno.Notificador.Avisos.Clear();
        return arroz;
    }

    private List<(int? UsuarioId, string Titulo, string Mensaje)> Avisos => entorno.Notificador.Avisos;

    [Fact]
    [Trait("Requisito", "RF-NOT-03")]
    public async Task UnaSalidaQueDejaElProductoPorDebajoDelPuntoAvisaALosAdministradores()
    {
        // Preparar (N-16)
        var arroz = await ArrozConOcho();

        // Actuar
        var salida = await entorno.Existencias(Entorno.Ana).RegistrarSalidaAsync(arroz, 4, "Venta");

        // Verificar: un aviso, a los Administradores (UsuarioId null), con el producto, su SKU, lo que queda y el punto.
        Assert.True(salida.Exito, salida.Mensaje);
        var aviso = Assert.Single(Avisos);
        Assert.Null(aviso.UsuarioId);
        Assert.Equal("Stock bajo: Arroz", aviso.Titulo);
        Assert.Contains("Ana registró una salida de 4 saco (Venta)", aviso.Mensaje);
        Assert.Contains("Quedan 4 saco de Arroz (ARR-1) y su punto de reorden es 5", aviso.Mensaje);
    }

    [Fact]
    [Trait("Requisito", "RF-NOT-03")]
    public async Task QuedarJustoEnElPuntoNoEsStockBajoYNoAvisa()
    {
        // Preparar: el stock bajo es estar por debajo del punto, no en él.
        var arroz = await ArrozConOcho();

        // Actuar
        var salida = await entorno.Existencias(Entorno.Ana).RegistrarSalidaAsync(arroz, 3, "Venta");

        // Verificar
        Assert.True(salida.Exito, salida.Mensaje);
        Assert.Equal(5m, entorno.LeerProducto(arroz).Existencia);
        Assert.Empty(Avisos);
    }

    [Fact]
    [Trait("Requisito", "RF-NOT-03")]
    public async Task MientrasSigaPorDebajoDelPuntoNoSeVuelveAAvisar()
    {
        // Preparar (N-17): ya cruzó y ya se avisó.
        var arroz = await ArrozConOcho();
        await entorno.Existencias(Entorno.Ana).RegistrarSalidaAsync(arroz, 4, "Venta");
        Assert.Single(Avisos);

        // Actuar
        var otra = await entorno.Existencias(Entorno.Beto).RegistrarSalidaAsync(arroz, 1, "Venta");

        // Verificar
        Assert.True(otra.Exito, otra.Mensaje);
        Assert.Equal(3m, entorno.LeerProducto(arroz).Existencia);
        Assert.Single(Avisos);
    }

    [Theory]
    [Trait("Requisito", "RF-NOT-03")]
    [InlineData("20")] // más que la existencia
    [InlineData("0")] // una cantidad que no se acepta
    public async Task UnaSalidaRechazadaNoAvisa(string cantidad)
    {
        // Preparar (N-18)
        var arroz = await ArrozConOcho();

        // Actuar
        var salida = await entorno.Existencias(Entorno.Ana).RegistrarSalidaAsync(arroz, Entorno.Numero(cantidad), "Venta");

        // Verificar
        Assert.False(salida.Exito);
        Assert.Equal(8m, entorno.LeerProducto(arroz).Existencia);
        Assert.Empty(Avisos);
    }

    [Fact]
    [Trait("Requisito", "RF-NOT-03")]
    public async Task UnAjusteQueBajaDelPuntoAvisaElQueSubeNoYAlVolverABajarAvisaOtraVez()
    {
        // Preparar (N-19)
        var arroz = await ArrozConOcho();
        var carla = entorno.Existencias(Entorno.Carla);

        // Actuar y verificar, paso a paso
        Assert.True((await carla.AjustarAsync(arroz, 2, "Conteo del lunes")).Exito);
        var primero = Assert.Single(Avisos);
        Assert.Contains("Carla ajustó la existencia por conteo físico (Conteo del lunes)", primero.Mensaje);
        Assert.Contains("Quedan 2 saco", primero.Mensaje);

        Assert.True((await carla.AjustarAsync(arroz, 10, "Conteo del martes")).Exito);
        Assert.Single(Avisos);

        Assert.True((await entorno.Existencias(Entorno.Ana).RegistrarSalidaAsync(arroz, 7, "Venta")).Exito);
        Assert.Equal(2, Avisos.Count);
        Assert.Contains("Quedan 3 saco", Avisos[1].Mensaje);
    }

    [Fact]
    [Trait("Requisito", "RF-NOT-03")]
    public async Task RecibirUnaOrdenQueSubeLaExistenciaNoAvisaDeStockBajo()
    {
        // Preparar (N-19): el arroz está por debajo de su punto y llega una orden.
        var arroz = await entorno.CrearProductoAsync(sku: "ARR-1", puntoReorden: 5, nombre: "Arroz");
        var orden = await entorno.CrearOrdenAsync(arroz, cantidad: 10);
        await entorno.LlevarAsync(orden, Enviada);
        entorno.Notificador.Avisos.Clear();

        // Actuar
        var recibida = await entorno.Ordenes(Entorno.Ana).CambiarEstadoAsync(orden, "Recibida");

        // Verificar: el único aviso es el de la recepción (RF-NOT-03, N-05), ninguno de stock bajo.
        Assert.True(recibida.Exito, recibida.Mensaje);
        var aviso = Assert.Single(Avisos);
        Assert.DoesNotContain("Stock bajo", aviso.Titulo);
    }

    [Fact]
    [Trait("Requisito", "RF-NOT-03")]
    public async Task DosSalidasALaVezQueCruzanElPuntoGuardanUnaYAvisanUnaSolaVez()
    {
        // Preparar (N-20): mientras Ana registra su salida, Beto registra otra igual y la suya se guarda primero.
        var arroz = await ArrozConOcho();
        var deAna = entorno.ExistenciasConOtraPeticionEnMedio(Entorno.Ana,
            async () => Assert.True((await entorno.Existencias(Entorno.Beto).RegistrarSalidaAsync(arroz, 4, "Venta")).Exito));

        // Actuar
        var salidaDeAna = await deAna.RegistrarSalidaAsync(arroz, 4, "Venta");

        // Verificar: la de Ana pierde (409), la existencia queda en 4 y hay un solo aviso, el de Beto.
        Assert.Equal(Core.ControlAcceso.TipoFallo.Conflicto, salidaDeAna.Fallo);
        Assert.Equal(4m, entorno.LeerProducto(arroz).Existencia);
        var aviso = Assert.Single(Avisos);
        Assert.Contains("Beto registró una salida", aviso.Mensaje);
    }
}
