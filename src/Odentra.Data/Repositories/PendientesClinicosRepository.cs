using Microsoft.EntityFrameworkCore;
using Odentra.Data.Entities;

namespace Odentra.Data.Repositories;

public sealed class PendientesClinicosRepository(ApplicationDbContext dbContext)
    : IPendientesClinicosRepository
{
    public async Task<IReadOnlyList<ConsultaClinica>> GetConsultasAbiertasAsync(
        CancellationToken cancellationToken = default) =>
        await dbContext.ConsultasClinicas
            .AsNoTracking()
            .Include(consulta => consulta.Paciente)
            .Include(consulta => consulta.Odontologo)
            .Where(consulta => consulta.Estado == EstadoConsulta.Abierta)
            .OrderBy(consulta => consulta.Fecha)
            .ThenBy(consulta => consulta.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TratamientoRealizado>> GetTratamientosEnProcesoAsync(
        CancellationToken cancellationToken = default) =>
        await dbContext.TratamientosRealizados
            .AsNoTracking()
            .Include(tratamiento => tratamiento.Paciente)
            .Include(tratamiento => tratamiento.Tratamiento)
            .Include(tratamiento => tratamiento.Odontologo)
            .Include(tratamiento => tratamiento.Pagos)
            .Where(tratamiento => tratamiento.Estado == EstadoTratamiento.EnProceso)
            .OrderBy(tratamiento => tratamiento.Fecha)
            .ThenBy(tratamiento => tratamiento.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Cita>> GetCitasConfirmadasHastaAsync(
        DateOnly fecha,
        CancellationToken cancellationToken = default) =>
        await dbContext.Citas
            .AsNoTracking()
            .Include(cita => cita.Paciente)
            .Include(cita => cita.Odontologo)
            .Where(cita => cita.Estado == EstadoCita.Confirmada && cita.Fecha <= fecha)
            .OrderBy(cita => cita.Fecha)
            .ThenBy(cita => cita.HoraInicio)
            .ThenBy(cita => cita.Id)
            .ToListAsync(cancellationToken);
}
