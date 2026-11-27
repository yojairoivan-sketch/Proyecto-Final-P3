using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Inventario.Api;
using Inventario.Api.Acceso;
using Inventario.Api.Auditoria;
using Inventario.Api.Documentos;
using Inventario.Api.Errores;
using Inventario.Api.Negocio;
using Inventario.Api.Notificaciones;
using Inventario.Api.Permisos;
using Inventario.Api.Reportes;
using Inventario.Core.Auditoria;
using Inventario.Core.ColaCorreos;
using Inventario.Core.ControlAcceso;
using Inventario.Core.ControlAcceso.Usuarios;
using Inventario.Core.Documentos;
using Inventario.Core.GestionPermisos;
using Inventario.Core.Notificaciones;
using Inventario.Negocio;
using Inventario.Negocio.Cotizaciones;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

var cadenaConexion = builder.Configuration.GetConnectionString("Inventario")
    ?? throw new InvalidOperationException("Falta la cadena de conexión (variable ConnectionStrings__Inventario).");

// RD-11: una sola fuente de hora para todo el sistema. Todas las fechas se guardan en UTC, con la precisión de la base.
builder.Services.AddSingleton<TimeProvider>(new RelojDelSistema());
builder.Services.AgregarErroresControlados();
builder.Services.ConfigureHttpJsonOptions(opciones =>
{
    opciones.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    opciones.SerializerOptions.Converters.Add(new DecimalesSinCerosDeMas());
    // Las tildes y las comillas «» salen tal cual (no como á), así las respuestas se leen bien también con curl.
    opciones.SerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
});

// Piezas del Core. La API solo encola: nunca habla con el servidor SMTP (RF-NOT-08).
// Auditoría (RF-AUD-07): el host le dice qué entidades existen y dónde empieza el día del negocio (el mismo criterio que los
// reportes, RD-11). Así la pieza no depende de ninguna otra ni del negocio (RD-03).
builder.Services.AddAuditoria(cadenaConexion, opciones =>
{
    opciones.Entidades =
    [
        AuditoriaUsuarios.Entidad, AuditoriaSolicitudes.Entidad, AuditoriaDocumentos.Entidad,
        AuditoriaNegocio.EntidadOrden, AuditoriaNegocio.EntidadProducto,
    ];
    opciones.DesfaseNegocio = Inventario.Core.Reportes.RangoFechas.DesfaseNegocio;
});
builder.Services.AddColaCorreos(cadenaConexion);
builder.Services.AddControlAcceso(cadenaConexion, opciones =>
    opciones.UrlPublica = builder.Configuration["URL_PUBLICA"] ?? opciones.UrlPublica);
// Notificaciones: bandeja interna y correo por la cola (RF-NOT-06). Gestión de permisos y el negocio avisan por INotificador.
builder.Services.AddNotificaciones(cadenaConexion);
// Lo que se puede pedir sale de la tabla de operaciones del host y de los permisos del negocio,
// así el Core no conoce las operaciones del negocio (RD-03).
builder.Services.AddGestionPermisos(cadenaConexion, opciones =>
    opciones.PermisosSolicitables = Operaciones.Solicitables
        .Select(o => new PermisoSolicitable(o.Nombre, o.Solicitable!))
        .Concat(PermisosNegocio.Solicitables)
        .ToList());

// Manejador de documentos: los archivos van a una carpeta que en compose es el volumen «documentos» (RF-DOC-05).
builder.Services.AddDocumentos(cadenaConexion, opciones =>
    opciones.Carpeta = builder.Configuration["DOCUMENTOS_CARPETA"] ?? opciones.Carpeta);

// Módulo de negocio: depende del Core (IUsuarioActual, IPermisosConcedidos), nunca al revés (RD-03).
// La clave de la API de tasas de cambio llega solo por variable de entorno (RD-10). Si falta, la API arranca igual.
builder.Services.AddNegocio(cadenaConexion, tasas =>
    tasas.Clave = builder.Configuration[OpcionesTasasDeCambio.VariableClave]);

// La credencial de sesión se valida en cada petición contra Control de acceso.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActualHttp>();
builder.Services.AddAuthentication(AutenticacionSesion.Esquema)
    .AddScheme<AuthenticationSchemeOptions, AutenticacionSesion>(AutenticacionSesion.Esquema, null);
builder.Services.AddAuthorization(opciones =>
    // Defensa extra: lo que no declare nada exige sesión. VerificarQueTodoEndpointDeclareSuOperacion impide que pase.
    opciones.FallbackPolicy = new AuthorizationPolicyBuilder(AutenticacionSesion.Esquema).RequireAuthenticatedUser().Build());

var app = builder.Build();

app.UsarErroresControlados();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/salud", (TimeProvider reloj) => Results.Ok(new { estado = "ok", hora = reloj.GetUtcNow() }))
    .Requiere(Operaciones.ConsultarSalud);
app.MapearCuentas();
app.MapearSesion();
app.MapearUsuarios();
app.MapearContrasenas();
app.MapearSolicitudes();
app.MapearNotificaciones();
app.MapearColaCorreos();
app.MapearDocumentos();
app.MapearNegocio();
app.MapearReportes();
app.MapearAuditoria();

app.VerificarQueTodoEndpointDeclareSuOperacion();

// Primero el historial: las piezas auditadas escriben en su tabla.
await app.Services.MigrarAuditoriaAsync();
await app.Services.MigrarColaCorreosAsync();
await app.Services.MigrarControlAccesoAsync();
await app.Services.MigrarNotificacionesAsync();
await app.Services.MigrarGestionPermisosAsync();
await app.Services.MigrarDocumentosAsync();
await app.Services.MigrarNegocioAsync();
app.Logger.LogInformation("{Mensaje}", await app.Services.AsegurarAdministradorInicialAsync(
    builder.Configuration["ADMIN_NOMBRE"], builder.Configuration["ADMIN_CORREO"], builder.Configuration["ADMIN_CONTRASENA"]));
// Si la aplicación se detuvo justo después de aprobar una solicitud, aquí se termina de aplicar (RF-GP-05, RD-09).
if (await app.Services.AplicarSolicitudesAprobadasAsync() is > 0 and var aplicadas)
    app.Logger.LogInformation("Se aplicaron {Cantidad} solicitudes de permiso que habían quedado aprobadas.", aplicadas);

app.Run();
