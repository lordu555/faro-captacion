using Dominio;

namespace Aplicacion;

public record PoliticaDatos(IReadOnlyCollection<string> VersionesAceptadas);

public abstract record ResultadoRegistro
{
    public record CampanaNoExiste : ResultadoRegistro;
    public record Invalido(Dictionary<string, string[]> Errores) : ResultadoRegistro;
    public record Registrado(long Id, bool Facturable, string CampanaOrigen) : ResultadoRegistro;
}

/// <summary>Caso de uso: registrar a una persona una sola vez por anunciante.</summary>
public class RegistrarProspecto(
    IRepositorioCampanas campanas, IRepositorioProspectos prospectos, PoliticaDatos politica, TimeProvider reloj)
{
    public async Task<ResultadoRegistro> EjecutarAsync(string codigoCampana, SolicitudRegistro solicitud, string? claveEnvio)
    {
        var campana = await campanas.BuscarAsync(codigoCampana);
        if (campana is null) return new ResultadoRegistro.CampanaNoExiste();

        var (datos, errores) = ValidadorRegistro.Validar(solicitud, politica.VersionesAceptadas);

        var ahora = AhoraUtc();
        if (campana.MotivoNoVigente(HoraBogota.Dia(ahora)) is { } motivo)
            errores["codigoCampana"] = [motivo];

        Guid? envioId = null;
        if (!string.IsNullOrEmpty(claveEnvio))
        {
            if (Guid.TryParse(claveEnvio, out var id)) envioId = id;
            else errores["Idempotency-Key"] = ["Debe ser un GUID."];
        }

        if (errores.Count > 0) return new ResultadoRegistro.Invalido(errores);

        // Se intenta agregar sin consultar antes: dos solicitudes simultáneas pasarían esa consulta.
        var nuevo = Prospecto.Nuevo(
            campana, datos.Nombre, datos.Correo, datos.Celular, datos.VersionPolitica, envioId, ahora);
        if (await prospectos.AgregarSiNoExisteAsync(nuevo))
            return new ResultadoRegistro.Registrado(nuevo.Id, true, campana.Codigo);

        var suma = await prospectos.SumarInteraccionAsync(campana.AnuncianteCodigo, datos.Correo, envioId);

        // Un reintento con una sola interacción es el del registro inicial: se repite su resultado.
        var repiteElPrimero = suma.EsReintento && suma.Interacciones == 1;
        return new ResultadoRegistro.Registrado(suma.Id, repiteElPrimero, suma.CampanaOrigen);
    }

    // La base guarda milisegundos; se trunca aquí para que el cursor coincida con lo guardado.
    private DateTime AhoraUtc()
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        return ahora.AddTicks(-(ahora.Ticks % TimeSpan.TicksPerMillisecond));
    }
}
