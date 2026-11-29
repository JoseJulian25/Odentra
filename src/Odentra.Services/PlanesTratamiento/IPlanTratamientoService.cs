using Odentra.Services.PlanesTratamiento.DTOs;

namespace Odentra.Services.PlanesTratamiento;

public interface IPlanTratamientoService
{
    Task<PlanTratamientoDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlanTratamientoDto>> GetByConsultaAsync(
        int consultaId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlanTratamientoDto>> GetByPacienteAsync(
        int pacienteId,
        CancellationToken cancellationToken = default);

    Task<int> CreateAsync(PlanTratamientoFormDto model, CancellationToken cancellationToken = default);

    Task<int> AddItemAsync(PlanItemFormDto model, CancellationToken cancellationToken = default);

    Task UpdateItemAsync(PlanItemFormDto model, CancellationToken cancellationToken = default);

    Task RemoveItemAsync(int planId, int itemId, CancellationToken cancellationToken = default);

    Task AprobarAsync(int planId, CancellationToken cancellationToken = default);

    Task<int> EjecutarItemAsync(int planId, int itemId, CancellationToken cancellationToken = default);

    Task CompletarItemAsync(int planId, int itemId, CancellationToken cancellationToken = default);

    Task CancelarItemAsync(int planId, int itemId, CancellationToken cancellationToken = default);

    Task CancelarAsync(int planId, CancellationToken cancellationToken = default);
}
