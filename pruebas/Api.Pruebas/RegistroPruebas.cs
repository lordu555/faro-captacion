using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Api.Pruebas;

public class RegistroPruebas(ApiFixture api) : PruebaApi(api)
{
    [Fact]
    public async Task Envios_simultaneos_distintos_crean_una_sola_persona()
    {
        var respuestas = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(i => Enviar(i % 2 == 0 ? "NAV-ALMA-26" : "HOG-ALMA-26", clave: Guid.NewGuid().ToString())));

        Assert.Equal(1, respuestas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(19, respuestas.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(20, await Interacciones());
    }

    [Fact]
    public async Task Reintentos_simultaneos_del_mismo_envio_repiten_el_resultado_y_no_suman()
    {
        var clave = Guid.NewGuid().ToString();

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Enviar("NAV-ALMA-26", clave: clave)));

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Equal(1, await Interacciones());
    }

    [Fact]
    public async Task Reintento_de_un_reenvio_repite_200_y_no_suma()
    {
        await Enviar("NAV-ALMA-26", clave: Guid.NewGuid().ToString());
        var clave = Guid.NewGuid().ToString();

        Assert.Equal(HttpStatusCode.OK, (await Enviar("HOG-ALMA-26", clave: clave)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Enviar("HOG-ALMA-26", clave: clave)).StatusCode);

        Assert.Equal(2, await Interacciones());
    }

    [Fact]
    public async Task Sin_clave_cada_envio_suma()
    {
        Assert.Equal(HttpStatusCode.Created, (await Enviar("NAV-ALMA-26")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Enviar("NAV-ALMA-26")).StatusCode);
        Assert.Equal(2, await Interacciones());
    }

    [Fact]
    public async Task Un_reenvio_no_cambia_los_datos_originales()
    {
        await Enviar("NAV-ALMA-26");
        var antes = await Api.EnBase(db => db.Prospectos.AsNoTracking().SingleAsync());
        Api.Reloj.Fijar("2026-12-11T09:00:00-05:00");

        await Enviar("HOG-ALMA-26", nombre: "Otra Persona", celular: "3009998877");

        var despues = await Api.EnBase(db => db.Prospectos.AsNoTracking().SingleAsync());
        Assert.Equal((antes.Nombre, antes.Celular, antes.FechaRegistro, antes.FechaAceptacion, antes.CampanaOrigenId),
            (despues.Nombre, despues.Celular, despues.FechaRegistro, despues.FechaAceptacion, despues.CampanaOrigenId));
    }

    [Theory]
    [InlineData("2026-11-30T23:59:59.999-05:00", HttpStatusCode.BadRequest)]
    [InlineData("2026-12-01T00:00:00-05:00", HttpStatusCode.Created)]
    [InlineData("2027-01-31T23:59:59.999-05:00", HttpStatusCode.Created)]
    [InlineData("2027-02-01T00:00:00-05:00", HttpStatusCode.BadRequest)]
    public async Task La_vigencia_usa_el_dia_de_Bogota(string momento, HttpStatusCode esperado)
    {
        Api.Reloj.Fijar(momento);
        Assert.Equal(esperado, (await Enviar("NAV-ALMA-26")).StatusCode);
    }

    [Fact]
    public async Task Devuelve_todos_los_errores_por_campo_y_no_guarda()
    {
        var respuesta = await Enviar("NAV-ALMA-26", "no-es-correo", "123", acepta: null, nombre: "L", version: "ABC", clave: "xyz");

        var problema = await respuesta.Content.ReadFromJsonAsync<Problema>();
        Assert.Equal(["Idempotency-Key", "aceptaPolitica", "celular", "correo", "nombre", "versionPolitica"],
            problema!.Errors!.Keys.Order(StringComparer.Ordinal));
        Assert.False(await Api.EnBase(db => db.Prospectos.AnyAsync()));
    }

    [Fact]
    public async Task Json_invalido_devuelve_problem_json()
    {
        var respuesta = await Cliente.PostAsync("/api/campanas/NAV-ALMA-26/prospectos",
            new StringContent("{ roto", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Campana_inexistente_devuelve_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await Enviar("NO-EXISTE")).StatusCode);

    [Fact]
    public async Task Los_logs_no_contienen_datos_personales()
    {
        await Enviar("NAV-ALMA-26");
        await Enviar("NAV-ALMA-26");
        await Listar("NAV-ALMA-26");

        Assert.NotEmpty(Api.Logs.Mensajes);
        Assert.DoesNotContain(Api.Logs.Mensajes, m =>
            m.Contains("laura", StringComparison.OrdinalIgnoreCase) || m.Contains("3104567890"));
    }

    private Task<int> Interacciones() =>
        Api.EnBase(async db => (await db.Prospectos.AsNoTracking().SingleAsync()).Interacciones);
}
