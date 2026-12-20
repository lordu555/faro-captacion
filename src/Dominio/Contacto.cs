using System.Text.RegularExpressions;

namespace Dominio;

/// <summary>Reglas del correo y el celular. El correo normalizado identifica a la persona ante el anunciante.</summary>
public static partial class Contacto
{
    public const int CorreoMaximo = 120;

    // Sin signos sueltos ni caracteres invisibles: "a@b.co" y "a@b.co," contarían como dos personas.
    [GeneratedRegex(@"^[^\s@,;\p{Cc}\p{Cf}]+@[\p{L}\p{N}-]+(\.[\p{L}\p{N}-]+)+\z")]
    private static partial Regex FormatoCorreo();

    [GeneratedRegex(@"^3[0-9]{9}\z")]
    private static partial Regex FormatoCelular();

    public static string NormalizarCorreo(string? correo) => correo?.Trim().ToLowerInvariant() ?? "";

    public static bool EsCorreoValido(string correo) => FormatoCorreo().IsMatch(correo);

    public static string? NormalizarCelular(string? celular)
    {
        var sinEspacios = string.Concat((celular ?? "").Where(c => !char.IsWhiteSpace(c)));
        return sinEspacios.Length == 0 ? null : sinEspacios;
    }

    public static bool EsCelularValido(string celular) => FormatoCelular().IsMatch(celular);
}
