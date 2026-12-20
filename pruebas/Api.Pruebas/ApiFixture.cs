using System.Collections.Concurrent;
using System.Net.Http.Json;
using Infraestructura;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Api.Pruebas;

/// <summary>API en memoria contra una base real de SQL Server que se recrea en cada ejecución.</summary>
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly string Conexion =
        Environment.GetEnvironmentVariable("FARO_CONEXION_PRUEBAS")
        ?? throw new InvalidOperationException("Falta FARO_CONEXION_PRUEBAS. Ejecuta las pruebas con ./probar.ps1.");

    public RelojFijo Reloj { get; } = new();
    public RegistroLogs Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder web)
    {
        web.UseSetting("ConnectionStrings:Faro", Conexion);
        web.ConfigureLogging(logs => logs.ClearProviders().AddProvider(Logs)
            .AddFilter<RegistroLogs>(null, LogLevel.Debug));
        web.ConfigureTestServices(servicios => servicios.AddSingleton<TimeProvider>(Reloj));
    }

    public async Task InitializeAsync()
    {
        await EnBase(async db =>
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
            await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync("campanas.sql"));
        });
    }

    public async Task ReiniciarAsync()
    {
        Reloj.Fijar("2026-12-10T12:00:00-05:00");
        await EnBase(db => db.Prospectos.ExecuteDeleteAsync());
        Logs.Mensajes.Clear();
    }

    public async Task<T> EnBase<T>(Func<FaroDbContext, Task<T>> accion)
    {
        using var ambito = Services.CreateScope();
        return await accion(ambito.ServiceProvider.GetRequiredService<FaroDbContext>());
    }

    public Task EnBase(Func<FaroDbContext, Task> accion) =>
        EnBase(async db => { await accion(db); return true; });

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}

[CollectionDefinition("api")]
public class ColeccionApi : ICollectionFixture<ApiFixture>;

public class RelojFijo : TimeProvider
{
    private DateTimeOffset _ahora = DateTimeOffset.Parse("2026-12-10T12:00:00-05:00");
    public void Fijar(string fecha) => _ahora = DateTimeOffset.Parse(fecha);
    public override DateTimeOffset GetUtcNow() => _ahora.ToUniversalTime();
}

public class RegistroLogs : ILoggerProvider
{
    public ConcurrentQueue<string> Mensajes { get; } = new();
    public ILogger CreateLogger(string categoria) => new Escritor(this);
    public void Dispose() { }

    private class Escritor(RegistroLogs destino) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState estado) where TState : notnull => null;
        public bool IsEnabled(LogLevel nivel) => true;
        public void Log<TState>(LogLevel nivel, EventId evento, TState estado, Exception? error,
            Func<TState, Exception?, string> formato) => destino.Mensajes.Enqueue($"{formato(estado, error)} {error}");
    }
}

/// <summary>Base de las pruebas de API: limpia los prospectos antes de cada una.</summary>
[Collection("api")]
public abstract class PruebaApi(ApiFixture api) : IAsyncLifetime
{
    protected ApiFixture Api { get; } = api;
    protected HttpClient Cliente { get; } = api.CreateClient();

    public Task InitializeAsync() => Api.ReiniciarAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    protected Task<HttpResponseMessage> Enviar(
        string campana, string correo = "laura.restrepo@correo.co", string? celular = "3104567890",
        bool? acepta = true, string nombre = "Laura Restrepo", string? version = "PTD-2026-11", string? clave = null)
    {
        var solicitud = new HttpRequestMessage(HttpMethod.Post, $"/api/campanas/{campana}/prospectos")
        {
            Content = JsonContent.Create(new { nombre, correo, celular, aceptaPolitica = acepta, versionPolitica = version }),
        };
        if (clave is not null) solicitud.Headers.Add("Idempotency-Key", clave);
        return Cliente.SendAsync(solicitud);
    }

    protected Task<Pagina?> Listar(string campana, string consulta = "") =>
        Cliente.GetFromJsonAsync<Pagina>($"/api/campanas/{campana}/prospectos{consulta}");
}

public record Registro(long Id, bool Facturable, string CampanaOrigen);
public record Problema(int Status, Dictionary<string, string[]>? Errors);
public record Pagina(List<Fila> Items, string? SiguienteCursor);
public record Fila(long Id, string Nombre, string Correo, string? Celular, DateTime FechaRegistro, int Interacciones);
