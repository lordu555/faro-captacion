using Dominio;

namespace Aplicacion;

public record SolicitudRegistro(
    string? Nombre, string? Correo, string? Celular, bool? AceptaPolitica, string? VersionPolitica);

public record DatosRegistro(string Nombre, string Correo, string? Celular, string VersionPolitica);

/// <summary>Errores por campo del formulario. El cliente aplica las mismas reglas en validacion.ts.</summary>
public static class ValidadorRegistro
{
    public static (DatosRegistro Datos, Dictionary<string, string[]> Errores) Validar(
        SolicitudRegistro solicitud, IReadOnlyCollection<string> versionesAceptadas)
    {
        var errores = new Dictionary<string, string[]>();

        var nombre = solicitud.Nombre?.Trim() ?? "";
        if (nombre.Length is < 2 or > 80)
            errores["nombre"] = ["El nombre debe tener entre 2 y 80 caracteres."];

        var correo = Contacto.NormalizarCorreo(solicitud.Correo);
        if (correo.Length > Contacto.CorreoMaximo)
            errores["correo"] = [$"El correo no puede superar {Contacto.CorreoMaximo} caracteres."];
        else if (!Contacto.EsCorreoValido(correo))
            errores["correo"] = ["Escribe un correo válido, por ejemplo nombre@correo.co."];

        var celular = Contacto.NormalizarCelular(solicitud.Celular);
        if (celular is not null && !Contacto.EsCelularValido(celular))
            errores["celular"] = ["El celular debe tener 10 dígitos y empezar por 3."];

        if (solicitud.AceptaPolitica is not true)
            errores["aceptaPolitica"] = ["Debes aceptar la política de tratamiento de datos."];

        var version = solicitud.VersionPolitica ?? "";
        if (!versionesAceptadas.Contains(version))
            errores["versionPolitica"] = ["La versión de la política no es válida. Recarga la página."];

        return (new DatosRegistro(nombre, correo, celular, version), errores);
    }
}
