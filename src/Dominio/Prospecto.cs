namespace Dominio;

public class Prospecto
{
    public long Id { get; private set; }
    public required string AnuncianteCodigo { get; init; }
    public required string CorreoNormalizado { get; init; }
    public int CampanaOrigenId { get; private init; }
    public required string Nombre { get; init; }
    public string? Celular { get; private init; }
    public DateTime FechaRegistro { get; private init; }
    public required string VersionPolitica { get; init; }
    public DateTime FechaAceptacion { get; private init; }
    public int Interacciones { get; private init; }
    public Guid? UltimoEnvioId { get; private init; }

    /// <summary>Primer registro de una persona para un anunciante. La campaña pasa a ser su origen.</summary>
    public static Prospecto Nuevo(
        Campana campana, string nombre, string correo, string? celular, string versionPolitica, Guid? envioId, DateTime ahoraUtc) => new()
    {
        AnuncianteCodigo = campana.AnuncianteCodigo,
        CampanaOrigenId = campana.Id,
        Nombre = nombre,
        CorreoNormalizado = correo,
        Celular = celular,
        VersionPolitica = versionPolitica,
        FechaRegistro = ahoraUtc,
        FechaAceptacion = ahoraUtc,
        Interacciones = 1,
        UltimoEnvioId = envioId,
    };
}
