using Aplicacion;
using Dominio;

namespace Api.Pruebas;

/// <summary>El caso de uso aislado, sin base de datos ni HTTP.</summary>
public class RegistrarProspectoPruebas
{
    private static readonly SolicitudRegistro Valida = new("Laura Restrepo", "laura@correo.co", null, true, "PTD-2026-11");

    [Fact]
    public async Task Sin_autorizacion_no_se_intenta_guardar()
    {
        var prospectos = new ProspectosFalsos();

        var resultado = await Ejecutar(prospectos, Valida with { AceptaPolitica = false });

        Assert.IsType<ResultadoRegistro.Invalido>(resultado);
        Assert.Equal(0, prospectos.Intentos);
    }

    [Theory]
    [InlineData(true, 1, true)]   // reintento del registro inicial: repite su resultado
    [InlineData(true, 2, false)]  // reintento de un reenvío
    [InlineData(false, 2, false)] // reenvío
    public async Task Una_persona_existente_solo_es_facturable_si_se_repite_su_primer_envio(
        bool esReintento, int interacciones, bool facturable)
    {
        var prospectos = new ProspectosFalsos { Existente = new(7, interacciones, "HOG-ALMA-26", esReintento) };

        var resultado = await Ejecutar(prospectos, Valida);

        Assert.Equal(new ResultadoRegistro.Registrado(7, facturable, "HOG-ALMA-26"), resultado);
    }

    private static Task<ResultadoRegistro> Ejecutar(ProspectosFalsos prospectos, SolicitudRegistro solicitud) =>
        new RegistrarProspecto(new CampanasFalsas(), prospectos, new PoliticaDatos(["PTD-2026-11"]), new RelojFijo())
            .EjecutarAsync("NAV-ALMA-26", solicitud, claveEnvio: null);

    private class CampanasFalsas : IRepositorioCampanas
    {
        public Task<Campana?> BuscarAsync(string codigo, CancellationToken cancelacion) => Task.FromResult<Campana?>(new Campana
        {
            Codigo = codigo, AnuncianteCodigo = "ALMACENES-ANDINOS", Nombre = "Navidad", Canal = "Activaciones",
            FechaInicio = new DateOnly(2026, 12, 1), FechaFin = new DateOnly(2027, 1, 31),
        });
    }

    private class ProspectosFalsos : IRepositorioProspectos
    {
        public InteraccionSumada? Existente { get; init; }
        public int Intentos { get; private set; }

        public Task<bool> AgregarSiNoExisteAsync(Prospecto nuevo)
        {
            Intentos++;
            return Task.FromResult(Existente is null);
        }

        public Task<InteraccionSumada> SumarInteraccionAsync(string anunciante, string correo, Guid? envioId) =>
            Task.FromResult(Existente!);

        public Task<IReadOnlyList<FilaProspecto>> LeerAsync(
            int campanaId, DateTime? desdeUtc, Cursor? cursor, int cantidad, CancellationToken cancelacion) =>
            throw new NotSupportedException();
    }
}
