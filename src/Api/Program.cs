using Api;
using Aplicacion;
using Infraestructura;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfraestructura(builder.Configuration.GetConnectionString("Faro"));
builder.Services.AddSingleton(new PoliticaDatos(
    builder.Configuration.GetSection("Politica:VersionesAceptadas").Get<string[]>() ?? []));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RegistrarProspecto>();
builder.Services.AddScoped<ListarProspectos>();
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(opciones => opciones.ThrowOnBadRequest = false);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapProspectos();

app.Run();

public partial class Program;
