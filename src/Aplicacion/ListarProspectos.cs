using Dominio;

namespace Aplicacion;

public record PaginaProspectos(IReadOnlyList<FilaProspecto> Items, string? SiguienteCursor);

/// <summary>Caso de uso: una página del listado, con correo y celular enmascarados.</summary>
public class ListarProspectos(IRepositorioCampanas campanas, IRepositorioProspectos prospectos)
{
    /// <returns>null si la campaña no existe.</returns>
    public async Task<PaginaProspectos?> EjecutarAsync(
        string codigoCampana, DateOnly? desde, Cursor? cursor, int tamano, CancellationToken cancelacion)
    {
        var campana = await campanas.BuscarAsync(codigoCampana, cancelacion);
        if (campana is null) return null;

        // Una fila de más indica si hay otra página, sin contar toda la campaña.
        DateTime? desdeUtc = desde is { } dia ? HoraBogota.InicioDelDiaEnUtc(dia) : null;
        var filas = await prospectos.LeerAsync(campana.Id, desdeUtc, cursor, tamano + 1, cancelacion);

        var items = filas.Take(tamano)
            .Select(f => f with { Correo = Enmascarador.Correo(f.Correo), Celular = Enmascarador.Celular(f.Celular) })
            .ToList();

        var siguiente = filas.Count > tamano
            ? new Cursor(items[^1].FechaRegistro, items[^1].Id).Codificar()
            : null;

        return new PaginaProspectos(items, siguiente);
    }
}
