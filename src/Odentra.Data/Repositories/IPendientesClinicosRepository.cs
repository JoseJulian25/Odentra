using Odentra.Data.Entities;

namespace Odentra.Data.Repositories;

public interface IPendientesClinicosRepository
{
    Task<IReadOnlyList<ConsultaClinica>> GetConsultasAbiertasAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TratamientoRealizado>> GetTratamientosEnProcesoAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Cita>> GetCitasConfirmadasHastaAsync(
        DateOnly fecha,
        CancellationToken cancellationToken = default);
}
