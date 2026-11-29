using Odentra.Data.Entities;

namespace Odentra.Data.Repositories;

public interface IExpedienteRepository
{
    Task<Paciente?> GetPacienteAsync(int pacienteId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Cita>> GetCitasAsync(int pacienteId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConsultaClinica>> GetConsultasAsync(int pacienteId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TratamientoRealizado>> GetTratamientosAsync(int pacienteId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Pago>> GetPagosAsync(int pacienteId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RegistroOdontograma>> GetOdontogramaAsync(int pacienteId, CancellationToken cancellationToken = default);
}
