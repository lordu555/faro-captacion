using System.Globalization;
using Aplicacion;
using Microsoft.AspNetCore.Mvc;

namespace Api;

public static class EndpointsProspectos
{
    private const int TamanoPorDefecto = 50;
    private const int TamanoMaximo = 100;

    public static void MapProspectos(this IEndpointRouteBuilder rutas)
    {
        var grupo = rutas.MapGroup("/api/campanas/{codigoCampana}/prospectos");
        grupo.MapPost("", Registrar);
        // Aquí se integra la autenticación existente: .RequireAuthorization("Analista")
        grupo.MapGet("", Listar);
    }

    // No recibe CancellationToken: si la tableta se desconecta, el registro debe terminar.
    private static async Task<IResult> Registrar(
        string codigoCampana,
        SolicitudRegistro solicitud,
        [FromHeader(Name = "Idempotency-Key")] string? claveEnvio,
        RegistrarProspecto registrar) =>
        await registrar.EjecutarAsync(codigoCampana, solicitud, claveEnvio) switch
        {
            ResultadoRegistro.Registrado r => Results.Json(r,
                statusCode: r.Facturable ? StatusCodes.Status201Created : StatusCodes.Status200OK),
            ResultadoRegistro.Invalido i => Results.ValidationProblem(i.Errores),
            _ => CampanaNoExiste(),
        };

    private static async Task<IResult> Listar(
        string codigoCampana,
        string? desde,
        string? cursor,
        string? tamano,
        ListarProspectos listar,
        HttpResponse respuesta,
        CancellationToken cancelacion)
    {
        var errores = new Dictionary<string, string[]>();

        DateOnly? dia = null;
        if (!string.IsNullOrEmpty(desde))
        {
            if (DateOnly.TryParseExact(desde, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var leido))
                dia = leido;
            else
                errores["desde"] = ["Usa el formato AAAA-MM-DD."];
        }

        Cursor? posicion = null;
        if (!string.IsNullOrEmpty(cursor))
        {
            if (Cursor.TryDecodificar(cursor, out var leido)) posicion = leido;
            else errores["cursor"] = ["El cursor no es válido."];
        }

        var cantidad = TamanoPorDefecto;
        if (!string.IsNullOrEmpty(tamano)
            && (!int.TryParse(tamano, NumberStyles.None, CultureInfo.InvariantCulture, out cantidad)
                || cantidad is < 1 or > TamanoMaximo))
            errores["tamano"] = [$"Debe estar entre 1 y {TamanoMaximo}."];

        if (errores.Count > 0) return Results.ValidationProblem(errores);

        var pagina = await listar.EjecutarAsync(codigoCampana, dia, posicion, cantidad, cancelacion);
        if (pagina is null) return CampanaNoExiste();

        respuesta.Headers.CacheControl = "no-store";
        return Results.Ok(pagina);
    }

    private static IResult CampanaNoExiste() =>
        Results.Problem(title: "La campaña no existe.", statusCode: StatusCodes.Status404NotFound);
}
