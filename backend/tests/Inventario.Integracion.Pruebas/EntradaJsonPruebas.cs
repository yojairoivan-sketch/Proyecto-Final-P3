using System.Text.Json;
using Inventario.Api;
using Inventario.Api.Negocio;

namespace Inventario.Integracion.Pruebas;

/// <summary>
/// RD-07: cómo lee la API el cuerpo de una petición, con la misma configuración que usa <c>Program.cs</c>. Las suites de
/// las piezas usan SQLite, que guarda el carácter nulo sin protestar; PostgreSQL lo rechaza y la petición daba 500.
/// </summary>
public sealed class EntradaJsonPruebas
{
    private static readonly JsonSerializerOptions Opciones = CrearOpciones();

    private static JsonSerializerOptions CrearOpciones()
    {
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        OpcionesJson.Configurar(opciones);
        return opciones;
    }

    [Theory]
    [Trait("Requisito", "RD-07")]
    [InlineData("""{"nombre":"a\u0000b"}""")]
    [InlineData("""{"nombre":"\u0000"}""")]
    [InlineData("""{"nombre":"Molinos","correo":"ventas\u0000@molinos.com"}""")]
    public void UnTextoConElCaracterNuloSeRechazaAlLeerLaPeticion(string cuerpo)
    {
        // Actuar
        var error = Record.Exception(() => JsonSerializer.Deserialize<EndpointsNegocio.NuevoProveedor>(cuerpo, Opciones));

        // Verificar: es un JsonException, que la API convierte en 400 como un JSON mal formado.
        Assert.IsAssignableFrom<JsonException>(error);
    }

    [Fact]
    [Trait("Requisito", "RD-07")]
    public void LosTextosNormalesSeLeenIgualConTildesSaltosYNulos()
    {
        // Actuar
        var leido = JsonSerializer.Deserialize<EndpointsNegocio.NuevoProveedor>(
            """{"nombre":"Lácteos «del Valle»\nNorte","telefono":null}""", Opciones)!;

        // Verificar
        Assert.Equal(("Lácteos «del Valle»\nNorte", null, null), (leido.Nombre, leido.Telefono, leido.Correo));
    }

    [Fact]
    [Trait("Requisito", "RD-07")]
    public void UnNumeroEnUnCampoDeTextoSigueSiendoUnaPeticionInvalida()
    {
        // Actuar
        var error = Record.Exception(() =>
            JsonSerializer.Deserialize<EndpointsNegocio.NuevoProveedor>("""{"nombre":123}""", Opciones));

        // Verificar
        Assert.IsAssignableFrom<JsonException>(error);
    }
}
