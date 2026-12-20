using System.Net;

namespace Api.Pruebas;

public class ListadoPruebas(ApiFixture api) : PruebaApi(api)
{
    [Fact]
    public async Task Recorre_todas_las_paginas_sin_repetir_ni_omitir_con_fechas_iguales()
    {
        for (var i = 0; i < 7; i++)
        {
            if (i == 5) Api.Reloj.Fijar("2026-12-10T12:01:00-05:00");
            await Enviar("NAV-ALMA-26", $"persona{i}@example.com");
        }

        var filas = new List<Fila>();
        string? cursor = null;
        do
        {
            var pagina = (await Listar("NAV-ALMA-26", $"?tamano=2&cursor={cursor}"))!;
            Assert.InRange(pagina.Items.Count, 1, 2);
            filas.AddRange(pagina.Items);
            cursor = pagina.SiguienteCursor;
        } while (cursor is not null);

        Assert.Equal(7, filas.Select(f => f.Id).Distinct().Count());
        Assert.Equal(filas.OrderByDescending(f => f.FechaRegistro).ThenByDescending(f => f.Id), filas);
    }

    [Fact]
    public async Task Desde_incluye_la_medianoche_de_Bogota_y_excluye_el_instante_anterior()
    {
        Api.Reloj.Fijar("2026-12-10T23:59:59.999-05:00");
        await Enviar("NAV-ALMA-26", "antes@example.com");
        Api.Reloj.Fijar("2026-12-11T00:00:00-05:00");
        await Enviar("NAV-ALMA-26", "justo@example.com");

        var fila = Assert.Single((await Listar("NAV-ALMA-26", "?desde=2026-12-11"))!.Items);

        Assert.Equal("j•••@example.com", fila.Correo);
        Assert.Empty((await Listar("NAV-ALMA-26", "?desde=2027-01-15"))!.Items);
    }

    [Theory]
    [InlineData("?tamano=0")]
    [InlineData("?tamano=101")]
    [InlineData("?tamano=abc")]
    [InlineData("?desde=11/12/2026")]
    [InlineData("?cursor=no-valido")]
    [InlineData("?cursor=OTk5OTk5OTk5OTk5OTk5OTk5LjE")]
    public async Task Parametros_invalidos_devuelven_400(string consulta) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Cliente.GetAsync($"/api/campanas/NAV-ALMA-26/prospectos{consulta}")).StatusCode);

    [Fact]
    public async Task Campana_inexistente_devuelve_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await Cliente.GetAsync("/api/campanas/NO-EXISTE/prospectos")).StatusCode);
}
