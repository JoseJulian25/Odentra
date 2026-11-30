using Odentra.Data.Entities;

namespace Odentra.Data.Repositories;

public interface ICitaRepository
{
    Task<IReadOnlyList<Cita>> SearchAsync(
        DateOnly? fecha = null,
        int? pacienteId = null,
        int? odontologoId = null,
        EstadoCita? estado = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Citas dentro de un rango de fechas, ordenadas de la más cercana a la más lejana.
    /// No incluye canceladas ni inasistencias. Se usa en el panel "Próximas citas" del Inicio.
    /// </summary>
    Task<IReadOnlyList<Cita>> GetProximasAsync(
        DateOnly desde,
        DateOnly hasta,
        int limite = 6,
        CancellationToken cancellationToken = default);

    Task<Cita?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasOverlappingAsync(
        int odontologoId,
        int pacienteId,
        DateOnly fecha,
        TimeOnly horaInicio,
        TimeOnly horaFin,
        int? excludedId = null,
        CancellationToken cancellationToken = default);
    Task<Cita> AddAsync(Cita cita, CancellationToken cancellationToken = default);
    Task<Cita> UpdateAsync(Cita cita, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
