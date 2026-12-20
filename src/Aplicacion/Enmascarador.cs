namespace Aplicacion;

public static class Enmascarador
{
    public static string Correo(string correo)
    {
        var primera = correo.EnumerateRunes().First();
        return $"{primera}•••{correo[correo.LastIndexOf('@')..]}";
    }

    public static string? Celular(string? celular) =>
        celular is null ? null : $"•••••••{celular[^3..]}";
}
