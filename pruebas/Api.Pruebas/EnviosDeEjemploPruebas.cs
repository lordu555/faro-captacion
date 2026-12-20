using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace Api.Pruebas;

public class EnviosDeEjemploPruebas(ApiFixture api) : PruebaApi(api)
{
    [Fact]
    public async Task Los_siete_envios_de_la_especificacion_en_orden()
    {
        await Exito(Enviar("NAV-ALMA-26"), HttpStatusCode.Created, "NAV-ALMA-26");
        await Exito(Enviar("HOG-ALMA-26", " Laura.Restrepo@Correo.co "), HttpStatusCode.OK, "NAV-ALMA-26");
        await Exito(Enviar("FIB-CONE-26", celular: ""), HttpStatusCode.Created, "FIB-CONE-26");
        await Rechazo(Enviar("NAV-ALMA-26", "andres.gomez@mail.com", "3001234567", acepta: false, nombre: "Andrés Gómez"), "aceptaPolitica");
        Api.Reloj.Fijar("2026-12-10T12:01:00-05:00");
        await Exito(Enviar("NAV-ALMA-26", "vruiz@correo.co", "315 678 9012", nombre: "Valentina Ruiz"), HttpStatusCode.Created, "NAV-ALMA-26");
        await Rechazo(Enviar("FIB-CONE-26", "camilo@empresa.com.co", "6014567890", nombre: "Camilo Torres"), "celular");
        await Rechazo(Enviar("BF-ALMA-26", "sofia.m@correo.co", "3209876543", nombre: "Sofía Martínez"), "codigoCampana");

        var guardados = await Api.EnBase(db => db.Prospectos.ToListAsync());
        Assert.Equal(3, guardados.Count);
        Assert.Equal(4, guardados.Sum(p => p.Interacciones));
        Assert.Equal("3156789012", guardados.Single(p => p.CorreoNormalizado == "vruiz@correo.co").Celular);
        Assert.All(guardados, p => Assert.Equal("PTD-2026-11", p.VersionPolitica));
        Assert.All(guardados, p => Assert.Equal(p.FechaRegistro, p.FechaAceptacion));

        var navidad = (await Listar("NAV-ALMA-26"))!.Items;
        Assert.Collection(navidad,
            v => Assert.Equal(("Valentina Ruiz", "v•••@correo.co", "•••••••012", 1), (v.Nombre, v.Correo, v.Celular, v.Interacciones)),
            l => Assert.Equal(("Laura Restrepo", "l•••@correo.co", "•••••••890", 2), (l.Nombre, l.Correo, l.Celular, l.Interacciones)));
        Assert.Empty((await Listar("HOG-ALMA-26"))!.Items);
        Assert.Empty((await Listar("BF-ALMA-26"))!.Items);
        Assert.Null(Assert.Single((await Listar("FIB-CONE-26"))!.Items).Celular);
    }

    private static async Task Exito(Task<HttpResponseMessage> envio, HttpStatusCode codigo, string origen)
    {
        var respuesta = await envio;
        Assert.Equal(codigo, respuesta.StatusCode);
        var cuerpo = (await respuesta.Content.ReadFromJsonAsync<Registro>())!;
        Assert.Equal(codigo == HttpStatusCode.Created, cuerpo.Facturable);
        Assert.Equal(origen, cuerpo.CampanaOrigen);
    }

    private static async Task Rechazo(Task<HttpResponseMessage> envio, string campo)
    {
        var respuesta = await envio;
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Equal([campo], (await respuesta.Content.ReadFromJsonAsync<Problema>())!.Errors!.Keys);
    }
}
