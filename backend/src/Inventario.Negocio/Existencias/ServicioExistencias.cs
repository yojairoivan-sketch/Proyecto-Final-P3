using Inventario.Core.Auditoria;
using Inventario.Core.ControlAcceso;
using Inventario.Core.GestionPermisos;
using Inventario.Core.Notificaciones;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Negocio.Existencias;

public sealed record MovimientoVista(
    long Id,
    int ProductoId,
    TipoMovimiento Tipo,
    decimal Cantidad,
    decimal ExistenciaResultante,
    string Motivo,
    int? OrdenDeCompraId,
    int UsuarioId,
    string UsuarioNombre,
    DateTimeOffset RegistradoEn);

/// <summary>
/// Funcionalidad 5: las salidas de mercancía y el historial de movimientos de un producto, y funcionalidad 6:
/// el ajuste por conteo físico, que depende de un permiso de Gestión de permisos.
/// </summary>
public interface IServicioExistencias
{
    /// <summary>Resta lo que salió (una venta, una merma). La existencia nunca queda negativa.</summary>
    Task<Resultado<MovimientoVista>> RegistrarSalidaAsync(int productoId, decimal? cantidad, string? motivo, CancellationToken ct = default);

    /// <summary>
    /// Deja la existencia en lo que se contó. Lo hace un Administrador, o un usuario a quien un Administrador le aprobó
    /// el permiso <see cref="PermisosNegocio.AjustarExistencia"/> en Gestión de permisos.
    /// </summary>
    Task<Resultado<MovimientoVista>> AjustarAsync(int productoId, decimal? existenciaContada, string? motivo, CancellationToken ct = default);

    /// <summary>Todos los movimientos del producto, del más viejo al más nuevo.</summary>
    Task<Resultado<IReadOnlyList<MovimientoVista>>> ListarMovimientosAsync(int productoId, CancellationToken ct = default);
}

