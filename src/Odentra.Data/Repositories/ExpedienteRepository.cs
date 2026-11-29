using Microsoft.EntityFrameworkCore;
using Odentra.Data.Entities;

namespace Odentra.Data.Repositories;

public sealed class ExpedienteRepository(ApplicationDbContext dbContext) : IExpedienteRepository
{
    public Task<Paciente?> GetPacienteAsync(int pacienteId, CancellationToken cancellationToken = default) =>
        dbContext.Pacientes
            .AsNoTracking()
            .FirstOrDefaultAsync(paciente => paciente.Id == pacienteId, cancellationToken);

    public async Task<IReadOnlyList<Cita>> GetCitasAsync(
        int pacienteId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Citas
            .AsNoTracking()
            .Include(cita => cita.Odontologo)
            .Include(cita => cita.ConsultaClinica)
            .Where(cita => cita.PacienteId == pacienteId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ConsultaClinica>> GetConsultasAsync(
        int pacienteId,
        CancellationToken cancellationToken = default) =>
        await dbContext.ConsultasClinicas
            .AsNoTracking()
            .Include(consulta => consulta.Odontologo)
            .Where(consulta => consulta.PacienteId == pacienteId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TratamientoRealizado>> GetTratamientosAsync(
        int pacienteId,
        CancellationToken cancellationToken = default) =>
        await dbContext.TratamientosRealizados
            .AsNoTracking()
            .Include(tratamiento => tratamiento.Tratamiento)
            .Include(tratamiento => tratamiento.Odontologo)
            .Include(tratamiento => tratamiento.PiezaDental)
            .Where(tratamiento => tratamiento.PacienteId == pacienteId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Pago>> GetPagosAsync(
        int pacienteId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Pagos
            .AsNoTracking()
            .Include(pago => pago.Usuario)
            .Include(pago => pago.TratamientoRealizado)
                .ThenInclude(tratamiento => tratamiento.Tratamiento)
            .Where(pago => pago.TratamientoRealizado.PacienteId == pacienteId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RegistroOdontograma>> GetOdontogramaAsync(
        int pacienteId,
        CancellationToken cancellationToken = default) =>
        await dbContext.RegistrosOdontograma
            .AsNoTracking()
            .Include(registro => registro.PiezaDental)
            .Include(registro => registro.Odontologo)
            .Where(registro => registro.PacienteId == pacienteId)
            .ToListAsync(cancellationToken);
}
