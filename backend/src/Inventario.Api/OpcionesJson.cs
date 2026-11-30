using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace Inventario.Api;

/// <summary>
/// Cómo lee y escribe JSON la API. Vive aparte de <c>Program.cs</c> para que la prueba de integración compruebe la misma
/// configuración que usa la aplicación.
/// </summary>
public static class OpcionesJson
{
    public static void Configurar(JsonSerializerOptions opciones)
    {
        opciones.Converters.Add(new JsonStringEnumConverter());
        opciones.Converters.Add(new DecimalesSinCerosDeMas());
        opciones.Converters.Add(new TextoSinCaracterNulo());
        // Las tildes y las comillas «» salen tal cual (no como á), así las respuestas se leen bien también con curl.
        opciones.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
    }
}

/// <summary>
/// RD-07: PostgreSQL no guarda el carácter nulo (U+0000) en un texto, y SQLite sí, así que ninguna suite lo veía. Un
/// nombre, un motivo o un correo con <c>\u0000</c> llegaba hasta el guardado y daba 500. Se rechaza al leer el cuerpo, en
/// un solo lugar para todos los campos de texto: es un 400 como el de un JSON mal formado.
/// </summary>
public sealed class TextoSinCaracterNulo : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Se esperaba un texto.");
        var texto = reader.GetString()!;
        return texto.Contains('\0') ? throw new JsonException("Un texto trae el carácter nulo (U+0000).") : texto;
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
