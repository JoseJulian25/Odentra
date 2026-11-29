using Odentra.Data.Entities;

namespace Odentra.Data.Repositories;

public interface IPlanTratamientoRepository
{
    Task<PlanTratamiento?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlanTratamiento>> GetByConsultaAsync(
        int consultaId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlanTratamiento>> GetByPacienteAsync(
        int pacienteId,
        CancellationToken cancellationToken = default);

    Task<PlanTratamiento?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default);

    Task AddAsync(PlanTratamiento plan, CancellationToken cancellationToken = default);

    Task AddItemAsync(PlanTratamientoItem item, CancellationToken cancellationToken = default);

    void RemoveItem(PlanTratamientoItem item);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
