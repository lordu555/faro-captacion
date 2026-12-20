using Aplicacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Infraestructura;

public static class RegistroServicios
{
    public static IServiceCollection AddInfraestructura(this IServiceCollection servicios, string? conexion) => servicios
        .AddDbContext<FaroDbContext>(opciones => opciones
            .UseSqlServer(conexion)
            // El error de clave duplicada de SQL Server incluye el correo: estos eventos lo escribirían en el log.
            .ConfigureWarnings(avisos => avisos.Ignore(CoreEventId.SaveChangesFailed, RelationalEventId.CommandError)))
        .AddScoped<IRepositorioCampanas, RepositorioCampanas>()
        .AddScoped<IRepositorioProspectos, RepositorioProspectos>();
}
