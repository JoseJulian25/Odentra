using Odentra.Services.Expedientes.DTOs;

namespace Odentra.Services.Expedientes;

public interface IExpedienteService
{
    Task<ExpedienteTimelineDto?> GetTimelineAsync(
        int pacienteId,
        CancellationToken cancellationToken = default);
}