internal sealed class ServicioExistencias(
    InventarioDbContext db,
    IUsuarioActual usuarioActual,
    IPermisosConcedidos permisos,
    TimeProvider reloj,
    INotificador notificador) : IServicioExistencias
{
    public async Task<Resultado<MovimientoVista>> RegistrarSalidaAsync(
        int productoId, decimal? cantidad, string? motivo, CancellationToken ct = default)
    {
        if (usuarioActual.Usuario is not { } usuario)
            return Fallos.SinSesion<MovimientoVista>();

        var errorCantidad = ValidacionNegocio.Numero(cantidad, "la cantidad", ValidacionNegocio.CantidadMaxima, admiteCero: false);
        var (motivoValido, errorMotivo) = ValidacionNegocio.Texto(motivo, "el motivo", MovimientoExistencia.LargoMaximoMotivo);
        if (ValidacionNegocio.Rechazo<MovimientoVista>(errorCantidad, errorMotivo) is { } rechazo)
            return rechazo;

        if (await db.Productos.SingleOrDefaultAsync(p => p.Id == productoId, ct) is not { } producto)
            return NoExiste();
        var estabaBajo = producto.StockBajo;
        if (producto.RegistrarSalida(cantidad!.Value, motivoValido!, Responsable.De(usuario), reloj.GetUtcNow()) is { } problema)
            return Resultado<MovimientoVista>.Falla(TipoFallo.Conflicto, problema);

        var guardado = await GuardarAsync(producto, $"Salida registrada. Existencia de {producto.Nombre}: {producto.Existencia:0.##}.", ct);
        if (guardado.Exito)
            await AvisarSiCruzoElPuntoAsync(producto, estabaBajo,
                $"{usuario.Nombre} registró una salida de {cantidad.Value:0.##} {producto.UnidadMedida} ({motivoValido})", ct);
        return guardado;
    }

    public async Task<Resultado<MovimientoVista>> AjustarAsync(
        int productoId, decimal? existenciaContada, string? motivo, CancellationToken ct = default)
    {
        if (usuarioActual.Usuario is not { } usuario)
            return Fallos.SinSesion<MovimientoVista>();

        // Un Administrador ajusta por su rol; cualquier otro usuario, solo si Gestión de permisos dice que se lo aprobaron.
        if (!usuario.EsAdministrador && !await permisos.EstaConcedidoAsync(usuario.Id, PermisosNegocio.AjustarExistencia, ct))
            return Resultado<MovimientoVista>.Falla(TipoFallo.Prohibido, SinPermisoDeAjuste(usuario.Rol));

        var errorContada = ValidacionNegocio.Numero(existenciaContada, "la existencia contada", ValidacionNegocio.CantidadMaxima, admiteCero: true);
        var (motivoValido, errorMotivo) = ValidacionNegocio.Texto(motivo, "el motivo", MovimientoExistencia.LargoMaximoMotivo);
        if (ValidacionNegocio.Rechazo<MovimientoVista>(errorContada, errorMotivo) is { } rechazo)
            return rechazo;

        if (await db.Productos.SingleOrDefaultAsync(p => p.Id == productoId, ct) is not { } producto)
            return NoExiste();
        var anterior = producto.Existencia;
        var estabaBajo = producto.StockBajo;
        var ahora = reloj.GetUtcNow();
        if (producto.Ajustar(existenciaContada!.Value, motivoValido!, Responsable.De(usuario), ahora) is { } problema)
            return Resultado<MovimientoVista>.Falla(TipoFallo.Conflicto, problema);

        // Rastro en Auditoría, guardado con el ajuste: la existencia antes y después del conteo, y por qué se pudo hacer.
        db.Auditar(usuario.ComoQuienActua(), AuditoriaNegocio.AjustarExistencia, AuditoriaNegocio.EntidadProducto, producto.Id,
            new { existencia = AuditoriaNegocio.Numero(anterior), sku = producto.Sku },
            new
            {
                existencia = AuditoriaNegocio.Numero(producto.Existencia),
                sku = producto.Sku,
                motivo = motivoValido,
                autorizadoPor = usuario.EsAdministrador ? "Rol Administrador" : $"Permiso {PermisosNegocio.AjustarExistencia} aprobado",
            },
            ahora);

        var guardado = await GuardarAsync(producto, $"Existencia ajustada. Existencia de {producto.Nombre}: {producto.Existencia:0.##}.", ct);
        if (guardado.Exito)
            await AvisarSiCruzoElPuntoAsync(producto, estabaBajo,
                $"{usuario.Nombre} ajustó la existencia por conteo físico ({motivoValido})", ct);
        return guardado;
    }

    public async Task<Resultado<IReadOnlyList<MovimientoVista>>> ListarMovimientosAsync(int productoId, CancellationToken ct = default)
    {
        if (usuarioActual.Usuario is null)
            return Fallos.SinSesion<IReadOnlyList<MovimientoVista>>();

        if (!await db.Productos.AnyAsync(p => p.Id == productoId, ct))
            return Fallos.NoExiste<IReadOnlyList<MovimientoVista>>("El producto");

        var movimientos = await db.Movimientos.AsNoTracking()
            .Where(m => m.ProductoId == productoId)
            .OrderBy(m => m.Id)
            .ToListAsync(ct);
        return Resultado<IReadOnlyList<MovimientoVista>>.Ok(movimientos.Select(Vista).ToList());
    }

    /// <summary>
    /// Funcionalidad 7, alerta de stock bajo (RF-NOT-03, RF-NEG-07; criterios N-16 a N-20). Avisa a los Administradores cuando
    /// el producto <b>cruza</b> su punto de reorden hacia abajo: estaba en el punto o por encima y quedó por debajo. Mientras
    /// siga bajo no vuelve a avisar; si se repone y vuelve a bajar, avisa otra vez. Se llama después de guardar: un movimiento
    /// rechazado, o que perdió contra otro al mismo tiempo (409), no avisa.
    /// </summary>
    private async Task AvisarSiCruzoElPuntoAsync(Productos.Producto producto, bool estabaBajo, string queHizo, CancellationToken ct)
    {
        if (estabaBajo || !producto.StockBajo)
            return;

        await notificador.NotificarAdministradoresAsync(
            $"Stock bajo: {producto.Nombre}",
            $"{queHizo}. Quedan {producto.Existencia:0.##} {producto.UnidadMedida} de {producto.Nombre} ({producto.Sku}) " +
            $"y su punto de reorden es {producto.PuntoReorden:0.##}: hay que pedirlo.",
            ct);
    }

    public static string SinPermisoDeAjuste(string rol) =>
        $"Ajustar la existencia es solo para: Administrador. Tu rol es {rol}. " +
        $"Puedes pedir el permiso {PermisosNegocio.AjustarExistencia} con una solicitud; cuando un Administrador la apruebe, podrás hacerlo.";

    private async Task<Resultado<MovimientoVista>> GuardarAsync(Productos.Producto producto, string mensaje, CancellationToken ct) =>
        await Fallos.GuardarAsync<MovimientoVista>(db, ct) ?? Resultado<MovimientoVista>.Ok(Vista(producto.Movimientos[^1]), mensaje);

    private static Resultado<MovimientoVista> NoExiste() => Fallos.NoExiste<MovimientoVista>("El producto");

    private static MovimientoVista Vista(MovimientoExistencia m) => new(
        m.Id, m.ProductoId, m.Tipo, m.Cantidad, m.ExistenciaResultante, m.Motivo, m.OrdenDeCompraId, m.UsuarioId, m.UsuarioNombre, m.RegistradoEn);
}
