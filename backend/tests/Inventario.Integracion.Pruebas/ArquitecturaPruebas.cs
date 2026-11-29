using System.Reflection;
using System.Xml.Linq;

namespace Inventario.Integracion.Pruebas;

/// <summary>
/// RD-03: el Core no depende del módulo de negocio. Se revisa en dos lugares, porque cada uno deja pasar algo que el
/// otro ve: los proyectos (una referencia agregada que todavía nadie usa no aparece en el ensamblado) y los ensamblados
/// compilados (lo que de verdad quedó enlazado, también por una dependencia indirecta).
/// </summary>
public sealed class ArquitecturaPruebas
{
    private const string Negocio = "Inventario.Negocio";

    [Fact]
    [Trait("Requisito", "RD-03")]
    public void NingunProyectoDelCoreReferenciaAlNegocioNiDirectaNiIndirectamente()
    {
        // Preparar
        var proyectos = ProyectosDelCore();

        // Actuar
        var quienesLlegan = proyectos
            .Where(p => ReferenciasDeProyecto(p).Any(r => Path.GetFileNameWithoutExtension(r) == Negocio))
            .Select(Path.GetFileNameWithoutExtension)
            .ToList();

        // Verificar
        Assert.Equal(7, proyectos.Count);
        Assert.Empty(quienesLlegan);
    }

    [Fact]
    [Trait("Requisito", "RD-03")]
    public void NingunEnsambladoDelCoreEstaEnlazadoConElNegocio()
    {
        // Preparar
        var nombres = ProyectosDelCore().Select(Path.GetFileNameWithoutExtension).ToList();

        // Actuar
        var enlazados = nombres
            .Select(n => Assembly.Load(new AssemblyName(n!)))
            .Where(a => a.GetReferencedAssemblies().Any(r => r.Name == Negocio))
            .Select(a => a.GetName().Name)
            .ToList();

        // Verificar
        Assert.Empty(enlazados);
    }

    /// <summary>Los <c>.csproj</c> de <c>backend/src/Inventario.Core.*</c>.</summary>
    private static List<string> ProyectosDelCore()
    {
        var src = Path.Combine(CarpetaBackend(), "src");
        return Directory.GetDirectories(src, "Inventario.Core.*")
            .SelectMany(d => Directory.GetFiles(d, "*.csproj"))
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Todos los proyectos a los que se llega desde <paramref name="proyecto"/> siguiendo sus ProjectReference.</summary>
    private static HashSet<string> ReferenciasDeProyecto(string proyecto)
    {
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pendientes = new Stack<string>([Path.GetFullPath(proyecto)]);
        while (pendientes.TryPop(out var actual))
        {
            var carpeta = Path.GetDirectoryName(actual)!;
            foreach (var referencia in XDocument.Load(actual).Descendants("ProjectReference"))
            {
                var incluida = referencia.Attribute("Include")?.Value.Replace('\\', Path.DirectorySeparatorChar);
                if (incluida is null) continue;
                var ruta = Path.GetFullPath(Path.Combine(carpeta, incluida));
                if (vistos.Add(ruta)) pendientes.Push(ruta);
            }
        }
        return vistos;
    }

    /// <summary>La carpeta que tiene <c>Inventario.slnx</c>, subiendo desde donde corren las pruebas.</summary>
    private static string CarpetaBackend()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "Inventario.slnx")))
                return d.FullName;
        throw new InvalidOperationException("No se encontró Inventario.slnx subiendo desde " + AppContext.BaseDirectory);
    }
}
