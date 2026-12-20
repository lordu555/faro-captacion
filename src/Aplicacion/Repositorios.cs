using Dominio;

namespace Aplicacion;

// La aplicación define lo que necesita; Infraestructura lo implementa con SQL Server.

public interface IRepositorioCampanas
{
    Task<Campana?> BuscarAsync(string codigo, CancellationToken cancelacion = default);
}

public interface IRepositorioProspectos
{
    /// <summary>Guarda a la persona. Devuelve false si ya existe para ese anunciante, aun con envíos simultáneos.</summary>
    Task<bool> AgregarSiNoExisteAsync(Prospecto nuevo);

    /// <summary>Suma una interacción, salvo que el envío sea el último ya procesado.</summary>
    Task<InteraccionSumada> SumarInteraccionAsync(string anunciante, string correo, Guid? envioId);

    /// <summary>Filas de una campaña, de la más reciente a la más antigua, a partir del cursor.</summary>
    Task<IReadOnlyList<FilaProspecto>> LeerAsync(
        int campanaId, DateTime? desdeUtc, Cursor? cursor, int cantidad, CancellationToken cancelacion);
}

public record InteraccionSumada(long Id, int Interacciones, string CampanaOrigen, bool EsReintento);

/// <summary>Solo las columnas del listado, que son las que cubre el índice.</summary>
public record FilaProspecto(
    long Id, string Nombre, string Correo, string? Celular, DateTime FechaRegistro, int Interacciones);
