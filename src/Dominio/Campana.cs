namespace Dominio;

public class Campana
{
    public int Id { get; set; }
    public required string Codigo { get; set; }
    public required string AnuncianteCodigo { get; set; }
    public required string Nombre { get; set; }
    public required string Canal { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }

    /// <summary>Devuelve el motivo por el que no se puede registrar ese día, o null si está vigente.</summary>
    public string? MotivoNoVigente(DateOnly dia)
    {
        if (dia < FechaInicio) return $"La campaña empieza el {FechaInicio:dd'/'MM'/'yyyy}.";
        if (dia > FechaFin) return $"La campaña terminó el {FechaFin:dd'/'MM'/'yyyy}.";
        return null;
    }
}
