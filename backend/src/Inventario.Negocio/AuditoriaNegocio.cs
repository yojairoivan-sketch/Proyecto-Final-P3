namespace Inventario.Negocio;

/// <summary>
/// Lo que el módulo de negocio deja en el historial de auditoría: el rastro de sus acciones importantes (diapositiva 8 del
/// diseño de componentes). Cada cambio de estado de una orden de compra y cada ajuste de existencia por conteo físico.
/// La dependencia va del negocio al Core (RD-03): la pieza de Auditoría no conoce estas entidades; el host le dice que existen.
/// Las acciones se llaman como las operaciones del host que las provocan.
/// </summary>
public static class AuditoriaNegocio
{
    /// <summary>Entidad de los cambios de estado. El identificador es el id de la orden.</summary>
    public const string EntidadOrden = "OrdenDeCompra";

    /// <summary>Entidad de los ajustes de existencia. El identificador es el id del producto.</summary>
    public const string EntidadProducto = "Producto";

    public const string CambiarEstadoOrden = "CambiarEstadoOrden";
    public const string AjustarExistencia = "AjustarExistencia";

    /// <summary>
    /// Una cantidad sin ceros de más (25, no 25.00), como la muestra la API. PostgreSQL devuelve numeric(12,2) con dos
    /// decimales; dividir entre 1 con 28 decimales deja la escala mínima sin cambiar el valor.
    /// </summary>
    internal static decimal Numero(decimal valor) => valor / 1.0000000000000000000000000000m;
}
