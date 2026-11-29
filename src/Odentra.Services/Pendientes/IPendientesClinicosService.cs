using Odentra.Services.Pendientes.DTOs;

namespace Odentra.Services.Pendientes;

public interface IPendientesClinicosService
{
    Task<PendientesClinicosDto> GetPendientesAsync(CancellationToken cancellationToken = default);
}
