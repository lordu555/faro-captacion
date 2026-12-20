namespace Dominio;

/// <summary>Conversión entre UTC, que es como se guarda, y el día calendario de Bogotá.</summary>
public static class HoraBogota
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Bogota");

    public static DateOnly Dia(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, Zona));

    public static DateTime InicioDelDiaEnUtc(DateOnly dia) =>
        TimeZoneInfo.ConvertTimeToUtc(dia.ToDateTime(TimeOnly.MinValue), Zona);
}
