using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace Aplicacion;

/// <summary>Posición de la última fila entregada. No lleva datos personales.</summary>
public readonly record struct Cursor(DateTime FechaRegistro, long Id)
{
    public string Codificar()
    {
        var milisegundos = new DateTimeOffset(FechaRegistro).ToUnixTimeMilliseconds();
        return Base64Url.EncodeToString(Encoding.ASCII.GetBytes($"{milisegundos}.{Id}"));
    }

    public static bool TryDecodificar(string texto, out Cursor cursor)
    {
        cursor = default;
        try
        {
            var partes = Encoding.ASCII.GetString(Base64Url.DecodeFromChars(texto)).Split('.');
            if (partes.Length != 2
                || !long.TryParse(partes[0], NumberStyles.None, CultureInfo.InvariantCulture, out var milisegundos)
                || !long.TryParse(partes[1], NumberStyles.None, CultureInfo.InvariantCulture, out var id))
                return false;

            cursor = new Cursor(DateTimeOffset.FromUnixTimeMilliseconds(milisegundos).UtcDateTime, id);
            return true;
        }
        catch (Exception e) when (e is FormatException or ArgumentOutOfRangeException)
        {
            return false;
        }
    }
}
