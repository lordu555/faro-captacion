using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Aplicacion;

// Reproduce la carga del incidente: registro y listado a la vez, a ritmo fijo.
// El ritmo no depende de la respuesta, igual que el refresco automático de la versión 1.
const double RegistrosPorSegundo = 19;
const double ListadosPorSegundo = 7.6;
const int Segundos = 60;
const int FilasSinteticas = 2_412_330;
const string Ruta = "/api/campanas/BF-ALMA-26/prospectos";

using var http = new HttpClient { BaseAddress = new Uri(args.FirstOrDefault() ?? "http://localhost:5088") };
var tiempos = new ConcurrentDictionary<string, ConcurrentBag<double>>();
var fallos = new ConcurrentBag<string>();

var listados = new (string Caso, Func<string> Url)[]
{
    ("Primera página", () => Ruta),
    ("Página intermedia", () => Desde(new DateTime(2026, 11, 25, 17, 0, 0, DateTimeKind.Utc))),
    ("Página cercana al final", () => Desde(new DateTime(2026, 11, 20, 5, 5, 0, DateTimeKind.Utc))),
    ("Listado con desde", () => $"{Ruta}?desde=2026-11-{Random.Shared.Next(20, 31)}"),
};

await EsperarApi();
for (var i = 0; i < 40; i++)
{
    await Listar(i, medir: false);
    await Registrar(i, medir: false);
}

await Task.WhenAll(
    Lanzar(ListadosPorSegundo, i => Listar(i, medir: true)),
    Lanzar(RegistrosPorSegundo, i => Registrar(i, medir: true)));

Console.WriteLine($"Equipo: {Environment.ProcessorCount} procesadores lógicos, {Environment.OSVersion}, .NET {Environment.Version}");
Console.WriteLine($"Carga: {Segundos} s, {RegistrosPorSegundo} registros/s y {ListadosPorSegundo} listados/s simultáneos\n");
Console.WriteLine("| Caso | Solicitudes | p50 (ms) | p95 (ms) | Máximo (ms) | Límite p95 (ms) | ¿Cumple? |");
Console.WriteLine("|---|---|---|---|---|---|---|");

var cumple = fallos.IsEmpty;
foreach (var (caso, limite) in listados.Select(l => (l.Caso, 500)).Prepend(("Registro repetido", 300)).Prepend(("Registro nuevo", 300)))
{
    var orden = tiempos[caso].Order().ToList();
    var p95 = Percentil(orden, 0.95);
    cumple &= p95 <= limite;
    Console.WriteLine($"| {caso} | {orden.Count} | {Percentil(orden, 0.5):F1} | {p95:F1} | {orden[^1]:F1} | {limite} | {(p95 <= limite ? "Sí" : "No")} |");
}

Console.WriteLine($"\nRespuestas inesperadas: {fallos.Count}");
foreach (var fallo in fallos.Distinct().Take(5)) Console.WriteLine($"  {fallo}");
return cumple ? 0 : 1;

// Variar la posición evita medir siempre las mismas filas.
string Desde(DateTime base_) =>
    $"{Ruta}?cursor={new Cursor(base_.AddSeconds(Random.Shared.Next(-240, 240)), long.MaxValue).Codificar()}";

Task Listar(int i, bool medir)
{
    var (caso, url) = listados[i % listados.Length];
    return Medir(caso, medir, HttpStatusCode.OK, () => http.GetAsync(url()));
}

Task Registrar(int i, bool medir)
{
    var repetido = i % 10 == 0;
    var correo = repetido ? $"persona{Random.Shared.Next(1, FilasSinteticas)}@example.com" : $"{Guid.NewGuid():N}@example.com";
    return Medir(repetido ? "Registro repetido" : "Registro nuevo", medir,
        repetido ? HttpStatusCode.OK : HttpStatusCode.Created,
        () =>
        {
            var solicitud = new HttpRequestMessage(HttpMethod.Post, Ruta)
            {
                Content = JsonContent.Create(new { nombre = "Persona Medida", correo, celular = "3000000000", aceptaPolitica = true, versionPolitica = "PTD-2026-11" }),
            };
            solicitud.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
            return http.SendAsync(solicitud);
        });
}

async Task Medir(string caso, bool medir, HttpStatusCode esperado, Func<Task<HttpResponseMessage>> accion)
{
    var inicio = Stopwatch.GetTimestamp();
    try
    {
        using var respuesta = await accion();
        if (respuesta.StatusCode != esperado) fallos.Add($"{caso}: {(int)respuesta.StatusCode}");
    }
    catch (Exception e)
    {
        fallos.Add($"{caso}: {e.GetType().Name}");
    }
    if (medir) tiempos.GetOrAdd(caso, _ => []).Add(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
}

// El contenedor de la API puede tardar unos segundos en aceptar conexiones.
async Task EsperarApi()
{
    for (var intento = 1; ; intento++)
    {
        try
        {
            using var respuesta = await http.GetAsync($"{Ruta}?tamano=1");
            respuesta.EnsureSuccessStatusCode();
            return;
        }
        catch (HttpRequestException) when (intento < 60)
        {
            await Task.Delay(500);
        }
    }
}

static async Task Lanzar(double porSegundo, Func<int, Task> accion)
{
    var enCurso = new List<Task>();
    var reloj = Stopwatch.StartNew();
    for (var i = 0; i < porSegundo * Segundos; i++)
    {
        var espera = TimeSpan.FromSeconds(i / porSegundo) - reloj.Elapsed;
        if (espera > TimeSpan.Zero) await Task.Delay(espera);
        enCurso.Add(accion(i));
    }
    await Task.WhenAll(enCurso);
}

static double Percentil(List<double> orden, double p) => orden[(int)Math.Ceiling(orden.Count * p) - 1];
