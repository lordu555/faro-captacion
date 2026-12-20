using Aplicacion;
using Dominio;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura;

public class RepositorioCampanas(FaroDbContext db) : IRepositorioCampanas
{
    public Task<Campana?> BuscarAsync(string codigo, CancellationToken cancelacion = default) =>
        db.Campanas.AsNoTracking().SingleOrDefaultAsync(c => c.Codigo == codigo, cancelacion);
}

public class RepositorioProspectos(FaroDbContext db) : IRepositorioProspectos
{
    public async Task<bool> AgregarSiNoExisteAsync(Prospecto nuevo)
    {
        db.Prospectos.Add(nuevo);
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        // Clave duplicada: el índice único decidió que otra solicitud llegó primero.
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<InteraccionSumada> SumarInteraccionAsync(string anunciante, string correo, Guid? envioId)
    {
        var existente = db.Prospectos
            .Where(p => p.AnuncianteCodigo == anunciante && p.CorreoNormalizado == correo);

        // La condición va dentro del UPDATE para que dos reintentos simultáneos no sumen ambos.
        var porSumar = envioId is null
            ? existente
            : existente.Where(p => p.UltimoEnvioId == null || p.UltimoEnvioId != envioId);

        var filas = await porSumar.ExecuteUpdateAsync(cambios => cambios
            .SetProperty(p => p.Interacciones, p => p.Interacciones + 1)
            .SetProperty(p => p.UltimoEnvioId, p => envioId ?? p.UltimoEnvioId));

        return await existente
            .Join(db.Campanas, p => p.CampanaOrigenId, c => c.Id,
                (p, c) => new InteraccionSumada(p.Id, p.Interacciones, c.Codigo, filas == 0))
            .SingleAsync();
    }

    public async Task<IReadOnlyList<FilaProspecto>> LeerAsync(
        int campanaId, DateTime? desdeUtc, Cursor? cursor, int cantidad, CancellationToken cancelacion)
    {
        var consulta = db.Prospectos.AsNoTracking().Where(p => p.CampanaOrigenId == campanaId);

        if (desdeUtc is { } desde)
            consulta = consulta.Where(p => p.FechaRegistro >= desde);

        // El primer límite permite buscar en el índice; el segundo desempata fechas iguales.
        if (cursor is { } c)
            consulta = consulta.Where(p => p.FechaRegistro <= c.FechaRegistro
                && (p.FechaRegistro < c.FechaRegistro || p.Id < c.Id));

        return await consulta
            .OrderByDescending(p => p.FechaRegistro).ThenByDescending(p => p.Id)
            .Take(cantidad)
            .Select(p => new FilaProspecto(p.Id, p.Nombre, p.CorreoNormalizado, p.Celular, p.FechaRegistro, p.Interacciones))
            .ToListAsync(cancelacion);
    }
}
